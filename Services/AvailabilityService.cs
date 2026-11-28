namespace CarRent.Services;

public class AvailabilityService
{
    private readonly ApplicationDbContext _db;
    public AvailabilityService(ApplicationDbContext db) { _db = db; }

    // Règle métier 1 : disponibilité d'une voiture sur une période
    public async Task<(bool Ok, string Message)> CheckAsync(int carId, DateTime start, DateTime end, int? ignoreReservationId = null)
    {
        if (end.Date <= start.Date)
            return (false, "The end date must be after the start date.");
        if (start.Date < DateTime.Today)
            return (false, "The start date cannot be in the past.");

        var car = await _db.Cars.FindAsync(carId);
        if (car == null)
            return (false, "Car not found.");

        if (car.Status == CarStatus.Unavailable || car.Status == CarStatus.Maintenance)
            return (false, "This car is currently not available (" + car.Status + ").");

        int ignore = ignoreReservationId ?? 0;
        var s = start.Date;
        var e = end.Date;
        bool overlap = await _db.Reservations.AnyAsync(r =>
            r.CarId == carId &&
            r.Id != ignore &&
            r.Status == ReservationStatus.Confirmed &&
            r.StartDate < e && r.EndDate > s);

        if (overlap)
            return (false, "This car is already booked for these dates.");

        return (true, "Great news, this car is available for these dates!");
    }

    public decimal CalculatePrice(Car car, DateTime start, DateTime end)
    {
        int days = Math.Max(1, (end.Date - start.Date).Days);
        return days * car.DailyPrice;
    }
}
