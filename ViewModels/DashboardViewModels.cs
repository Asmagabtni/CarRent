namespace CarRent.ViewModels;

public class CustomerHomeVM
{
    public string FullName { get; set; }
    public int ActiveReservations { get; set; }
    public int RentalsCount { get; set; }
    public decimal TotalPaid { get; set; }
    public List<Reservation> Recent { get; set; } = new();
}

public class EmployeeHomeVM
{
    public List<Reservation> Pending { get; set; } = new();
    public List<Reservation> TodayPickups { get; set; } = new();
    public List<Rental> ActiveRentals { get; set; } = new();
}

public class AdminDashboardVM
{
    public int Cars { get; set; }
    public int Customers { get; set; }
    public int Employees { get; set; }
    public int PendingReservations { get; set; }
    public int ActiveRentals { get; set; }
    public decimal Revenue { get; set; }
    public decimal Expenses { get; set; }
    public Dictionary<string, int> CarsByStatus { get; set; } = new();
    public List<Reservation> Recent { get; set; } = new();
}

public class FleetDashboardVM
{
    public Dictionary<string, int> CarsByStatus { get; set; } = new();
    public int OpenMaintenance { get; set; }
    public int PendingDeliveries { get; set; }
    public int UnresolvedDamages { get; set; }
    public List<Rental> ReturnsToInspect { get; set; } = new();
    public List<Maintenance> OpenMaintenances { get; set; } = new();
}

public class MonthlyRow
{
    public string Month { get; set; }
    public decimal Revenue { get; set; }
    public decimal Expenses { get; set; }
}

public class TopCarRow
{
    public string Name { get; set; }
    public int Reservations { get; set; }
    public decimal Revenue { get; set; }
}

public class ReportVM
{
    public List<MonthlyRow> Months { get; set; } = new();
    public List<TopCarRow> TopCars { get; set; } = new();
}

// Une carte de statistique (partial _StatCard) : libellé, valeur, icône Bootstrap, couleur (blue, sky, indigo, cyan, navy, ocean)
public record StatCardVM(string Label, string Value, string Icon, string Tone = "blue");
