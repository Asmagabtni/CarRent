namespace CarRent.ViewModels;

public class StaffVM
{
    public int Id { get; set; }

    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; }

    [Phone, Display(Name = "Phone")]
    public string PhoneNumber { get; set; }

    [Required]
    public string Role { get; set; } = AppRoles.Employee;

    public string Position { get; set; }

    [Range(0, 1000000)]
    public decimal Salary { get; set; }

    [DataType(DataType.Date), Display(Name = "Hire date")]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [DataType(DataType.Password)]
    public string Password { get; set; }
}

public class CustomerVM
{
    public int Id { get; set; }

    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; }

    [Phone, Display(Name = "Phone")]
    public string PhoneNumber { get; set; }

    public string Address { get; set; }

    [Display(Name = "Driving license number")]
    public string LicenseNumber { get; set; }

    [DataType(DataType.Password)]
    public string Password { get; set; }
}

public class ReservationVM
{
    public int CarId { get; set; }

    [Display(Name = "Customer")]
    public int? CustomerId { get; set; }

    [DataType(DataType.Date), Display(Name = "Start date")]
    public DateTime StartDate { get; set; } = DateTime.Today.AddDays(1);

    [DataType(DataType.Date), Display(Name = "End date")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(3);

    [Display(Name = "Pickup method")]
    public PickupMethod PickupMethod { get; set; }

    [Display(Name = "Delivery address")]
    public string DeliveryAddress { get; set; }

    public string Notes { get; set; }
}
