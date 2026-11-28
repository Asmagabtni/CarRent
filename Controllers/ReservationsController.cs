namespace CarRent.Controllers;

[Authorize]
public class ReservationsController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly ReservationService _svc;

    public ReservationsController(ApplicationDbContext db, ReservationService svc)
    {
        _db = db; _svc = svc;
    }

    // Liste de toutes les réservations (Admin / Employee)
    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee)]
    public async Task<IActionResult> Index(string status)
    {
        IQueryable<Reservation> q = _db.Reservations.WithCarAndCustomer();
        if (Enum.TryParse<ReservationStatus>(status, out var st))
            q = q.Where(r => r.Status == st);
        ViewBag.Status = status;
        return View(await q.OrderByDescending(r => r.CreatedAt).ToListAsync());
    }

    // Mes réservations (Customer)
    [Authorize(Roles = AppRoles.Customer)]
    public async Task<IActionResult> Mine()
    {
        var customer = await _db.CustomerOfAsync(UserId);
        if (customer == null) return Forbid();
        var list = await _db.Reservations.Include(r => r.Car).Include(r => r.Rental)
            .Where(r => r.CustomerId == customer.Id)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin + "," + AppRoles.Employee), HttpGet]
    public async Task<IActionResult> Create(int carId, DateTime? start, DateTime? end)
    {
        var car = await _db.Cars.Include(c => c.Category).FirstOrDefaultAsync(c => c.Id == carId);
        if (car == null) return NotFound();

        var vm = new ReservationVM { CarId = carId };
        if (start.HasValue) vm.StartDate = start.Value;
        if (end.HasValue) vm.EndDate = end.Value;

        await FillAsync(car);
        return View(vm);
    }

    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> Create(ReservationVM vm)
    {
        var car = await _db.Cars.Include(c => c.Category).FirstOrDefaultAsync(c => c.Id == vm.CarId);
        if (car == null) return NotFound();

        int customerId;
        if (IsStaff)
        {
            if (vm.CustomerId == null)
                ModelState.AddModelError(nameof(vm.CustomerId), "Please select a customer.");
            customerId = vm.CustomerId ?? 0;
        }
        else
        {
            var me = await _db.CustomerOfAsync(UserId);
            if (me == null) return Forbid();
            customerId = me.Id;
        }

        if (ModelState.IsValid)
        {
            var result = await _svc.CreateAsync(vm.CarId, customerId, vm.StartDate, vm.EndDate,
                vm.PickupMethod, vm.DeliveryAddress, vm.Notes);
            if (result.Ok)
            {
                Notify(true, result.Message);
                return RedirectToAction(nameof(Details), new { id = result.Reservation.Id });
            }
            ModelState.AddModelError("", result.Message);
        }

        await FillAsync(car);
        return View(vm);
    }

    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin + "," + AppRoles.Employee)]
    public async Task<IActionResult> Details(int id)
    {
        var res = await _db.Reservations
            .Include(r => r.Car).ThenInclude(c => c.Category)
            .Include(r => r.Customer).ThenInclude(c => c.User)
            .Include(r => r.Rental)
            .Include(r => r.Delivery)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (res == null) return NotFound();
        if (!IsStaff && res.Customer.UserId != UserId) return Forbid();
        return View(res);
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> Confirm(int id)
    {
        var result = await _svc.ConfirmAsync(id);
        Notify(result.Ok, result.Message);
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> Reject(int id, string reason)
    {
        var result = await _svc.RejectAsync(id, reason);
        Notify(result.Ok, result.Message);
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = AppRoles.Customer + "," + AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _svc.CancelAsync(id, IsStaff ? null : UserId);
        Notify(result.Ok, result.Message);
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task FillAsync(Car car)
    {
        ViewBag.Car = car;
        if (IsStaff)
        {
            var customers = await _db.Customers.Include(c => c.User)
                .OrderBy(c => c.User.FullName)
                .Select(c => new { c.Id, Name = c.User.FullName + " (" + c.User.Email + ")" })
                .ToListAsync();
            ViewBag.Customers = new SelectList(customers, "Id", "Name");
        }
    }
}
