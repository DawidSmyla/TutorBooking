using System.ComponentModel.DataAnnotations;

namespace TutorBooking.Mvc.Models;

public class TutorAvailability
{
    public int Id { get; set; }

    [Required]
    public int TutorId { get; set; }
    public Tutor Tutor { get; set; } = default!;

    [Required]
    public int ServiceId { get; set; }
    public Service Service { get; set; } = default!;

    [Required]
    public DateTime StartAt { get; set; }

    [Required]
    public DateTime EndAt { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsBooked { get; set; } = false;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
