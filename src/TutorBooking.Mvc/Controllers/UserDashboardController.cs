using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Data;
using TutorBooking.Mvc.Hubs;
using TutorBooking.Mvc.Models;
using TutorBooking.Mvc.ViewModels;

namespace TutorBooking.Mvc.Controllers;

[Authorize(Roles = AppRoles.User)]
public class UserDashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHubContext<ReservationHub> _hub;

    public UserDashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IHubContext<ReservationHub> hub)
    {
        _db = db;
        _userManager = userManager;
        _hub = hub;
    }

    [HttpGet("/UserDashboard")]
    public async Task<IActionResult> Index()
    {
        ViewData["LiveRefresh"] = true;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var user = await _userManager.GetUserAsync(User);
        var now = DateTime.Now;

        var reservations = _db.Reservations
            .Include(r => r.Service).ThenInclude(s => s.Subject)
            .Include(r => r.Service).ThenInclude(s => s.Tutor)
            .Include(r => r.Availability)
            .Where(r => r.UserId == userId);

        var model = new UserDashboardViewModel
        {
            UserFullName = user?.FullName ?? User.Identity?.Name ?? "Użytkownik",
            ActiveReservations = await reservations.CountAsync(r => r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.Rejected),
            PendingReservations = await reservations.CountAsync(r => r.Status == ReservationStatus.Pending),
            ApprovedReservations = await reservations.CountAsync(r => r.Status == ReservationStatus.Approved),
            Upcoming = await reservations
                .Where(r => r.Availability.StartAt >= now && r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.Rejected)
                .OrderBy(r => r.Availability.StartAt)
                .Take(5)
                .Select(r => new ReservationListItemViewModel
                {
                    Id = r.Id,
                    ServiceName = r.Service.Name,
                    TutorName = r.Service.Tutor.FullName,
                    SubjectName = r.Service.Subject.Name,
                    StartAt = r.Availability.StartAt,
                    EndAt = r.Availability.EndAt,
                    Status = r.Status,
                    Notes = r.Notes
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet("/UserDashboard/Reservations")]
    public async Task<IActionResult> Reservations()
    {
        ViewData["LiveRefresh"] = true;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var model = await _db.Reservations
            .Include(r => r.Service).ThenInclude(s => s.Subject)
            .Include(r => r.Service).ThenInclude(s => s.Tutor)
            .Include(r => r.Availability)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReservationListItemViewModel
            {
                Id = r.Id,
                ServiceName = r.Service.Name,
                TutorName = r.Service.Tutor.FullName,
                SubjectName = r.Service.Subject.Name,
                StartAt = r.Availability.StartAt,
                EndAt = r.Availability.EndAt,
                Status = r.Status,
                Notes = r.Notes
            })
            .ToListAsync();

        return View(model);
    }

    [HttpGet("/UserDashboard/Edit")]
    public IActionResult EditMissingId()
    {
        TempData["Error"] = "Wybierz rezerwację z listy, aby ją przełożyć.";
        return Redirect("/UserDashboard/Reservations");
    }

    [HttpGet("/UserDashboard/Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var reservation = await _db.Reservations
            .Include(r => r.Service)
            .Include(r => r.Availability)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation is null)
        {
            return NotFound();
        }

        if (reservation.Status is ReservationStatus.Cancelled or ReservationStatus.Rejected)
        {
            TempData["Error"] = "Nie można edytować anulowanej lub odrzuconej rezerwacji.";
            return Redirect("/UserDashboard/Reservations");
        }

        var model = new ReservationEditViewModel
        {
            Id = reservation.Id,
            ServiceId = reservation.ServiceId,
            ServiceName = reservation.Service.Name,
            CurrentDateLabel = $"{reservation.Availability.StartAt:dd.MM.yyyy HH:mm}–{reservation.Availability.EndAt:HH:mm}",
            SelectedAvailabilityId = reservation.AvailabilityId,
            Notes = reservation.Notes
        };

        await FillSlotsAsync(model, reservation.AvailabilityId);
        return View(model);
    }

    [HttpPost("/UserDashboard/Edit")]
    [HttpPost("/UserDashboard/Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, ReservationEditViewModel model)
    {
        if (id.HasValue && model.Id == 0)
        {
            model.Id = id.Value;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var reservation = await _db.Reservations
            .Include(r => r.Availability)
            .FirstOrDefaultAsync(r => r.Id == model.Id && r.UserId == userId);

        if (reservation is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await FillSlotsAsync(model, reservation.AvailabilityId);
            return View(model);
        }

        if (reservation.Status is ReservationStatus.Cancelled or ReservationStatus.Rejected)
        {
            TempData["Error"] = "Nie można edytować anulowanej lub odrzuconej rezerwacji.";
            return Redirect("/UserDashboard/Reservations");
        }

        if (model.SelectedAvailabilityId != reservation.AvailabilityId)
        {
            var newSlot = await _db.TutorAvailabilities
                .FirstOrDefaultAsync(a => a.Id == model.SelectedAvailabilityId && a.ServiceId == reservation.ServiceId && a.IsActive && !a.IsBooked && a.StartAt > DateTime.Now);

            if (newSlot is null)
            {
                ModelState.AddModelError(nameof(model.SelectedAvailabilityId), "Wybrany termin nie jest dostępny.");
                await FillSlotsAsync(model, reservation.AvailabilityId);
                return View(model);
            }

            reservation.Availability.IsBooked = false;
            newSlot.IsBooked = true;
            reservation.AvailabilityId = newSlot.Id;
        }

        reservation.Notes = model.Notes;
        reservation.Status = ReservationStatus.Pending;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        await _hub.Clients.All.SendAsync("ReservationChanged", new
        {
            reservationId = reservation.Id,
            status = reservation.Status.ToString(),
            message = "Użytkownik zmienił rezerwację."
        });

        TempData["Success"] = "Rezerwacja została zaktualizowana i ponownie oczekuje na zatwierdzenie.";
        return Redirect("/UserDashboard/Reservations");
    }

    [HttpPost("/UserDashboard/Cancel/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var reservation = await _db.Reservations
            .Include(r => r.Availability)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);

        if (reservation is null)
        {
            return NotFound();
        }

        if (reservation.Status != ReservationStatus.Cancelled)
        {
            reservation.Status = ReservationStatus.Cancelled;
            reservation.UpdatedAt = DateTime.UtcNow;
            reservation.Availability.IsBooked = false;
            await _db.SaveChangesAsync();

            await _hub.Clients.All.SendAsync("ReservationChanged", new
            {
                reservationId = reservation.Id,
                status = reservation.Status.ToString(),
                message = "Użytkownik anulował rezerwację."
            });
        }

        TempData["Success"] = "Rezerwacja została anulowana.";
        return Redirect("/UserDashboard/Reservations");
    }

    [HttpGet("/UserDashboard/ExportCsv")]
    public async Task<IActionResult> ExportCsv()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var reservations = await _db.Reservations
            .Include(r => r.Service).ThenInclude(s => s.Subject)
            .Include(r => r.Service).ThenInclude(s => s.Tutor)
            .Include(r => r.Availability)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Id;Przedmiot;Usługa;Korepetytor;Start;Koniec;Status;Notatka");
        foreach (var r in reservations)
        {
            sb.AppendLine(string.Join(';',
                r.Id,
                Csv(r.Service.Subject.Name),
                Csv(r.Service.Name),
                Csv(r.Service.Tutor.FullName),
                r.Availability.StartAt.ToString("yyyy-MM-dd HH:mm"),
                r.Availability.EndAt.ToString("yyyy-MM-dd HH:mm"),
                r.Status,
                Csv(r.Notes ?? string.Empty)));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "moje-rezerwacje.csv");
    }

    private async Task FillSlotsAsync(ReservationEditViewModel model, int currentAvailabilityId)
    {
        model.AvailableSlots = await _db.TutorAvailabilities
            .Where(a => a.ServiceId == model.ServiceId && a.IsActive && ((!a.IsBooked && a.StartAt > DateTime.Now) || a.Id == currentAvailabilityId))
            .OrderBy(a => a.StartAt)
            .Select(a => new SelectListItem
            {
                Value = a.Id.ToString(),
                Text = $"{a.StartAt:dd.MM.yyyy HH:mm}–{a.EndAt:HH:mm}" + (a.Id == currentAvailabilityId ? " (obecny)" : ""),
                Selected = a.Id == model.SelectedAvailabilityId
            })
            .ToListAsync();
    }

    private static string Csv(string value)
    {
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
