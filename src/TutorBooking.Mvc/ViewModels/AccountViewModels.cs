using System.ComponentModel.DataAnnotations;

namespace TutorBooking.Mvc.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Adres e-mail jest wymagany.")]
    [EmailAddress(ErrorMessage = "Błędny format adresu e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hasło jest wymagane.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Imię i nazwisko jest wymagane.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Imię i nazwisko musi mieć 3–100 znaków.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres e-mail jest wymagany.")]
    [EmailAddress(ErrorMessage = "Błędny format adresu e-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hasło jest wymagane.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło powinno:\n- mieć co najmniej 8 znaków\n- zawierać małą literę\n- zawierać wielką literę\n- zawierać cyfrę\n- zawierać znak specjalny")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Potwierdzenie hasła jest wymagane.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Podane hasła nie są identyczne")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
