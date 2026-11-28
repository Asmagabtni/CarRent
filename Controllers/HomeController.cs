namespace CarRent.Controllers;

public class HomeController : AppController
{
    private readonly ApplicationDbContext _db;
    public HomeController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
    {
        var cars = await _db.Cars.Include(c => c.Category)
            .Where(c => c.Status == CarStatus.Available || c.Status == CarStatus.Reserved)
            .OrderBy(c => c.DailyPrice).Take(3).ToListAsync();
        return View(cars);
    }

    [IgnoreAntiforgeryToken, ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    // Page affichée pour les codes HTTP (404, 403...) - voir UseStatusCodePagesWithReExecute dans Program.cs
    [IgnoreAntiforgeryToken, ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int code)
    {
        ViewBag.Code = code;
        return View();
    }
}
