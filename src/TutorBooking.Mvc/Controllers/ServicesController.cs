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

[Authorize]
[Route("Services")]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHubContext<ReservationHub> _hub;

    public ServicesController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IHubContext<ReservationHub> hub)
    {
        _db = db;
        _userManager = userManager;
        _hub = hub;
    }

    [AllowAnonymous]
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, int? subjectId, int? tutorId, string? sort, string viewMode = "grid")
    {
        var query = _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .Include(s => s.Availabilities)
            .Where(s => s.IsActive && s.Tutor.IsActive && !s.Tutor.IsHidden && !s.Subject.IsHidden);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(normalized) ||
                s.Description.ToLower().Contains(normalized) ||
                s.Tutor.FullName.ToLower().Contains(normalized) ||
                s.Subject.Name.ToLower().Contains(normalized));
        }

        if (subjectId.HasValue)
        {
            query = query.Where(s => s.SubjectId == subjectId);
        }

        if (tutorId.HasValue)
        {
            query = query.Where(s => s.TutorId == tutorId);
        }

        query = sort switch
        {
            "price_asc" => query.OrderBy(s => s.Price),
            "price_desc" => query.OrderByDescending(s => s.Price),
            "name_desc" => query.OrderByDescending(s => s.Name),
            "duration" => query.OrderBy(s => s.DurationMinutes),
            _ => query.OrderBy(s => s.Subject.DisplayOrder).ThenBy(s => s.Subject.Name).ThenBy(s => s.Tutor.DisplayOrder).ThenBy(s => s.Tutor.FullName)
        };

        var now = DateTime.Now;
        var services = await query.ToListAsync();

        var model = new ServiceBrowseViewModel
        {
            Search = search,
            SubjectId = subjectId,
            TutorId = tutorId,
            Sort = sort,
            ViewMode = viewMode == "list" ? "list" : "grid",
            Subjects = await _db.Subjects.Where(s => !s.IsHidden).OrderBy(s => s.Name)
                .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.Name, Selected = subjectId == s.Id })
                .ToListAsync(),
            Tutors = await _db.Tutors.Where(t => t.IsActive && !t.IsHidden).OrderBy(t => t.FullName)
                .Select(t => new SelectListItem { Value = t.Id.ToString(), Text = t.FullName, Selected = tutorId == t.Id })
                .ToListAsync(),
            Items = services.Select(s => new ServiceCardViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                SubjectName = s.Subject.Name,
                TutorName = s.Tutor.FullName,
                TutorPhotoUrl = s.Tutor.PhotoUrl,
                Price = s.Price,
                DurationMinutes = s.DurationMinutes,
                AvailableSlots = s.Availabilities.Count(a => a.IsActive && !a.IsBooked && a.StartAt > now)
            }).ToList()
        };

        return View(model);
    }

    [HttpGet("Details/{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var service = await _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .ThenInclude(t => t.TutorSubjects)
            .ThenInclude(ts => ts.Subject)
            .FirstOrDefaultAsync(s => s.Id == id && s.IsActive && !s.Tutor.IsHidden && !s.Subject.IsHidden);

        if (service is null)
        {
            return NotFound();
        }

        return PartialView("_ServiceDetailsModal", service);
    }

    [HttpGet("AvailableSlots")]
    [AllowAnonymous]
    public async Task<IActionResult> AvailableSlots(int serviceId, DateTime? date = null)
    {
        var now = DateTime.Now.AddMinutes(180);
        var query = _db.TutorAvailabilities
            .Include(a => a.Service).ThenInclude(s => s.Subject)
            .Include(a => a.Service).ThenInclude(s => s.Tutor)
            .Where(a => a.ServiceId == serviceId && a.IsActive && !a.IsBooked && a.StartAt > now &&
                        a.Service.IsActive && !a.Service.Subject.IsHidden && !a.Service.Tutor.IsHidden);

        if (date.HasValue)
        {
            var selectedDate = date.Value.Date;
            var nextDate = selectedDate.AddDays(1);
            query = query.Where(a => a.StartAt >= selectedDate && a.StartAt < nextDate);
        }

        var slots = await query
            .OrderBy(a => a.StartAt)
            .Take(100)
            .Select(a => new
            {
                id = a.Id,
                label = $"{a.StartAt:dd.MM.yyyy HH:mm}–{a.EndAt:HH:mm}",
                date = a.StartAt.ToString("yyyy-MM-dd"),
                startAt = a.StartAt
            })
            .ToListAsync();

        return Json(slots);
    }

    [HttpPost("CreateReservation")]
    [Authorize(Roles = AppRoles.User)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReservation(BookingCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Nie udało się utworzyć rezerwacji. Wybierz poprawny termin.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var slot = await _db.TutorAvailabilities
            .Include(a => a.Service)
            .FirstOrDefaultAsync(a =>
                a.Id == model.SelectedAvailabilityId &&
                a.ServiceId == model.ServiceId &&
                a.IsActive &&
                !a.IsBooked &&
                a.Service.IsActive && !a.Service.Subject.IsHidden && !a.Service.Tutor.IsHidden);

        if (slot is null || slot.StartAt <= DateTime.Now)
        {
            TempData["Error"] = "Wybrany termin jest już zajęty albo jest niepoprawny.";
            return RedirectToAction(nameof(Index));
        }

        slot.IsBooked = true;

        var reservation = new Reservation
        {
            UserId = user.Id,
            ServiceId = model.ServiceId,
            AvailabilityId = slot.Id,
            Notes = model.Notes,
            Status = ReservationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync();

        await _hub.Clients.All.SendAsync("ReservationChanged", new
        {
            reservationId = reservation.Id,
            status = reservation.Status.ToString(),
            message = "Utworzono nową rezerwację oczekującą na zatwierdzenie."
        });

        TempData["Success"] = "Rezerwacja została utworzona i oczekuje na zatwierdzenie administratora.";
        return Redirect("/UserDashboard/Reservations");
    }
}
