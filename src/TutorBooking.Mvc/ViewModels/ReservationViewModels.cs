using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using TutorBooking.Mvc.Models;

namespace TutorBooking.Mvc.ViewModels;

public class UserDashboardViewModel
{
    public string UserFullName { get; set; } = string.Empty;
    public int ActiveReservations { get; set; }
    public int PendingReservations { get; set; }
    public int ApprovedReservations { get; set; }
    public List<ReservationListItemViewModel> Upcoming { get; set; } = new();
}

public class ReservationListItemViewModel
{
    public int Id { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string TutorName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public ReservationStatus Status { get; set; }
    public string? Notes { get; set; }
}

public class ReservationEditViewModel
{
    public int Id { get; set; }

    [Required]
    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;
    public string CurrentDateLabel { get; set; } = string.Empty;

    [Required(ErrorMessage = "Wybierz termin.")]
    public int SelectedAvailabilityId { get; set; }

    [StringLength(500, ErrorMessage = "Notatka może mieć maksymalnie 500 znaków.")]
    public string? Notes { get; set; }

    public List<SelectListItem> AvailableSlots { get; set; } = new();
}
