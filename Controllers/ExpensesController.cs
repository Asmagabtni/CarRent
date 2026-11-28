namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.FleetManager + "," + AppRoles.Admin)]
public class ExpensesController : AppController
{
    private readonly ApplicationDbContext _db;
    public ExpensesController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index(string type)
    {
        IQueryable<Expense> q = _db.Expenses.Include(e => e.Car);
        if (Enum.TryParse<ExpenseType>(type, out var t))
            q = q.Where(e => e.Type == t);
        var list = await q.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id).ToListAsync();
        ViewBag.Type = type;
        ViewBag.Total = list.Sum(e => e.Amount);
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? carId, int? maintenanceId, int? deliveryId)
    {
        await FillCarsAsync(carId);
        return View(new Expense { CarId = carId, MaintenanceId = maintenanceId, DeliveryId = deliveryId });
    }

    [HttpPost]
    public async Task<IActionResult> Create(Expense expense)
    {
        if (!ModelState.IsValid)
        {
            await FillCarsAsync(expense.CarId);
            return View(expense);
        }
        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();
        Notify(true, "Expense recorded.");
        return RedirectToAction(nameof(Index));
    }

    private async Task FillCarsAsync(int? selected) =>
        ViewBag.Cars = await _db.CarSelectListAsync(selected);
}
