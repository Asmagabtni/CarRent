namespace CarRent.Controllers;

[Authorize]
public class DashboardController : AppController
{
    private readonly ApplicationDbContext _db;
    public DashboardController(ApplicationDbContext db) { _db = db; }

    // Redirige chaque utilisateur vers son tableau de bord selon son rôle
    public IActionResult Index()
    {
        if (User.IsInRole(AppRoles.Admin)) return RedirectToAction("Index", "Admin");
        if (User.IsInRole(AppRoles.FleetManager)) return RedirectToAction("Index", "Fleet");
        if (User.IsInRole(AppRoles.Employee)) return RedirectToAction(nameof(EmployeeHome));
        return RedirectToAction(nameof(CustomerHome));
    }

    [Authorize(Roles = AppRoles.Customer)]
    public async Task<IActionResult> CustomerHome()
    {
        var customer = await _db.Customers.Include(c => c.User).FirstOrDefaultAsync(c => c.UserId == UserId);
        if (customer == null) return Forbid();

        var vm = new CustomerHomeVM
        {
            FullName = customer.User.FullName,
            ActiveReservations = await _db.Reservations.CountAsync(r => r.CustomerId == customer.Id &&
                (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed)),
            RentalsCount = await _db.Rentals.CountAsync(r => r.Reservation.CustomerId == customer.Id),
            TotalPaid = await _db.Payments.Where(p => p.Rental.Reservation.CustomerId == customer.Id).SumAsync(p => p.Amount),
            Recent = await _db.Reservations.Include(r => r.Car)
                .Where(r => r.CustomerId == customer.Id)
                .OrderByDescending(r => r.CreatedAt).Take(5).ToListAsync()
        };
        return View(vm);
    }

    [Authorize(Roles = AppRoles.Employee)]
    public async Task<IActionResult> EmployeeHome()
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var vm = new EmployeeHomeVM
        {
            Pending = await _db.Reservations.WithCarAndCustomer()
                .Where(r => r.Status == ReservationStatus.Pending)
                .OrderBy(r => r.StartDate).Take(10).ToListAsync(),

            TodayPickups = await _db.Reservations.WithCarAndCustomer()
                .Include(r => r.Rental)
                .Where(r => r.Status == ReservationStatus.Confirmed && r.StartDate >= today && r.StartDate < tomorrow &&
                            (r.Rental == null || r.Rental.Status == RentalStatus.Created))
                .ToListAsync(),

            ActiveRentals = await _db.Rentals.Include(r => r.Reservation).ThenInclude(r => r.Car)
                .Include(r => r.Reservation).ThenInclude(r => r.Customer).ThenInclude(c => c.User)
                .Where(r => r.Status == RentalStatus.Active)
                .OrderBy(r => r.Reservation.EndDate).ToListAsync()
        };
        return View(vm);
    }
}
