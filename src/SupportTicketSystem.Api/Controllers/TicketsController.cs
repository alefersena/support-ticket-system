using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupportTicketSystem.Core;
using SupportTicketSystem.Core.Events;
using SupportTicketSystem.Core.Messaging;

namespace SupportTicketSystem.Api.Controllers;

// Endpoints de chamados. O front e o Swagger conversam com a API por aqui.
[ApiController]
[Route("api/tickets")]
public class TicketsController : ControllerBase
{
    private readonly TicketDbContext _db;
    private readonly TicketEventPublisher _publisher;
    private readonly ILogger<TicketsController> _logger;

    public TicketsController(TicketDbContext db, TicketEventPublisher publisher, ILogger<TicketsController> logger)
    {
        _db = db;
        _publisher = publisher;
        _logger = logger;
    }

    // Lista os chamados. Dá para filtrar por status e por prioridade.
    [HttpGet]
    public async Task<ActionResult<List<Ticket>>> GetAll([FromQuery] TicketStatus? status, [FromQuery] TicketPriority? priority)
    {
        var query = _db.Tickets.AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        var tickets = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();
        return Ok(tickets);
    }

    // Busca um chamado pelo id.
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Ticket>> GetById(int id)
    {
        var ticket = await _db.Tickets.FindAsync(id);

        if (ticket is null)
        {
            return NotFound();
        }

        return Ok(ticket);
    }

    // Cria um chamado novo e avisa o Worker pelo RabbitMQ.
    [HttpPost]
    public async Task<ActionResult<Ticket>> Create(CreateTicketRequest request)
    {
        var ticket = new Ticket
        {
            Title = request.Title,
            Description = request.Description,
            RequesterName = request.RequesterName,
            Priority = request.Priority,
            Status = TicketStatus.Aberto,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        PublishEvent(TicketEvent.Created, ticket);

        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
    }

    // Muda o status de um chamado e avisa o Worker pelo RabbitMQ.
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult<Ticket>> UpdateStatus(int id, UpdateStatusRequest request)
    {
        var ticket = await _db.Tickets.FindAsync(id);

        if (ticket is null)
        {
            return NotFound();
        }

        ticket.Status = request.Status;
        ticket.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.AssignedTo))
        {
            ticket.AssignedTo = request.AssignedTo;
        }

        await _db.SaveChangesAsync();

        PublishEvent(TicketEvent.StatusChanged, ticket);

        return Ok(ticket);
    }

    // Apaga um chamado. Não publica evento porque não há mais nada para notificar.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ticket = await _db.Tickets.FindAsync(id);

        if (ticket is null)
        {
            return NotFound();
        }

        _db.Tickets.Remove(ticket);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    // Publica o evento no RabbitMQ. Se a fila estiver fora do ar, o
    // chamado já foi salvo mesmo assim e o erro fica só no log.
    private void PublishEvent(string eventType, Ticket ticket)
    {
        try
        {
            var ticketEvent = new TicketEvent(
                eventType,
                ticket.Id,
                ticket.Title,
                ticket.Status.ToString(),
                DateTime.UtcNow);

            _publisher.Publish(ticketEvent);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Não consegui publicar o evento {EventType} do chamado {TicketId}.", eventType, ticket.Id);
        }
    }
}

// Dados que o front manda para criar um chamado.
public class CreateTicketRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Media;
}

// Dados que o front manda para trocar o status de um chamado.
public class UpdateStatusRequest
{
    public TicketStatus Status { get; set; }
    public string? AssignedTo { get; set; }
}
