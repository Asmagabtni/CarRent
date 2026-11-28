using System.Text.RegularExpressions;

namespace CarRent.Helpers;

// Petites fonctions utilisées dans les vues (couleurs de statut, argent, dates)
public static class Ui
{
    // Nom de la couleur d'un statut -> classe CSS "status-xxx" (voir wwwroot/css/site.css)
    public static string Color(object status) => status?.ToString() switch
    {
        "Available" or "Confirmed" or "Completed" or "Delivered" or "Ready" => "success",
        "Active" or "Rented" or "Prepared" or "InProgress" => "primary",
        "Reserved" or "Created" or "Assigned" or "Cleaning" or "NeedsCleaning" => "info",
        "Pending" or "Requested" or "Returned" => "warning",
        "Maintenance" or "Rejected" or "NeedsRepair" => "danger",
        "Cancelled" or "Closed" or "Collected" => "dark",
        _ => "secondary"
    };

    // "NeedsCleaning" -> "Needs cleaning"
    public static string Label(object value)
    {
        var text = Regex.Replace(value?.ToString() ?? "", "(?<=[a-z])(?=[A-Z])", " ");
        return text.Length > 1 ? text[0] + text.Substring(1).ToLowerInvariant() : text;
    }

    public static string Money(decimal value) => value.ToString("N2") + " TND";

    public static string Date(DateTime value) => value.ToString("dd/MM/yyyy");

    public static string Period(DateTime start, DateTime end) => Date(start) + " - " + Date(end);
}
