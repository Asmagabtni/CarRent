namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.FleetManager + "," + AppRoles.Admin)]
public class DeliveriesController : AppController
{
    private readonly ApplicationDbContext _db;
    public DeliveriesController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index(string status)
    {
        IQueryable<Delivery> q = _db.Deliveries
            .Include(d => d.Reservation).ThenInclude(r => r.Car)
            .Include(d => d.Reservation).ThenInclude(r => r.Customer).ThenInclude(c => c.User)
            .Where(d => d.Reservation.Status != ReservationStatus.Cancelled &&
                        d.Reservation.Status != ReservationStatus.Rejected);

        if (Enum.TryParse<DeliveryStatus>(status, out var st))
            q = q.Where(d => d.Status == st);

        ViewBag.Status = status;
        return View(await q.OrderBy(d => d.Status).ThenBy(d => d.Reservation.StartDate).ToListAsync());
    }

    private Task<Delivery> LoadAsync(int id) => _db.Deliveries
        .Include(d => d.Reservation).ThenInclude(r => r.Car)
        .FirstOrDefaultAsync(d => d.Id == id);

    [HttpPost]
    public async Task<IActionResult> Assign(int id, string driver, DateTime? scheduledAt)
    {
        var d = await LoadAsync(id);
        if (d == null) return NotFound();
        if (d.Status != DeliveryStatus.Requested || string.IsNullOrWhiteSpace(driver))
        {
            Notify(false, "Enter the driver name (delivery must be in 'Requested' status).");
            return RedirectToAction(nameof(Index));
        }
        d.AssignedDriver = driver;
        d.ScheduledAt = scheduledAt;
        d.Status = DeliveryStatus.Assigned;
        await _db.SaveChangesAsync();
        Notify(true, "Delivery assigned to " + driver + ".");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Prepare(int id)
    {
        var d = await LoadAsync(id);
        if (d == null) return NotFound();
        var car = d.Reservation.Car;
        if (d.Status != DeliveryStatus.Assigned)
        {
            Notify(false, "The delivery must be assigned first.");
        }
        else if (car.Status != CarStatus.Available && car.Status != CarStatus.Reserved)
        {
            Notify(false, "The car is not ready (status: " + car.Status + "). Clean or repair it first.");
        }
        else
        {
            d.Status = DeliveryStatus.Prepared;
            await _db.SaveChangesAsync();
            Notify(true, "Vehicle prepared for delivery.");
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Confirm(int id, decimal cost)
    {
        var d = await LoadAsync(id);
        if (d == null) return NotFound();
        if (d.Status != DeliveryStatus.Prepared)
        {
            Notify(false, "The vehicle must be prepared before delivery.");
            return RedirectToAction(nameof(Index));
        }
        if (cost < 0)
        {
            Notify(false, "The cost cannot be negative.");
            return RedirectToAction(nameof(Index));
        }

        d.Status = DeliveryStatus.Delivered;
        d.DeliveredAt = DateTime.Now;
        d.Cost = cost;
        if (cost > 0)
        {
            _db.Expenses.Add(new Expense
            {
                Type = ExpenseType.Delivery,
                Amount = cost,
                Date = DateTime.Today,
                Description = "Delivery of " + d.Reservation.Car.Name + " to " + d.Address,
                CarId = d.Reservation.CarId,
                DeliveryId = d.Id
            });
        }
        await _db.SaveChangesAsync();
        Notify(true, "Delivery confirmed.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Collect(int id, decimal cost)
    {
        var d = await LoadAsync(id);
        if (d == null) return NotFound();
        if (d.Status != DeliveryStatus.Delivered || d.Reservation.Status != ReservationStatus.Completed)
        {
            Notify(false, "The vehicle can be collected only after the customer returned it (rental completed).");
            return RedirectToAction(nameof(Index));
        }
        if (cost < 0)
        {
            Notify(false, "The cost cannot be negative.");
            return RedirectToAction(nameof(Index));
        }

        d.Status = DeliveryStatus.Collected;
        d.CollectedAt = DateTime.Now;
        if (cost > 0)
        {
            d.Cost += cost;
            _db.Expenses.Add(new Expense
            {
                Type = ExpenseType.Delivery,
                Amount = cost,
                Date = DateTime.Today,
                Description = "Collection of " + d.Reservation.Car.Name + " from " + d.Address,
                CarId = d.Reservation.CarId,
                DeliveryId = d.Id
            });
        }
        await _db.SaveChangesAsync();
        Notify(true, "Vehicle collected. Do not forget the return inspection.");
        return RedirectToAction(nameof(Index));
    }
}
