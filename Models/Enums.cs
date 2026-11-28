namespace CarRent.Models;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Employee = "Employee";
    public const string Customer = "Customer";
    public const string FleetManager = "FleetManager";
    public static readonly string[] All = { Admin, Employee, Customer, FleetManager };
}

public enum CarStatus { Available, Reserved, Rented, Maintenance, Cleaning, Unavailable }
public enum ReservationStatus { Pending, Confirmed, Rejected, Cancelled, Completed }
public enum PickupMethod { Agency, Delivery }
public enum RentalStatus { Created, Active, Returned, Closed }
public enum PaymentMethod { Cash, Card, Transfer }
public enum MaintenanceType { Repair, Cleaning, Inspection }
public enum MaintenanceStatus { Pending, InProgress, Completed }
public enum DeliveryStatus { Requested, Assigned, Prepared, Delivered, Collected }
public enum ExpenseType { Maintenance, Delivery, Other }
public enum InspectionResult { Ready, NeedsCleaning, NeedsRepair }
