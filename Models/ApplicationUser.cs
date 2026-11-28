namespace CarRent.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
