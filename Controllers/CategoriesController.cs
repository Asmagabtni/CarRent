namespace CarRent.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class CategoriesController : AppController
{
    private readonly ApplicationDbContext _db;
    public CategoriesController(ApplicationDbContext db) { _db = db; }

    public async Task<IActionResult> Index()
    {
        var list = await _db.Categories.Include(c => c.Cars).OrderBy(c => c.Name).ToListAsync();
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> Create(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            Notify(false, "The category name is required.");
            return RedirectToAction(nameof(Index));
        }
        if (await _db.Categories.AnyAsync(c => c.Name == name))
        {
            Notify(false, "This category already exists.");
            return RedirectToAction(nameof(Index));
        }
        _db.Categories.Add(new Category { Name = name.Trim(), Description = description });
        await _db.SaveChangesAsync();
        Notify(true, "Category added.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var cat = await _db.Categories.FindAsync(id);
        if (cat == null) return NotFound();
        return View(cat);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        _db.Update(model);
        await _db.SaveChangesAsync();
        Notify(true, "Category updated.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var cat = await _db.Categories.Include(c => c.Cars).FirstOrDefaultAsync(c => c.Id == id);
        if (cat == null) return NotFound();
        if (cat.Cars.Any())
        {
            Notify(false, "This category contains cars and cannot be deleted.");
            return RedirectToAction(nameof(Index));
        }
        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        Notify(true, "Category deleted.");
        return RedirectToAction(nameof(Index));
    }
}
