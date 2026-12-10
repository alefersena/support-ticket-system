using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Core;

namespace SupportTicketSystem.Api.Controllers;

// Endpoint que o front usa para mostrar as notificações processadas pelo Worker.
[ApiController]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly TicketDbContext _db;

    public NotificationsController(TicketDbContext db)
    {
        _db = db;
    }

    // As 20 notificações mais recentes, da mais nova para a mais antiga.
    [HttpGet]
    public async Task<ActionResult<List<NotificationLog>>> GetRecent()
    {
        var logs = await _db.NotificationLogs
            .OrderByDescending(log => log.ProcessedAt)
            .Take(20)
            .ToListAsync();

        return Ok(logs);
    }
}
