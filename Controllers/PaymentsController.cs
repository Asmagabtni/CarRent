namespace CarRent.Controllers;

[Authorize]
public class PaymentsController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly PaymentService _svc;

    public PaymentsController(ApplicationDbContext db, PaymentService svc)
    {
        _db = db; _svc = svc;
    }

    private IQueryable<Payment> Query() => _db.Payments
        .Include(p => p.Rental).ThenInclude(r => r.Reservation).ThenInclude(x => x.Car)
        .Include(p => p.Rental).ThenInclude(r => r.Reservation).ThenInclude(x => x.Customer).ThenInclude(c => c.User);

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee)]
    public async Task<IActionResult> Index()
    {
        var list = await Query().OrderByDescending(p => p.PaidAt).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = AppRoles.Customer)]
    public async Task<IActionResult> Mine()
    {
        var customer = await _db.CustomerOfAsync(UserId);
        if (customer == null) return Forbid();
        var list = await Query().Where(p => p.Rental.Reservation.CustomerId == customer.Id)
            .OrderByDescending(p => p.PaidAt).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin + "," + AppRoles.Employee)]
    public async Task<IActionResult> Details(int id)
    {
        var p = await Query().FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return NotFound();
        if (!IsStaff && p.Rental.Reservation.Customer.UserId != UserId) return Forbid();
        return View(p);
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpGet]
    public async Task<IActionResult> Create(int rentalId)
    {
        var rental = await LoadRentalAsync(rentalId);
        if (rental == null) return NotFound();
        return View(rental);
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> Create(int rentalId, decimal amount, PaymentMethod method, string reference)
    {
        var who = User.Identity.Name;
        var result = await _svc.RecordAsync(rentalId, amount, method, reference, who);
        Notify(result.Ok, result.Message);
        if (result.Ok) return RedirectToAction("Details", "Rentals", new { id = rentalId });

        var rental = await LoadRentalAsync(rentalId);
        if (rental == null) return NotFound();
        return View(rental);
    }

    private Task<Rental> LoadRentalAsync(int id) => _db.Rentals
        .Include(r => r.Reservation).ThenInclude(x => x.Car)
        .Include(r => r.Reservation).ThenInclude(x => x.Customer).ThenInclude(c => c.User)
        .Include(r => r.Payments)
        .FirstOrDefaultAsync(r => r.Id == id);
}
