using System.ComponentModel.DataAnnotations;

namespace TutorBooking.Mvc.Models;

public class Tutor
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Imię i nazwisko korepetytora jest wymagane.")]
    [StringLength(120, MinimumLength = 3)]
    public string FullName { get; set; } = string.Empty;

    [StringLength(500)]
    public string PhotoUrl { get; set; } = "/img/tutors/default.svg";

    [Required(ErrorMessage = "Opis krótki korepetytora jest wymagany.")]
    [StringLength(250)]
    public string Bio { get; set; } = string.Empty;

    [Required(ErrorMessage = "Opis długi korepetytora jest wymagany.")]
    [StringLength(380)]
    public string LongBio { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    [Range(0, 60)]
    public int YearsExperience { get; set; }

    [Range(0, 1000)]
    public decimal HourlyRate { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsHidden { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TutorSubject> TutorSubjects { get; set; } = new List<TutorSubject>();
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<TutorAvailability> Availabilities { get; set; } = new List<TutorAvailability>();
}
