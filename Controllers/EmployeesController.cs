namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class EmployeesController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _um;

    public EmployeesController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db; _um = um;
    }

    public async Task<IActionResult> Index()
    {
        var list = await _db.Employees.Include(e => e.User).OrderBy(e => e.User.FullName).ToListAsync();
        var roles = new Dictionary<string, string>();
        foreach (var e in list)
        {
            var r = await _um.GetRolesAsync(e.User);
            roles[e.UserId] = r.FirstOrDefault() ?? "-";
        }
        ViewBag.Roles = roles;
        ViewBag.CurrentUserId = UserId;
        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var emp = await _db.Employees.Include(e => e.User).Include(e => e.Rentals).FirstOrDefaultAsync(e => e.Id == id);
        if (emp == null) return NotFound();
        var roles = await _um.GetRolesAsync(emp.User);
        ViewBag.Role = roles.FirstOrDefault() ?? "-";
        return View(emp);
    }

    [HttpGet]
    public IActionResult Create() => View(new StaffVM());

    [HttpPost]
    public async Task<IActionResult> Create(StaffVM vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Password))
            ModelState.AddModelError(nameof(vm.Password), "The password is required.");
        if (vm.Role != AppRoles.Employee && vm.Role != AppRoles.FleetManager)
            ModelState.AddModelError(nameof(vm.Role), "Invalid role.");
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser
        {
            UserName = vm.Email,
            Email = vm.Email,
            FullName = vm.FullName,
            PhoneNumber = vm.PhoneNumber,
            EmailConfirmed = true
        };
        var result = await _um.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(vm);
        }

        await _um.AddToRoleAsync(user, vm.Role);
        _db.Employees.Add(new Employee
        {
            UserId = user.Id,
            Position = string.IsNullOrWhiteSpace(vm.Position)
                ? (vm.Role == AppRoles.FleetManager ? "Fleet Manager" : "Rental Agent")
                : vm.Position,
            HireDate = vm.HireDate,
            Salary = vm.Salary
        });
        await _db.SaveChangesAsync();
        Notify(true, "Employee added.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var emp = await _db.Employees.Include(e => e.User).FirstOrDefaultAsync(e => e.Id == id);
        if (emp == null) return NotFound();
        var roles = await _um.GetRolesAsync(emp.User);

        return View(new StaffVM
        {
            Id = emp.Id,
            FullName = emp.User.FullName,
            Email = emp.User.Email,
            PhoneNumber = emp.User.PhoneNumber,
            Role = roles.FirstOrDefault() ?? AppRoles.Employee,
            Position = emp.Position,
            Salary = emp.Salary,
            HireDate = emp.HireDate
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, StaffVM vm)
    {
        if (id != vm.Id) return BadRequest();
        var emp = await _db.Employees.Include(e => e.User).FirstOrDefaultAsync(e => e.Id == id);
        if (emp == null) return NotFound();

        bool isSelf = emp.UserId == UserId;
        var roles = await _um.GetRolesAsync(emp.User);
        bool isAdminAccount = roles.Contains(AppRoles.Admin);

        if (!isAdminAccount && vm.Role != AppRoles.Employee && vm.Role != AppRoles.FleetManager)
            ModelState.AddModelError(nameof(vm.Role), "Invalid role.");
        if (!ModelState.IsValid) return View(vm);

        var user = emp.User;
        user.FullName = vm.FullName;
        user.Email = vm.Email;
        user.UserName = vm.Email;
        user.PhoneNumber = vm.PhoneNumber;
        var update = await _um.UpdateAsync(user);
        if (!update.Succeeded)
        {
            foreach (var e in update.Errors) ModelState.AddModelError("", e.Description);
            return View(vm);
        }

        if (!string.IsNullOrWhiteSpace(vm.Password))
        {
            var token = await _um.GeneratePasswordResetTokenAsync(user);
            var pwd = await _um.ResetPasswordAsync(user, token, vm.Password);
            if (!pwd.Succeeded)
            {
                foreach (var e in pwd.Errors) ModelState.AddModelError("", e.Description);
                return View(vm);
            }
        }

        if (!isAdminAccount && !isSelf && !roles.Contains(vm.Role))
        {
            await _um.RemoveFromRolesAsync(user, roles);
            await _um.AddToRoleAsync(user, vm.Role);
        }

        emp.Position = vm.Position;
        emp.Salary = vm.Salary;
        emp.HireDate = vm.HireDate;
        await _db.SaveChangesAsync();

        Notify(true, "Employee updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var emp = await _db.Employees.Include(e => e.User).FirstOrDefaultAsync(e => e.Id == id);
        if (emp == null) return NotFound();
        if (emp.UserId == UserId)
        {
            Notify(false, "You cannot delete your own account.");
            return RedirectToAction(nameof(Index));
        }

        var user = emp.User;
        _db.Employees.Remove(emp);
        await _db.SaveChangesAsync();
        await _um.DeleteAsync(user);
        Notify(true, "Employee deleted.");
        return RedirectToAction(nameof(Index));
    }
}
