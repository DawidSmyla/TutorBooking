using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace TutorBooking.Mvc.ViewModels;

public class ServiceBrowseViewModel
{
    public string ViewMode { get; set; } = "grid";
    public string? Search { get; set; }
    public int? SubjectId { get; set; }
    public int? TutorId { get; set; }
    public string? Sort { get; set; }
    public List<SelectListItem> Subjects { get; set; } = new();
    public List<SelectListItem> Tutors { get; set; } = new();
    public List<ServiceCardViewModel> Items { get; set; } = new();
}

public class ServiceCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string TutorName { get; set; } = string.Empty;
    public string TutorPhotoUrl { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public int AvailableSlots { get; set; }
}

public class BookingCreateViewModel
{
    [Required]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Wybierz dostępny termin.")]
    public int SelectedAvailabilityId { get; set; }

    [StringLength(500, ErrorMessage = "Notatka może mieć maksymalnie 500 znaków.")]
    public string? Notes { get; set; }
}


public class UserCalendarViewModel
{
    public int? SubjectId { get; set; }
    public int? TutorId { get; set; }
    public string CalendarMode { get; set; } = "workweek";
    public DateTime WeekStart { get; set; } = DateTime.Today;
    public List<SelectListItem> Subjects { get; set; } = new();
    public List<SelectListItem> Tutors { get; set; } = new();
}
