namespace CarRent.Controllers;

[Authorize]
public class RentalsController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly RentalService _svc;

    public RentalsController(ApplicationDbContext db, RentalService svc)
    {
        _db = db; _svc = svc;
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee)]
    public async Task<IActionResult> Index(string status, string search)
    {
        IQueryable<Rental> q = _db.Rentals
            .Include(r => r.Reservation).ThenInclude(x => x.Car)
            .Include(r => r.Reservation).ThenInclude(x => x.Customer).ThenInclude(c => c.User)
            .Include(r => r.Payments);

        if (Enum.TryParse<RentalStatus>(status, out var st))
            q = q.Where(r => r.Status == st);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(r => r.ContractNumber.Contains(search) ||
                             r.Reservation.Customer.User.FullName.Contains(search) ||
                             r.Reservation.Car.PlateNumber.Contains(search));

        ViewBag.Status = status;
        ViewBag.Search = search;
        return View(await q.OrderByDescending(r => r.CreatedAt).ToListAsync());
    }

    [Authorize(Roles = AppRoles.Customer)]
    public async Task<IActionResult> Mine()
    {
        var customer = await _db.CustomerOfAsync(UserId);
        if (customer == null) return Forbid();
        var list = await _db.Rentals
            .Include(r => r.Reservation).ThenInclude(x => x.Car)
            .Include(r => r.Payments)
            .Where(r => r.Reservation.CustomerId == customer.Id)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin + "," + AppRoles.Employee)]
    public async Task<IActionResult> Details(int id)
    {
        var rental = await _db.Rentals
            .Include(r => r.Reservation).ThenInclude(x => x.Car)
            .Include(r => r.Reservation).ThenInclude(x => x.Customer).ThenInclude(c => c.User)
            .Include(r => r.Employee).ThenInclude(e => e.User)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (rental == null) return NotFound();
        if (!IsStaff && rental.Reservation.Customer.UserId != UserId) return Forbid();
        return View(rental);
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpGet]
    public async Task<IActionResult> Create(int reservationId)
    {
        var res = await _db.Reservations.Include(r => r.Car)
            .Include(r => r.Customer).ThenInclude(c => c.User)
            .Include(r => r.Rental)
            .FirstOrDefaultAsync(r => r.Id == reservationId);
        if (res == null) return NotFound();

        if (res.Status != ReservationStatus.Confirmed || res.Rental != null)
        {
            Notify(false, "A contract can only be created for a confirmed reservation without contract.");
            return RedirectToAction("Details", "Reservations", new { id = reservationId });
        }
        return View(res);
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> Create(int reservationId, decimal deposit)
    {
        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.UserId == UserId);
        var result = await _svc.CreateContractAsync(reservationId, emp?.Id, deposit);
        Notify(result.Ok, result.Message);
        if (result.Ok) return RedirectToAction(nameof(Details), new { id = result.Rental.Id });
        return RedirectToAction("Details", "Reservations", new { id = reservationId });
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> ConfirmPickup(int id, int startMileage)
    {
        var result = await _svc.ConfirmPickupAsync(id, startMileage);
        Notify(result.Ok, result.Message);
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> ConfirmReturn(int id, int endMileage)
    {
        var result = await _svc.ConfirmReturnAsync(id, endMileage);
        Notify(result.Ok, result.Message);
        return RedirectToAction(nameof(Details), new { id });
    }
}
