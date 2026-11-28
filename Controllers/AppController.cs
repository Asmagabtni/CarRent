namespace CarRent.Controllers;

// Classe de base : outils communs à tous les contrôleurs
public abstract class AppController : Controller
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    protected bool IsStaff => User.IsInRole(AppRoles.Admin) || User.IsInRole(AppRoles.Employee);

    // Affiche un message vert (succès) ou rouge (erreur) à la page suivante
    protected void Notify(bool ok, string message) => TempData[ok ? "Success" : "Error"] = message;
}
