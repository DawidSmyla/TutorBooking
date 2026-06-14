using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Constants;
using TutorBooking.Mvc.Data;
using TutorBooking.Mvc.Models;
using TutorBooking.Mvc.ViewModels;

namespace TutorBooking.Mvc.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminDashboardController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminDashboardController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["LiveRefresh"] = true;

        var now = DateTime.Now;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);

        var latest = await _db.Reservations
            .Include(r => r.User)
            .Include(r => r.Service)
            .Include(r => r.Availability)
            .OrderByDescending(r => r.CreatedAt)
            .Take(8)
            .Select(r => new AdminReservationRowViewModel
            {
                Id = r.Id,
                UserEmail = r.User.Email ?? "",
                ServiceName = r.Service.Name,
                StartAt = r.Availability.StartAt,
                Status = r.Status
            })
            .ToListAsync();

        var model = new AdminDashboardViewModel
        {
            TotalReservations = await _db.Reservations.CountAsync(),
            PendingReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending),
            ApprovedReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Approved),
            RejectedReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Rejected),
            CancelledReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Cancelled),
            ActiveServices = await _db.Services.CountAsync(s => s.IsActive),
            FreeSlots = await _db.TutorAvailabilities.CountAsync(a => a.IsActive && !a.IsBooked && a.StartAt > now),
            CurrentMonthRevenue = await _db.Reservations
                .Include(r => r.Service)
                .Where(r => r.Status == ReservationStatus.Approved && r.CreatedAt >= startOfMonth)
                .Select(r => (decimal?)r.Service.Price)
                .SumAsync() ?? 0m,
            LatestReservations = latest
        };

        return View(model);
    }

    public IActionResult Calendar()
    {
        return RedirectToAction("Index", "AdminAvailabilities", new { view = "calendar" });
    }
}
