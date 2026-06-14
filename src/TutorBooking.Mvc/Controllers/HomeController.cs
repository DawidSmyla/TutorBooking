using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using TutorBooking.Mvc.Data;

namespace TutorBooking.Mvc.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var subjects = await _db.Subjects
            .Include(s => s.TutorSubjects)
            .ThenInclude(ts => ts.Tutor)
            .Where(s => !s.IsHidden)
            .ToListAsync();

        ViewBag.Subjects = subjects
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .ToList();

        ViewBag.Tutors = await _db.Tutors
            .Include(t => t.TutorSubjects)
            .ThenInclude(ts => ts.Subject)
            .Where(t => t.IsActive && !t.IsHidden)
            .OrderBy(t => t.DisplayOrder).ThenBy(t => t.FullName)
            .ToListAsync();

        return View();
    }

    [Route("Home/StatusCode")]
    public IActionResult StatusCode(int code)
    {
        Response.StatusCode = code;
        ViewBag.Code = code;
        return View();
    }

    public IActionResult Error()
    {
        return View(new ErrorInfo(Activity.Current?.Id ?? HttpContext.TraceIdentifier));
    }
}

public record ErrorInfo(string RequestId);
