using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Mvc.Data;

namespace TutorBooking.Mvc.Controllers;

[ApiController]
[Route("api/services")]
public class ApiServicesController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ApiServicesController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetServices()
    {
        var services = await _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .Where(s => s.IsActive && s.Tutor.IsActive)
            .OrderBy(s => s.Subject.Name)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.Price,
                s.DurationMinutes,
                Subject = s.Subject.Name,
                Tutor = s.Tutor.FullName
            })
            .ToListAsync();

        return Ok(services);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetService(int id)
    {
        var service = await _db.Services
            .Include(s => s.Subject)
            .Include(s => s.Tutor)
            .Where(s => s.Id == id && s.IsActive)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.Price,
                s.DurationMinutes,
                Subject = s.Subject.Name,
                Tutor = s.Tutor.FullName
            })
            .FirstOrDefaultAsync();

        return service is null ? NotFound() : Ok(service);
    }
}
