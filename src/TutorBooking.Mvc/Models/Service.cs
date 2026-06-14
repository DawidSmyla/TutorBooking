using System.ComponentModel.DataAnnotations;

namespace TutorBooking.Mvc.Models;

public class Service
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

    [Required]
    public int TutorId { get; set; }
    public Tutor Tutor { get; set; } = default!;

    [Required]
    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = default!;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TutorAvailability> Availabilities { get; set; } = new List<TutorAvailability>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
