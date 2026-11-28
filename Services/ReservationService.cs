namespace CarRent.Services;

public class ReservationService
{
    private readonly ApplicationDbContext _db;
    private readonly AvailabilityService _avail;

    public ReservationService(ApplicationDbContext db, AvailabilityService avail)
    {
        _db = db;
        _avail = avail;
    }

    public async Task<(bool Ok, string Message, Reservation Reservation)> CreateAsync(
        int carId, int customerId, DateTime start, DateTime end,
        PickupMethod pickup, string address, string notes)
    {
        var check = await _avail.CheckAsync(carId, start, end);
        if (!check.Ok) return (false, check.Message, null);

        if (pickup == PickupMethod.Delivery && string.IsNullOrWhiteSpace(address))
            return (false, "Please enter a delivery address.", null);

        var car = await _db.Cars.FindAsync(carId);
        var res = new Reservation
        {
            CarId = carId,
            CustomerId = customerId,
            StartDate = start.Date,
            EndDate = end.Date,
            PickupMethod = pickup,
            DeliveryAddress = pickup == PickupMethod.Delivery ? address : null,
            Notes = notes,
            Status = ReservationStatus.Pending,
            TotalPrice = _avail.CalculatePrice(car, start, end)
        };
        _db.Reservations.Add(res);

        if (pickup == PickupMethod.Delivery)
        {
            _db.Deliveries.Add(new Delivery
            {
                Reservation = res,
                Address = address,
                Status = DeliveryStatus.Requested
            });
        }

        await _db.SaveChangesAsync();
        return (true, "Reservation created. It is now waiting for confirmation by our agency.", res);
    }

    // Règle métier 2 : on revérifie la disponibilité à la confirmation
    public async Task<(bool Ok, string Message)> ConfirmAsync(int id)
    {
        var res = await _db.Reservations.Include(r => r.Car).FirstOrDefaultAsync(r => r.Id == id);
        if (res == null) return (false, "Reservation not found.");
        if (res.Status != ReservationStatus.Pending)
            return (false, "Only a pending reservation can be confirmed.");

        var check = await _avail.CheckAsync(res.CarId, res.StartDate, res.EndDate, res.Id);
        if (!check.Ok) return (false, "Cannot confirm: " + check.Message);

        res.Status = ReservationStatus.Confirmed;
        if (res.Car.Status == CarStatus.Available)
            res.Car.Status = CarStatus.Reserved;

        await _db.SaveChangesAsync();
        return (true, "Reservation confirmed.");
    }

    public async Task<(bool Ok, string Message)> RejectAsync(int id, string reason)
    {
        var res = await _db.Reservations.Include(r => r.Car).Include(r => r.Rental)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (res == null) return (false, "Reservation not found.");
        if (res.Status != ReservationStatus.Pending && res.Status != ReservationStatus.Confirmed)
            return (false, "This reservation cannot be rejected.");
        if (res.Rental != null)
            return (false, "A rental contract already exists for this reservation.");

        res.Status = ReservationStatus.Rejected;
        res.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "No reason given." : reason;
        await ReleaseCarAsync(res.Car, res.Id);
        await _db.SaveChangesAsync();
        return (true, "Reservation rejected.");
    }

    // Règle d'annulation : le client peut annuler au moins 2 jours avant le début
    public async Task<(bool Ok, string Message)> CancelAsync(int id, string customerUserId)
    {
        var res = await _db.Reservations
            .Include(r => r.Car).Include(r => r.Customer).Include(r => r.Rental)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (res == null) return (false, "Reservation not found.");

        if (customerUserId != null && res.Customer.UserId != customerUserId)
            return (false, "You are not allowed to cancel this reservation.");

        if (res.Status != ReservationStatus.Pending && res.Status != ReservationStatus.Confirmed)
            return (false, "This reservation cannot be cancelled anymore.");

        if (res.Rental != null)
            return (false, "A rental contract already exists. Please contact the agency.");

        if (customerUserId != null && (res.StartDate.Date - DateTime.Today).TotalDays < 2)
            return (false, "Cancellation is only possible at least 2 days before the start date.");

        res.Status = ReservationStatus.Cancelled;
        await ReleaseCarAsync(res.Car, res.Id);
        await _db.SaveChangesAsync();
        return (true, "Reservation cancelled.");
    }

    private async Task ReleaseCarAsync(Car car, int exceptReservationId)
    {
        if (car.Status != CarStatus.Reserved) return;
        bool other = await _db.Reservations.AnyAsync(r =>
            r.CarId == car.Id && r.Id != exceptReservationId &&
            r.Status == ReservationStatus.Confirmed && r.EndDate >= DateTime.Today);
        if (!other) car.Status = CarStatus.Available;
    }
}
