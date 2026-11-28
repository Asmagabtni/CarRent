namespace CarRent.Data;

// Petites méthodes réutilisables : évitent de recopier les mêmes requêtes dans plusieurs contrôleurs
public static class DbExtensions
{
    // Le client lié à un compte utilisateur
    public static Task<Customer> CustomerOfAsync(this ApplicationDbContext db, string userId) =>
        db.Customers.FirstOrDefaultAsync(c => c.UserId == userId);

    // Réservations avec la voiture et le client (+ son compte)
    public static IQueryable<Reservation> WithCarAndCustomer(this IQueryable<Reservation> query) =>
        query.Include(r => r.Car).Include(r => r.Customer).ThenInclude(c => c.User);

    // Nombre de voitures par statut (tous les statuts sont présents, même à 0)
    public static async Task<Dictionary<string, int>> CarsByStatusAsync(this ApplicationDbContext db)
    {
        var groups = await db.Cars.GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();

        return Enum.GetValues<CarStatus>().ToDictionary(
            status => status.ToString(),
            status => groups.Where(g => g.Status == status).Select(g => g.Count).FirstOrDefault());
    }

    // Liste déroulante "Marque Modèle (plaque)"
    public static async Task<SelectList> CarSelectListAsync(this ApplicationDbContext db, int? selected = null)
    {
        var cars = await db.Cars.OrderBy(c => c.Brand)
            .Select(c => new { c.Id, Name = c.Brand + " " + c.Model + " (" + c.PlateNumber + ")" })
            .ToListAsync();
        return new SelectList(cars, "Id", "Name", selected);
    }
}
