namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.FleetManager + "," + AppRoles.Admin)]
public class FleetController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly FleetService _svc;

    public FleetController(ApplicationDbContext db, FleetService svc)
    {
        _db = db; _svc = svc;
    }

    // Tableau de bord du Fleet Manager
    public async Task<IActionResult> Index()
    {
        var vm = new FleetDashboardVM
        {
            OpenMaintenance = await _db.Maintenances.CountAsync(m => m.Status != MaintenanceStatus.Completed),
            PendingDeliveries = await _db.Deliveries.CountAsync(d => d.Status != DeliveryStatus.Collected &&
                d.Reservation.Status != ReservationStatus.Cancelled && d.Reservation.Status != ReservationStatus.Rejected),
            UnresolvedDamages = await _db.DamageReports.CountAsync(d => !d.Resolved),
            ReturnsToInspect = await _db.Rentals.Include(r => r.Reservation).ThenInclude(x => x.Car)
                .Where(r => r.Status == RentalStatus.Returned).OrderBy(r => r.ReturnDate).ToListAsync(),
            OpenMaintenances = await _db.Maintenances.Include(m => m.Car)
                .Where(m => m.Status != MaintenanceStatus.Completed).OrderBy(m => m.StartDate).Take(8).ToListAsync(),
            CarsByStatus = await _db.CarsByStatusAsync()
        };
        return View(vm);
    }

    // Liste des véhicules du parc
    public async Task<IActionResult> Cars(string status)
    {
        IQueryable<Car> q = _db.Cars.Include(c => c.Category);
        if (Enum.TryParse<CarStatus>(status, out var st))
            q = q.Where(c => c.Status == st);
        ViewBag.Status = status;
        return View(await q.OrderBy(c => c.Brand).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> MarkReady(int carId)
    {
        var result = await _svc.MarkReadyAsync(carId);
        Notify(result.Ok, result.Message);
        return RedirectToAction(nameof(Cars));
    }

    // ----- Inspection -----
    [HttpGet]
    public async Task<IActionResult> Inspect(int carId, int? rentalId)
    {
        var car = await _db.Cars.FindAsync(carId);
        if (car == null) return NotFound();

        int mileage = car.Mileage;
        if (rentalId.HasValue)
        {
            var rental = await _db.Rentals.FindAsync(rentalId.Value);
            if (rental != null && rental.EndMileage.HasValue) mileage = rental.EndMileage.Value;
        }
        ViewBag.Car = car;
        ViewBag.RentalId = rentalId;
        ViewBag.Mileage = mileage;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Inspect(int carId, int? rentalId, int mileage, string fuel, InspectionResult result, string notes)
    {
        var res = await _svc.InspectAsync(carId, rentalId, mileage, fuel, result, notes, User.Identity.Name);
        Notify(res.Ok, res.Message);
        return RedirectToAction(nameof(Inspections));
    }

    public async Task<IActionResult> Inspections()
    {
        ViewBag.Pending = await _db.Rentals.Include(r => r.Reservation).ThenInclude(x => x.Car)
            .Where(r => r.Status == RentalStatus.Returned).OrderBy(r => r.ReturnDate).ToListAsync();
        var history = await _db.Inspections.Include(i => i.Car)
            .OrderByDescending(i => i.InspectedAt).Take(50).ToListAsync();
        return View(history);
    }

    // ----- Dommages -----
    [HttpGet]
    public async Task<IActionResult> ReportDamage(int carId, int? rentalId)
    {
        var car = await _db.Cars.FindAsync(carId);
        if (car == null) return NotFound();
        ViewBag.Car = car;
        ViewBag.RentalId = rentalId;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ReportDamage(int carId, int? rentalId, string description, string severity)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Notify(false, "Please describe the damage.");
            return RedirectToAction(nameof(ReportDamage), new { carId, rentalId });
        }
        _db.DamageReports.Add(new DamageReport
        {
            CarId = carId,
            RentalId = rentalId,
            Description = description,
            Severity = severity,
            ReportedBy = User.Identity.Name
        });
        await _db.SaveChangesAsync();
        Notify(true, "Damage reported. You can now send the car to the mechanic.");
        return RedirectToAction(nameof(Damages));
    }

    public async Task<IActionResult> Damages()
    {
        var list = await _db.DamageReports.Include(d => d.Car)
            .OrderBy(d => d.Resolved).ThenByDescending(d => d.ReportedAt).ToListAsync();
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> ResolveDamage(int id)
    {
        var d = await _db.DamageReports.FindAsync(id);
        if (d == null) return NotFound();
        d.Resolved = true;
        await _db.SaveChangesAsync();
        Notify(true, "Damage marked as resolved.");
        return RedirectToAction(nameof(Damages));
    }
}
