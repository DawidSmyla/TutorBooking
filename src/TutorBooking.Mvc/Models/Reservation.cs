using System.ComponentModel.DataAnnotations;

namespace TutorBooking.Mvc.Models;

public class Reservation
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = default!;

    [Required]
    public int ServiceId { get; set; }
    public Service Service { get; set; } = default!;

    [Required]
    public int AvailabilityId { get; set; }
    public TutorAvailability Availability { get; set; } = default!;

    [StringLength(500, ErrorMessage = "Notatka może mieć maksymalnie 500 znaków.")]
    public string? Notes { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
