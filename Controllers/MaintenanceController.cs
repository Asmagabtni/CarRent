namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.FleetManager + "," + AppRoles.Admin)]
public class MaintenanceController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly FleetService _svc;

    public MaintenanceController(ApplicationDbContext db, FleetService svc)
    {
        _db = db; _svc = svc;
    }

    public async Task<IActionResult> Index(string status)
    {
        IQueryable<Maintenance> q = _db.Maintenances.Include(m => m.Car);
        if (Enum.TryParse<MaintenanceStatus>(status, out var st))
            q = q.Where(m => m.Status == st);
        ViewBag.Status = status;
        return View(await q.OrderByDescending(m => m.StartDate).ToListAsync());
    }

    public async Task<IActionResult> Invoices()
    {
        var list = await _db.Maintenances.Include(m => m.Car)
            .Where(m => m.InvoiceNumber != null && m.InvoiceNumber != "")
            .OrderByDescending(m => m.StartDate).ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? carId, MaintenanceType? type)
    {
        await FillCarsAsync(carId);
        return View(new Maintenance { CarId = carId ?? 0, Type = type ?? MaintenanceType.Repair });
    }

    [HttpPost]
    public async Task<IActionResult> Create(Maintenance m)
    {
        if (!ModelState.IsValid)
        {
            await FillCarsAsync(m.CarId);
            return View(m);
        }

        var result = await _svc.CreateMaintenanceAsync(m);
        if (!result.Ok)
        {
            ModelState.AddModelError("", result.Message);
            await FillCarsAsync(m.CarId);
            return View(m);
        }
        Notify(true, result.Message);
        return RedirectToAction(nameof(Details), new { id = m.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var m = await _db.Maintenances.Include(x => x.Car).Include(x => x.Expenses)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (m == null) return NotFound();
        return View(m);
    }

    [HttpPost]
    public async Task<IActionResult> Update(int id, MaintenanceStatus status, decimal cost, string invoiceNumber, string garage)
    {
        var result = await _svc.UpdateMaintenanceAsync(id, status, cost, invoiceNumber, garage);
        Notify(result.Ok, result.Message);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task FillCarsAsync(int? selected) =>
        ViewBag.Cars = await _db.CarSelectListAsync(selected);
}
