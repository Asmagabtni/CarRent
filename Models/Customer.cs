namespace CarRent.Models;

public class Customer
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public string Address { get; set; }

    [Display(Name = "Driving license")]
    public string LicenseNumber { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
