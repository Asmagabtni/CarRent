namespace CarRent.Controllers;

public class AccountController : AppController
{
    private readonly UserManager<ApplicationUser> _um;
    private readonly SignInManager<ApplicationUser> _sm;
    private readonly ApplicationDbContext _db;

    public AccountController(UserManager<ApplicationUser> um, SignInManager<ApplicationUser> sm, ApplicationDbContext db)
    {
        _um = um; _sm = sm; _db = db;
    }

    [HttpGet]
    public IActionResult Login(string returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginVM vm, string returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(vm);

        var user = await _um.FindByEmailAsync(vm.Email);
        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError("", "Invalid email or password (or the account is disabled).");
            return View(vm);
        }

        var result = await _sm.PasswordSignInAsync(user, vm.Password, vm.RememberMe, lockoutOnFailure: false);
        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Dashboard");
        }

        ModelState.AddModelError("", "Invalid email or password (or the account is disabled).");
        return View(vm);
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVM vm)
    {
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

        await _sm.SignInAsync(user, isPersistent: false);
        Notify(true, "Welcome to CarRent! Your account has been created.");
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _sm.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _um.GetUserAsync(User);
        var vm = new ProfileVM { FullName = user.FullName, Email = user.Email, PhoneNumber = user.PhoneNumber };
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (customer != null)
        {
            vm.IsCustomer = true;
            vm.Address = customer.Address;
            vm.LicenseNumber = customer.LicenseNumber;
        }
        return View(vm);
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Profile(ProfileVM vm)
    {
        var user = await _um.GetUserAsync(User);
        vm.Email = user.Email;
        vm.IsCustomer = await _db.Customers.AnyAsync(c => c.UserId == user.Id);
        if (!ModelState.IsValid) return View(vm);

        user.FullName = vm.FullName;
        user.PhoneNumber = vm.PhoneNumber;
        await _um.UpdateAsync(user);

        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (customer != null)
        {
            customer.Address = vm.Address;
            customer.LicenseNumber = vm.LicenseNumber;
            await _db.SaveChangesAsync();
        }

        if (!string.IsNullOrEmpty(vm.NewPassword))
        {
            if (string.IsNullOrEmpty(vm.CurrentPassword))
            {
                ModelState.AddModelError("CurrentPassword", "Enter your current password to change it.");
                return View(vm);
            }
            var pwd = await _um.ChangePasswordAsync(user, vm.CurrentPassword, vm.NewPassword);
            if (!pwd.Succeeded)
            {
                foreach (var e in pwd.Errors) ModelState.AddModelError("", e.Description);
                return View(vm);
            }
            await _sm.RefreshSignInAsync(user);
        }

        Notify(true, "Profile updated.");
        return RedirectToAction(nameof(Profile));
    }
}
