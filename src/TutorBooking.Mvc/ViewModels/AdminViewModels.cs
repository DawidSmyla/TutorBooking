using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TutorBooking.Mvc.Models;

namespace TutorBooking.Mvc.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalReservations { get; set; }
    public int PendingReservations { get; set; }
    public int ApprovedReservations { get; set; }
    public int RejectedReservations { get; set; }
    public int CancelledReservations { get; set; }
    public int ActiveServices { get; set; }
    public int FreeSlots { get; set; }
    public decimal CurrentMonthRevenue { get; set; }
    public List<AdminReservationRowViewModel> LatestReservations { get; set; } = new();
}

public class AdminReservationRowViewModel
{
    public int Id { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public ReservationStatus Status { get; set; }
}

public class AdminServiceFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nazwa usługi jest wymagana.")]
    [StringLength(120, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis usługi jest wymagany.")]
    [StringLength(1200, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Range(1, 9999, ErrorMessage = "Cena musi być większa od 0.")]
    public decimal Price { get; set; }

    [Range(15, 240, ErrorMessage = "Czas trwania musi mieścić się w zakresie 15–240 minut.")]
    public int DurationMinutes { get; set; } = 60;

    [Required(ErrorMessage = "Wybierz korepetytora.")]
    public int TutorId { get; set; }

    [Required(ErrorMessage = "Wybierz przedmiot.")]
    public int SubjectId { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsActiveBlocked { get; set; }
    public string? ActiveBlockedReason { get; set; }
    public List<SelectListItem> Tutors { get; set; } = new();
    public List<SelectListItem> Subjects { get; set; } = new();
}

public class AvailabilityFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Wybierz usługę.")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Wybierz datę i godzinę rozpoczęcia.")]
    public DateTime StartAt { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(16);

    [Required(ErrorMessage = "Wybierz datę i godzinę zakończenia.")]
    public DateTime EndAt { get; set; } = DateTime.Now.AddDays(1).Date.AddHours(17);

    public bool IsActive { get; set; } = true;
    public List<SelectListItem> Services { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartAt <= DateTime.Now)
        {
            yield return new ValidationResult("Termin musi być w przyszłości.", new[] { nameof(StartAt) });
        }

        if (EndAt <= StartAt)
        {
            yield return new ValidationResult("Godzina zakończenia musi być późniejsza niż rozpoczęcia.", new[] { nameof(EndAt) });
        }

        if ((EndAt - StartAt).TotalMinutes is < 15 or > 240)
        {
            yield return new ValidationResult("Termin musi trwać od 15 do 240 minut.", new[] { nameof(EndAt) });
        }
    }
}

public class AdminCreateReservationViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Wybierz użytkownika.")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Wybierz usługę.")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Wybierz termin.")]
    public int SelectedAvailabilityId { get; set; }

    [StringLength(500, ErrorMessage = "Notatka może mieć maksymalnie 500 znaków.")]
    public string? Notes { get; set; }

    public List<SelectListItem> Users { get; set; } = new();
    public List<SelectListItem> Services { get; set; } = new();
    public List<SelectListItem> AvailableSlots { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SelectedAvailabilityId <= 0)
        {
            yield return new ValidationResult("Wybierz dostępny termin z listy.", new[] { nameof(SelectedAvailabilityId) });
        }
    }
}


public class AdminReservationEditViewModel : IValidatableObject
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public int CurrentAvailabilityId { get; set; }
    public string ReservationLabel { get; set; } = string.Empty;

    [Required(ErrorMessage = "Wybierz termin.")]
    public int SelectedAvailabilityId { get; set; }

    [StringLength(500, ErrorMessage = "Notatka może mieć maksymalnie 500 znaków.")]
    public string? Notes { get; set; }

    public ReservationStatus DesiredStatus { get; set; }

    public List<SelectListItem> AvailableSlots { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SelectedAvailabilityId <= 0)
        {
            yield return new ValidationResult("Wybierz termin albo anuluj rezerwację.", new[] { nameof(SelectedAvailabilityId) });
        }
    }
}

public class AdminSubjectFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nazwa przedmiotu jest wymagana.")]
    [StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis krótki przedmiotu jest wymagany.")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis długi przedmiotu jest wymagany.")]
    [StringLength(1200)]
    public string LongDescription { get; set; } = string.Empty;

    [Required(ErrorMessage = "Symbol jest wymagany.")]
    [StringLength(80)]
    public string IconCss { get; set; } = "📘";

    [StringLength(20)]
    public string SymbolType { get; set; } = "emoji";

    [StringLength(500)]
    public string? SymbolImagePath { get; set; }

    public bool IsHidden { get; set; }

    public bool CanDelete { get; set; }
    public string? DeleteBlockedReason { get; set; }
}

public class AdminTutorFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Imię i nazwisko korepetytora jest wymagane.")]
    [StringLength(120, MinimumLength = 3)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(500)]
    public string PhotoUrl { get; set; } = "/img/tutors/default.svg";

    [Required(ErrorMessage = "Opis krótki korepetytora jest wymagany.")]
    [StringLength(250, ErrorMessage = "Opis jest zbyt długi. Przekroczono maksymalną liczbę 250 znaków.")]
    public string Bio { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis długi korepetytora jest wymagany.")]
    [StringLength(380, ErrorMessage = "Opis jest zbyt długi. Przekroczono maksymalną liczbę 380 znaków.")]
    public string LongBio { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Błędny format adresu e-mail")]
    [StringLength(256)]
    public string? Email { get; set; }

    [Range(0, 1000, ErrorMessage = "Stawka godzinowa musi być wartością od 0 do 1000 PLN.")]
    public decimal HourlyRate { get; set; }

    public bool IsHidden { get; set; }

    public bool CanDelete { get; set; }
    public string? DeleteBlockedReason { get; set; }

    [MinLength(1, ErrorMessage = "Wybierz przynajmniej jeden przedmiot.")]
    public List<int> SelectedSubjectIds { get; set; } = new();

    public List<SelectListItem> Subjects { get; set; } = new();
}
