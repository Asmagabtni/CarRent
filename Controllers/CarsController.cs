namespace CarRent.Controllers;

public class CarsController : AppController
{
    private readonly ApplicationDbContext _db;
    private readonly AvailabilityService _avail;
    private readonly IWebHostEnvironment _env;

    public CarsController(ApplicationDbContext db, AvailabilityService avail, IWebHostEnvironment env)
    {
        _db = db; _avail = avail; _env = env;
    }

    // ---------- PUBLIC : catalogue ----------
    public async Task<IActionResult> Index(string search, int? categoryId, decimal? maxPrice, DateTime? start, DateTime? end)
    {
        IQueryable<Car> q = _db.Cars.Include(c => c.Category)
            .Where(c => c.Status != CarStatus.Maintenance && c.Status != CarStatus.Unavailable);

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.Brand.Contains(search) || c.Model.Contains(search));
        if (categoryId.HasValue)
            q = q.Where(c => c.CategoryId == categoryId.Value);
        if (maxPrice.HasValue)
            q = q.Where(c => c.DailyPrice <= maxPrice.Value);

        if (start.HasValue && end.HasValue && end.Value.Date > start.Value.Date)
        {
            var s = start.Value.Date;
            var e = end.Value.Date;
            var busy = await _db.Reservations
                .Where(r => r.Status == ReservationStatus.Confirmed && r.StartDate < e && r.EndDate > s)
                .Select(r => r.CarId).ToListAsync();
            q = q.Where(c => !busy.Contains(c.Id));
        }

        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", categoryId);
        ViewBag.Search = search;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.Start = start;
        ViewBag.End = end;
        return View(await q.OrderBy(c => c.DailyPrice).ToListAsync());
    }

    public async Task<IActionResult> Details(int id, DateTime? start, DateTime? end)
    {
        var car = await _db.Cars.Include(c => c.Category).FirstOrDefaultAsync(c => c.Id == id);
        if (car == null) return NotFound();

        if (start.HasValue && end.HasValue)
        {
            var result = await _avail.CheckAsync(id, start.Value, end.Value);
            ViewBag.AvailOk = result.Ok;
            ViewBag.AvailMessage = result.Message;
            ViewBag.Start = start;
            ViewBag.End = end;
        }

        ViewBag.Booked = await _db.Reservations
            .Where(r => r.CarId == id && r.Status == ReservationStatus.Confirmed && r.EndDate >= DateTime.Today)
            .OrderBy(r => r.StartDate).ToListAsync();
        return View(car);
    }

    // ---------- STAFF : gestion ----------
    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee + "," + AppRoles.FleetManager)]
    public async Task<IActionResult> Manage(string search, string status)
    {
        IQueryable<Car> q = _db.Cars.Include(c => c.Category);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.Brand.Contains(search) || c.Model.Contains(search) || c.PlateNumber.Contains(search));
        if (Enum.TryParse<CarStatus>(status, out var st))
            q = q.Where(c => c.Status == st);

        ViewBag.Search = search;
        ViewBag.Status = status;
        return View(await q.OrderBy(c => c.Brand).ToListAsync());
    }

    [Authorize(Roles = AppRoles.Admin + "," + AppRoles.Employee), HttpPost]
    public async Task<IActionResult> ToggleUnavailable(int id)
    {
        var car = await _db.Cars.FindAsync(id);
        if (car == null) return NotFound();

        if (car.Status == CarStatus.Available) car.Status = CarStatus.Unavailable;
        else if (car.Status == CarStatus.Unavailable) car.Status = CarStatus.Available;
        else
        {
            Notify(false, "Only Available or Unavailable cars can be toggled (current status: " + car.Status + ").");
            return RedirectToAction(nameof(Manage));
        }
        await _db.SaveChangesAsync();
        Notify(true, car.Name + " is now " + car.Status + ".");
        return RedirectToAction(nameof(Manage));
    }

    // ---------- ADMIN : CRUD ----------
    [Authorize(Roles = AppRoles.Admin), HttpGet]
    public async Task<IActionResult> Create()
    {
        await FillCategoriesAsync();
        return View(new Car { Year = DateTime.Now.Year });
    }

    [Authorize(Roles = AppRoles.Admin), HttpPost]
    public async Task<IActionResult> Create(Car car, IFormFile image)
    {
        if (await _db.Cars.AnyAsync(c => c.PlateNumber == car.PlateNumber))
            ModelState.AddModelError(nameof(car.PlateNumber), "This plate number already exists.");

        if (!ModelState.IsValid)
        {
            await FillCategoriesAsync(car.CategoryId);
            return View(car);
        }

        var path = await SaveImageAsync(image);
        if (path != null) car.ImageUrl = path;

        _db.Cars.Add(car);
        await _db.SaveChangesAsync();
        Notify(true, "Car added.");
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = AppRoles.Admin), HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var car = await _db.Cars.FindAsync(id);
        if (car == null) return NotFound();
        await FillCategoriesAsync(car.CategoryId);
        return View(car);
    }

    [Authorize(Roles = AppRoles.Admin), HttpPost]
    public async Task<IActionResult> Edit(int id, Car car, IFormFile image)
    {
        if (id != car.Id) return BadRequest();

        if (await _db.Cars.AnyAsync(c => c.PlateNumber == car.PlateNumber && c.Id != id))
            ModelState.AddModelError(nameof(car.PlateNumber), "This plate number already exists.");

        if (!ModelState.IsValid)
        {
            await FillCategoriesAsync(car.CategoryId);
            return View(car);
        }

        var path = await SaveImageAsync(image);
        if (path != null) car.ImageUrl = path;

        _db.Update(car);
        await _db.SaveChangesAsync();
        Notify(true, "Car updated.");
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = AppRoles.Admin), HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var car = await _db.Cars.FindAsync(id);
        if (car == null) return NotFound();
        try
        {
            _db.Cars.Remove(car);
            await _db.SaveChangesAsync();
            Notify(true, "Car deleted.");
        }
        catch (DbUpdateException)
        {
            Notify(false, "This car has history (reservations, maintenance...) and cannot be deleted. Mark it Unavailable instead.");
        }
        return RedirectToAction(nameof(Manage));
    }

    // ---------- ADMIN : tarifs ----------
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Prices()
    {
        return View(await _db.Cars.Include(c => c.Category).OrderBy(c => c.Category.Name).ThenBy(c => c.Brand).ToListAsync());
    }

    [Authorize(Roles = AppRoles.Admin), HttpPost]
    public async Task<IActionResult> UpdatePrice(int id, decimal price)
    {
        var car = await _db.Cars.FindAsync(id);
        if (car == null) return NotFound();
        if (price <= 0)
        {
            Notify(false, "The price must be greater than zero.");
            return RedirectToAction(nameof(Prices));
        }
        car.DailyPrice = price;
        await _db.SaveChangesAsync();
        Notify(true, "Price updated for " + car.Name + ".");
        return RedirectToAction(nameof(Prices));
    }

    // ---------- Outils ----------
    private async Task FillCategoriesAsync(int? selected = null)
    {
        ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", selected);
    }

    private async Task<string> SaveImageAsync(IFormFile file)
    {
        if (file == null || file.Length == 0) return null;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp") return null;

        var dir = Path.Combine(_env.WebRootPath, "images", "cars");
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + ext;
        using (var fs = new FileStream(Path.Combine(dir, name), FileMode.Create))
        {
            await file.CopyToAsync(fs);
        }
        return "/images/cars/" + name;
    }
}
