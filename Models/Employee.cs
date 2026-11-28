namespace CarRent.Models;

public class Employee
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public string Position { get; set; }

    [DataType(DataType.Date), Display(Name = "Hire date")]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Salary { get; set; }

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
