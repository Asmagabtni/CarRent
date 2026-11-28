namespace CarRent.Services;

public class RentalService
{
    private readonly ApplicationDbContext _db;
    public RentalService(ApplicationDbContext db) { _db = db; }

    public async Task<(bool Ok, string Message, Rental Rental)> CreateContractAsync(int reservationId, int? employeeId, decimal deposit)
    {
        var res = await _db.Reservations.Include(r => r.Rental).FirstOrDefaultAsync(r => r.Id == reservationId);
        if (res == null) return (false, "Reservation not found.", null);
        if (res.Status != ReservationStatus.Confirmed)
            return (false, "Only a confirmed reservation can receive a rental contract.", null);
        if (res.Rental != null)
            return (false, "A contract already exists for this reservation.", null);
        if (deposit < 0)
            return (false, "The deposit cannot be negative.", null);

        var rental = new Rental
        {
            ReservationId = res.Id,
            EmployeeId = employeeId,
            ContractNumber = "CR-" + DateTime.Now.ToString("yyyyMMdd") + "-" + res.Id.ToString("D4"),
            Deposit = deposit,
            TotalAmount = res.TotalPrice,
            Status = RentalStatus.Created
        };
        _db.Rentals.Add(rental);
        await _db.SaveChangesAsync();
        return (true, "Rental contract " + rental.ContractNumber + " created.", rental);
    }

    // Règle métier 3 : remise des clés => contrat Active + voiture Rented
    public async Task<(bool Ok, string Message)> ConfirmPickupAsync(int rentalId, int startMileage)
    {
        var rental = await _db.Rentals
            .Include(r => r.Reservation).ThenInclude(r => r.Car)
            .FirstOrDefaultAsync(r => r.Id == rentalId);
        if (rental == null) return (false, "Rental not found.");
        if (rental.Status != RentalStatus.Created)
            return (false, "This contract is not waiting for pickup.");
        if (startMileage < 0)
            return (false, "Invalid mileage.");

        var car = rental.Reservation.Car;
        if (car.Status != CarStatus.Available && car.Status != CarStatus.Reserved)
            return (false, "The car is not ready (status: " + car.Status + ").");

        rental.StartMileage = startMileage;
        rental.Status = RentalStatus.Active;
        rental.PickupDate = DateTime.Now;
        car.Status = CarStatus.Rented;
        car.Mileage = startMileage;

        await _db.SaveChangesAsync();
        return (true, "Pickup confirmed. The car is now Rented.");
    }

    // Règle métier 4 : retour => la voiture ne redevient PAS disponible automatiquement
    public async Task<(bool Ok, string Message)> ConfirmReturnAsync(int rentalId, int endMileage)
    {
        var rental = await _db.Rentals
            .Include(r => r.Reservation).ThenInclude(r => r.Car)
            .FirstOrDefaultAsync(r => r.Id == rentalId);
        if (rental == null) return (false, "Rental not found.");
        if (rental.Status != RentalStatus.Active)
            return (false, "Only an active rental can be returned.");
        if (endMileage < rental.StartMileage)
            return (false, "The return mileage cannot be lower than the start mileage (" + rental.StartMileage + ").");

        rental.EndMileage = endMileage;
        rental.ReturnDate = DateTime.Now;
        rental.Status = RentalStatus.Returned;
        rental.Reservation.Status = ReservationStatus.Completed;
        rental.Reservation.Car.Status = CarStatus.Unavailable;   // en attente d'inspection du Fleet Manager
        rental.Reservation.Car.Mileage = endMileage;

        await _db.SaveChangesAsync();
        return (true, "Return confirmed. The Fleet Manager must now inspect the car.");
    }
}
