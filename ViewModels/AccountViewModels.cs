namespace CarRent.ViewModels;

public class LoginVM
{
    [Required, EmailAddress]
    public string Email { get; set; }

    [Required, DataType(DataType.Password)]
    public string Password { get; set; }

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}

public class RegisterVM
{
    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; }

    [Required, EmailAddress]
    public string Email { get; set; }

    [Phone, Display(Name = "Phone")]
    public string PhoneNumber { get; set; }

    public string Address { get; set; }

    [Display(Name = "Driving license number")]
    public string LicenseNumber { get; set; }

    [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password)]
    public string Password { get; set; }

    [DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare("Password", ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; }
}

public class ProfileVM
{
    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; }

    public string Email { get; set; }

    [Phone, Display(Name = "Phone")]
    public string PhoneNumber { get; set; }

    public string Address { get; set; }

    [Display(Name = "Driving license number")]
    public string LicenseNumber { get; set; }

    public bool IsCustomer { get; set; }

    [DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; }

    [DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; }
}
