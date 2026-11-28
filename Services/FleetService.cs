namespace CarRent.Services;

public class FleetService
{
    private readonly ApplicationDbContext _db;
    public FleetService(ApplicationDbContext db) { _db = db; }

    // Inspection d'une voiture (générale ou après retour)
    public async Task<(bool Ok, string Message)> InspectAsync(
        int carId, int? rentalId, int mileage, string fuel,
        InspectionResult result, string notes, string inspector)
    {
        var car = await _db.Cars.FindAsync(carId);
        if (car == null) return (false, "Car not found.");
        if (car.Status == CarStatus.Rented)
            return (false, "A rented car cannot be inspected.");

        _db.Inspections.Add(new Inspection
        {
            CarId = carId,
            RentalId = rentalId,
            Mileage = mileage,
            FuelLevel = fuel,
            Result = result,
            Notes = notes,
            InspectedBy = inspector
        });

        if (rentalId.HasValue)
        {
            var rental = await _db.Rentals.FindAsync(rentalId.Value);
            if (rental != null && rental.Status == RentalStatus.Returned)
                rental.Status = RentalStatus.Closed;
        }

        string message;
        switch (result)
        {
            case InspectionResult.NeedsRepair:
                car.Status = CarStatus.Maintenance;
                _db.Maintenances.Add(new Maintenance
                {
                    CarId = carId,
                    Type = MaintenanceType.Repair,
                    Description = "Repair required after inspection. " + notes,
                    Status = MaintenanceStatus.Pending
                });
                message = "Inspection saved. A repair task was created and the car is now in Maintenance.";
                break;

            case InspectionResult.NeedsCleaning:
                car.Status = CarStatus.Cleaning;
                _db.Maintenances.Add(new Maintenance
                {
                    CarId = carId,
                    Type = MaintenanceType.Cleaning,
                    Description = "Cleaning required after inspection. " + notes,
                    Status = MaintenanceStatus.Pending
                });
                message = "Inspection saved. A cleaning task was created and the car is now in Cleaning.";
                break;

            default:
                bool open = await _db.Maintenances.AnyAsync(m => m.CarId == carId && m.Status != MaintenanceStatus.Completed);
                if (open)
                {
                    message = "Inspection saved. The car stays " + car.Status + " because a maintenance task is still open.";
                }
                else
                {
                    if (car.Status == CarStatus.Unavailable || car.Status == CarStatus.Cleaning || car.Status == CarStatus.Maintenance)
                        car.Status = CarStatus.Available;
                    message = "Inspection saved. The car is ready and Available.";
                }
                break;
        }

        car.Mileage = Math.Max(car.Mileage, mileage);
        await _db.SaveChangesAsync();
        return (true, message);
    }

    public async Task<(bool Ok, string Message)> MarkReadyAsync(int carId)
    {
        var car = await _db.Cars.FindAsync(carId);
        if (car == null) return (false, "Car not found.");
        if (car.Status != CarStatus.Cleaning && car.Status != CarStatus.Maintenance && car.Status != CarStatus.Unavailable)
            return (false, "This car is already " + car.Status + ".");

        bool open = await _db.Maintenances.AnyAsync(m => m.CarId == carId && m.Status != MaintenanceStatus.Completed);
        if (open)
            return (false, "Complete the open maintenance task before marking the car ready.");

        car.Status = CarStatus.Available;
        await _db.SaveChangesAsync();
        return (true, car.Name + " is now Available.");
    }

    public async Task<(bool Ok, string Message)> CreateMaintenanceAsync(Maintenance m)
    {
        var car = await _db.Cars.FindAsync(m.CarId);
        if (car == null) return (false, "Car not found.");
        if (car.Status == CarStatus.Rented)
            return (false, "A rented car cannot be sent to maintenance.");

        m.Status = MaintenanceStatus.Pending;
        m.StartDate = DateTime.Now;
        m.EndDate = null;
        car.Status = m.Type == MaintenanceType.Cleaning ? CarStatus.Cleaning : CarStatus.Maintenance;

        _db.Maintenances.Add(m);
        await _db.SaveChangesAsync();
        return (true, "Maintenance task created. The car status is now " + car.Status + ".");
    }

    public async Task<(bool Ok, string Message)> UpdateMaintenanceAsync(
        int id, MaintenanceStatus status, decimal cost, string invoice, string garage)
    {
        var m = await _db.Maintenances.FindAsync(id);
        if (m == null) return (false, "Maintenance not found.");
        if (cost < 0) return (false, "The cost cannot be negative.");

        m.Status = status;
        m.Cost = cost;
        m.InvoiceNumber = invoice;
        m.Garage = garage;

        if (status == MaintenanceStatus.Completed)
        {
            if (m.EndDate == null) m.EndDate = DateTime.Now;

            bool hasExpense = await _db.Expenses.AnyAsync(e => e.MaintenanceId == id);
            if (cost > 0 && !hasExpense)
            {
                _db.Expenses.Add(new Expense
                {
                    Type = ExpenseType.Maintenance,
                    Amount = cost,
                    Date = DateTime.Today,
                    Description = m.Type + " - invoice " + (string.IsNullOrWhiteSpace(invoice) ? "n/a" : invoice),
                    CarId = m.CarId,
                    MaintenanceId = id
                });
            }
        }

        await _db.SaveChangesAsync();
        return (true, status == MaintenanceStatus.Completed
            ? "Maintenance completed. Use 'Mark ready' when the car can be rented again."
            : "Maintenance updated.");
    }
}
