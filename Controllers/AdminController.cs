namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _um;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db; _um = um;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardVM
        {
            Cars = await _db.Cars.CountAsync(),
            Customers = await _db.Customers.CountAsync(),
            Employees = await _db.Employees.CountAsync(),
            PendingReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending),
            ActiveRentals = await _db.Rentals.CountAsync(r => r.Status == RentalStatus.Active),
            Revenue = await _db.Payments.SumAsync(p => p.Amount),
            Expenses = await _db.Expenses.SumAsync(e => e.Amount),
            Recent = await _db.Reservations.WithCarAndCustomer()
                .OrderByDescending(r => r.CreatedAt).Take(8).ToListAsync(),
            CarsByStatus = await _db.CarsByStatusAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Reports()
    {
        var vm = new ReportVM();
        var firstOfMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        for (int i = 5; i >= 0; i--)
        {
            var monthStart = firstOfMonth.AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1);
            vm.Months.Add(new MonthlyRow
            {
                Month = monthStart.ToString("MMM yyyy"),
                Revenue = await _db.Payments.Where(p => p.PaidAt >= monthStart && p.PaidAt < monthEnd).SumAsync(p => p.Amount),
                Expenses = await _db.Expenses.Where(e => e.Date >= monthStart && e.Date < monthEnd).SumAsync(e => e.Amount)
            });
        }

        var top = await _db.Reservations
            .Where(r => r.Status == ReservationStatus.Confirmed || r.Status == ReservationStatus.Completed)
            .GroupBy(r => r.CarId)
            .Select(g => new { CarId = g.Key, Count = g.Count(), Revenue = g.Sum(r => r.TotalPrice) })
            .OrderByDescending(x => x.Count).Take(5).ToListAsync();

        var ids = top.Select(t => t.CarId).ToList();
        var cars = await _db.Cars.Where(c => ids.Contains(c.Id)).ToListAsync();
        foreach (var t in top)
        {
            var car = cars.FirstOrDefault(c => c.Id == t.CarId);
            vm.TopCars.Add(new TopCarRow { Name = car == null ? "?" : car.Name, Reservations = t.Count, Revenue = t.Revenue });
        }
        return View(vm);
    }

    // Gestion des rôles et des comptes
    public async Task<IActionResult> Users()
    {
        var users = await _um.Users.OrderBy(u => u.FullName).ToListAsync();
        var rows = new List<(ApplicationUser User, string Role)>();
        foreach (var u in users)
        {
            var roles = await _um.GetRolesAsync(u);
            rows.Add((u, roles.FirstOrDefault() ?? "-"));
        }
        ViewBag.CurrentUserId = UserId;
        return View(rows);
    }

    [HttpPost]
    public async Task<IActionResult> SetRole(string userId, string role)
    {
        if (userId == UserId)
        {
            Notify(false, "You cannot change your own role.");
            return RedirectToAction(nameof(Users));
        }
        if (role != AppRoles.Admin && role != AppRoles.Employee && role != AppRoles.FleetManager)
        {
            Notify(false, "Invalid role.");
            return RedirectToAction(nameof(Users));
        }

        var user = await _um.FindByIdAsync(userId);
        if (user == null) return NotFound();

        if (await _um.IsInRoleAsync(user, AppRoles.Customer))
        {
            Notify(false, "Customer accounts keep the Customer role.");
            return RedirectToAction(nameof(Users));
        }

        var current = await _um.GetRolesAsync(user);
        await _um.RemoveFromRolesAsync(user, current);
        await _um.AddToRoleAsync(user, role);
        Notify(true, "Role updated for " + user.FullName + ".");
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(string userId)
    {
        if (userId == UserId)
        {
            Notify(false, "You cannot disable your own account.");
            return RedirectToAction(nameof(Users));
        }
        var user = await _um.FindByIdAsync(userId);
        if (user == null) return NotFound();
        user.IsActive = !user.IsActive;
        await _um.UpdateAsync(user);
        Notify(true, user.FullName + (user.IsActive ? " is now active." : " is now disabled."));
        return RedirectToAction(nameof(Users));
    }
}
