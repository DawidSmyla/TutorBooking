using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Data;
using TutorBooking.Mvc.Hubs;
using TutorBooking.Mvc.Models;
using TutorBooking.Mvc.ViewModels;

namespace TutorBooking.Mvc.Controllers;

[Authorize(Roles = AppRoles.Admin)]
[Route("Admin/Reservations")]
public class AdminReservationsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<ReservationHub> _hub;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminReservationsController(ApplicationDbContext db, IHubContext<ReservationHub> hub, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _hub = hub;
        _userManager = userManager;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? status, DateTime? dateFrom, DateTime? dateTo)
    {
        ViewData["LiveRefresh"] = true;

        var query = BuildFilteredQuery(search, status, dateFrom, dateTo);

        var reservations = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
        ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
        return View(reservations);
    }


    private IQueryable<Reservation> BuildFilteredQuery(string? search, string? status, DateTime? dateFrom, DateTime? dateTo)
    {
        var query = _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Service).ThenInclude(s => s.Subject)
            .Include(r => r.Service).ThenInclude(s => s.Tutor)
            .Include(r => r.Availability)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            var idMatch = int.TryParse(normalized, out var parsedId) ? parsedId : (int?)null;
            query = query.Where(r =>
                (idMatch.HasValue && r.Id == idMatch.Value) ||
                r.User.FullName.ToLower().Contains(normalized) ||
                (r.User.Email ?? "").ToLower().Contains(normalized) ||
                r.Service.Name.ToLower().Contains(normalized) ||
                r.Service.Subject.Name.ToLower().Contains(normalized) ||
                r.Service.Tutor.FullName.ToLower().Contains(normalized));
        }

        if (Enum.TryParse<ReservationStatus>(status, out var parsed))
        {
            query = query.Where(r => r.Status == parsed);
        }

        if (dateFrom.HasValue)
        {
            query = query.Where(r => r.Availability.StartAt >= dateFrom.Value.Date);
        }

        if (dateTo.HasValue)
        {
            var exclusiveTo = dateTo.Value.Date.AddDays(1);
            query = query.Where(r => r.Availability.StartAt < exclusiveTo);
        }

        return query;
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create(int? serviceId, int? availabilityId)
    {
        var model = new AdminCreateReservationViewModel
        {
            ServiceId = serviceId ?? 0,
            SelectedAvailabilityId = availabilityId ?? 0
        };
        await PopulateCreateListsAsync(model);
        return View(model);
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCreateReservationViewModel model)
    {
        var slot = await _db.TutorAvailabilities
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a =>
                a.Id == model.SelectedAvailabilityId &&
                a.ServiceId == model.ServiceId &&
                a.IsActive &&
                !a.IsBooked);

        if (slot is null || slot.StartAt <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(model.SelectedAvailabilityId), "Wybrany termin jest już zajęty albo niepoprawny.");
        }

        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user is null || !await _userManager.IsInRoleAsync(user, AppRoles.User))
        {
            ModelState.AddModelError(nameof(model.UserId), "Wybierz istniejące konto użytkownika.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCreateListsAsync(model);
            return View(model);
        }

        slot!.IsBooked = true;

        var reservation = new Reservation
        {
            UserId = model.UserId,
            ServiceId = model.ServiceId,
            AvailabilityId = slot.Id,
            Notes = model.Notes,
            Status = ReservationStatus.Approved,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        await NotifyReservationChangedAsync(reservation.Id, reservation.Status, "Administrator dodał i zatwierdził rezerwację.");

        TempData["Success"] = "Rezerwacja została dodana jako zatwierdzona.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Service).ThenInclude(s => s.Subject)
            .Include(r => r.Service).ThenInclude(s => s.Tutor)
            .Include(r => r.Availability)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
        {
            return NotFound();
        }

        var model = new AdminReservationEditViewModel
        {
            Id = reservation.Id,
            ServiceId = reservation.ServiceId,
            CurrentAvailabilityId = reservation.AvailabilityId,
            SelectedAvailabilityId = reservation.AvailabilityId,
            Notes = reservation.Notes,
            DesiredStatus = reservation.Status,
            ReservationLabel = $"{reservation.User.FullName} — {reservation.Service.Name} — {reservation.Availability.StartAt:dd.MM.yyyy HH:mm}"
        };

        await PopulateEditSlotsAsync(model);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return PartialView("_EditModal", model);
        }

        return PartialView("_EditModal", model);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminReservationEditViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var reservation = await _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Availability)
            .Include(r => r.Service)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
        {
            return NotFound();
        }

        model.ServiceId = reservation.ServiceId;
        model.CurrentAvailabilityId = reservation.AvailabilityId;
        model.ReservationLabel = $"{reservation.User.FullName} — {reservation.Service.Name} — {reservation.Availability.StartAt:dd.MM.yyyy HH:mm}";

        if (model.DesiredStatus == ReservationStatus.Rejected && string.IsNullOrWhiteSpace(model.Notes))
        {
            ModelState.AddModelError(nameof(model.Notes), "Podaj uzasadnienie odrzucenia. Będzie ono widoczne dla użytkownika jako notatka.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateEditSlotsAsync(model);
            return PartialView("_EditModal", model);
        }

        if (model.SelectedAvailabilityId != reservation.AvailabilityId)
        {
            var newSlot = await _db.TutorAvailabilities.FirstOrDefaultAsync(a =>
                a.Id == model.SelectedAvailabilityId &&
                a.ServiceId == reservation.ServiceId &&
                a.IsActive &&
                !a.IsBooked &&
                a.StartAt > DateTime.Now);

            if (newSlot is null)
            {
                ModelState.AddModelError(nameof(model.SelectedAvailabilityId), "Wybrany termin nie jest już dostępny.");
                await PopulateEditSlotsAsync(model);
                return PartialView("_EditModal", model);
            }

            reservation.Availability.IsBooked = false;
            newSlot.IsBooked = true;
            reservation.AvailabilityId = newSlot.Id;

            if (reservation.Status is ReservationStatus.Cancelled or ReservationStatus.Rejected)
            {
                reservation.Status = ReservationStatus.Approved;
            }
        }

        reservation.Status = model.DesiredStatus;
        var currentSlot = await _db.TutorAvailabilities.FirstAsync(a => a.Id == reservation.AvailabilityId);
        currentSlot.IsBooked = reservation.Status is not (ReservationStatus.Cancelled or ReservationStatus.Rejected);

        reservation.Notes = model.Notes;
        reservation.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await NotifyReservationChangedAsync(reservation.Id, reservation.Status, "Administrator zmienił rezerwację.");

        TempData["Success"] = "Rezerwacja została zaktualizowana.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Approve/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var reservation = await _db.Reservations.FindAsync(id);
        if (reservation is null)
        {
            return NotFound();
        }

        reservation.Status = ReservationStatus.Approved;
        reservation.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await NotifyReservationChangedAsync(reservation.Id, reservation.Status, "Administrator zatwierdził rezerwację.");

        TempData["Success"] = "Rezerwacja została zatwierdzona.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Reject/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string rejectionReason)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Availability)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(rejectionReason))
        {
            TempData["Error"] = "Podaj uzasadnienie odrzucenia rezerwacji.";
            return RedirectToAction(nameof(Index));
        }

        reservation.Status = ReservationStatus.Rejected;
        reservation.UpdatedAt = DateTime.UtcNow;
        reservation.Availability.IsBooked = false;
        reservation.Notes = rejectionReason.Trim();
        await _db.SaveChangesAsync();

        await NotifyReservationChangedAsync(reservation.Id, reservation.Status, "Administrator odrzucił rezerwację.");

        TempData["Success"] = "Rezerwacja została odrzucona, a termin wrócił do puli.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("ExportCsv")]
    public async Task<IActionResult> ExportCsv(string? search, string? status, DateTime? dateFrom, DateTime? dateTo)
    {
        var reservations = await BuildFilteredQuery(search, status, dateFrom, dateTo)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Id;UserEmail;Przedmiot;Usługa;Korepetytor;Start;Koniec;Status;Notatka");
        foreach (var r in reservations)
        {
            sb.AppendLine(string.Join(';',
                r.Id,
                Csv(r.User.Email ?? ""),
                Csv(r.Service.Subject.Name),
                Csv(r.Service.Name),
                Csv(r.Service.Tutor.FullName),
                r.Availability.StartAt.ToString("yyyy-MM-dd HH:mm"),
                r.Availability.EndAt.ToString("yyyy-MM-dd HH:mm"),
                r.Status,
                Csv(r.Notes ?? "")));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "rezerwacje-admin.csv");
    }

    private async Task PopulateCreateListsAsync(AdminCreateReservationViewModel model)
    {
        var users = await _userManager.GetUsersInRoleAsync(AppRoles.User);
        model.Users = users
            .OrderBy(u => u.FullName)
            .Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FullName} ({u.Email})",
                Selected = u.Id == model.UserId
            })
            .ToList();

        var services = await _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .Where(s => s.IsActive && s.Tutor.IsActive && !s.Tutor.IsHidden && !s.Subject.IsHidden)
            .OrderBy(s => s.Subject.Name)
            .ThenBy(s => s.Tutor.FullName)
            .ToListAsync();

        model.Services = services
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = $"{s.Subject.Name} — {s.Tutor.FullName} — {s.Price:0.00} zł",
                Selected = s.Id == model.ServiceId
            })
            .ToList();

        if (model.ServiceId > 0)
        {
            var now = DateTime.Now;
            var slots = await _db.TutorAvailabilities
                .Where(a => a.ServiceId == model.ServiceId && a.IsActive && !a.IsBooked && a.StartAt > now)
                .OrderBy(a => a.StartAt)
                .ToListAsync();

            model.AvailableSlots = slots
                .Select(a => new SelectListItem
                {
                    Value = a.Id.ToString(),
                    Text = $"{a.StartAt:dd.MM.yyyy HH:mm}–{a.EndAt:HH:mm}",
                    Selected = a.Id == model.SelectedAvailabilityId
                })
                .ToList();
        }
    }

    private async Task PopulateEditSlotsAsync(AdminReservationEditViewModel model)
    {
        var now = DateTime.Now;
        var slots = await _db.TutorAvailabilities
            .Where(a => a.ServiceId == model.ServiceId &&
                        (a.Id == model.CurrentAvailabilityId || (a.IsActive && !a.IsBooked && a.StartAt > now)))
            .OrderBy(a => a.StartAt)
            .ToListAsync();

        model.AvailableSlots = slots
            .Select(a => new SelectListItem
            {
                Value = a.Id.ToString(),
                Text = $"{a.StartAt:dd.MM.yyyy HH:mm}–{a.EndAt:HH:mm}" + (a.Id == model.CurrentAvailabilityId ? " (obecny)" : ""),
                Selected = a.Id == model.SelectedAvailabilityId
            })
            .ToList();
    }

    private async Task NotifyReservationChangedAsync(int reservationId, ReservationStatus status, string message)
    {
        await _hub.Clients.All.SendAsync("ReservationChanged", new
        {
            reservationId,
            status = status.ToString(),
            message
        });
    }

    private static string Csv(string value)
    {
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
