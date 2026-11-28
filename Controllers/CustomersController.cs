namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee)]
public class CustomersController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _um;

    public CustomersController(ApplicationDbContext db, UserManager<ApplicationUser> um)
    {
        _db = db; _um = um;
    }

    public async Task<IActionResult> Index(string search)
    {
        IQueryable<Customer> q = _db.Customers.Include(c => c.User);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.User.FullName.Contains(search) || c.User.Email.Contains(search) ||
                             c.User.PhoneNumber.Contains(search) || c.LicenseNumber.Contains(search));
        ViewBag.Search = search;
        return View(await q.OrderBy(c => c.User.FullName).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var c = await _db.Customers.Include(x => x.User)
            .Include(x => x.Reservations).ThenInclude(r => r.Car)
            .Include(x => x.Reservations).ThenInclude(r => r.Rental)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        return View(c);
    }

    [HttpGet]
    public IActionResult Create() => View(new CustomerVM());

    [HttpPost]
    public async Task<IActionResult> Create(CustomerVM vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Password))
            ModelState.AddModelError(nameof(vm.Password), "The password is required.");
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

        await _um.AddToRoleAsync(user, AppRoles.Customer);
        _db.Customers.Add(new Customer { UserId = user.Id, Address = vm.Address, LicenseNumber = vm.LicenseNumber });
        await _db.SaveChangesAsync();
        Notify(true, "Customer registered.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await _db.Customers.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        return View(new CustomerVM
        {
            Id = c.Id,
            FullName = c.User.FullName,
            Email = c.User.Email,
            PhoneNumber = c.User.PhoneNumber,
            Address = c.Address,
            LicenseNumber = c.LicenseNumber
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CustomerVM vm)
    {
        if (id != vm.Id) return BadRequest();
        var c = await _db.Customers.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        if (!ModelState.IsValid) return View(vm);

        var user = c.User;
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

        c.Address = vm.Address;
        c.LicenseNumber = vm.LicenseNumber;
        await _db.SaveChangesAsync();
        Notify(true, "Customer updated.");
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin), HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var c = await _db.Customers.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        c.User.IsActive = !c.User.IsActive;
        await _um.UpdateAsync(c.User);
        Notify(true, c.User.FullName + (c.User.IsActive ? " is now active." : " is now disabled."));
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = AppRoles.Admin), HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await _db.Customers.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        var user = c.User;
        try
        {
            _db.Customers.Remove(c);
            await _db.SaveChangesAsync();
            await _um.DeleteAsync(user);
            Notify(true, "Customer deleted.");
        }
        catch (DbUpdateException)
        {
            Notify(false, "This customer has reservations and cannot be deleted. Disable the account instead.");
        }
        return RedirectToAction(nameof(Index));
    }
}
