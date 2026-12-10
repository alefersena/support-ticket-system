using System.Net.Http.Json;
using SupportTicketSystem.Core;

namespace SupportTicketSystem.Web.Services;

// Cliente HTTP que o front usa para falar com a API. Toda a conversa
// entre o Blazor e a API passa por aqui.
public class TicketApiClient
{
    private readonly HttpClient _http;

    public TicketApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<Ticket>> GetTicketsAsync(TicketStatus? status, TicketPriority? priority)
    {
        var url = "api/tickets";

        var filters = new List<string>();
        if (status.HasValue) filters.Add($"status={status.Value}");
        if (priority.HasValue) filters.Add($"priority={priority.Value}");
        if (filters.Count > 0) url += "?" + string.Join("&", filters);

        var tickets = await _http.GetFromJsonAsync<List<Ticket>>(url);
        return tickets ?? new List<Ticket>();
    }

    public async Task<Ticket?> GetTicketAsync(int id)
    {
        return await _http.GetFromJsonAsync<Ticket>($"api/tickets/{id}");
    }

    public async Task<List<NotificationLog>> GetNotificationsAsync()
    {
        var logs = await _http.GetFromJsonAsync<List<NotificationLog>>("api/notifications");
        return logs ?? new List<NotificationLog>();
    }

    public async Task<bool> CreateTicketAsync(string title, string description, string requesterName, TicketPriority priority)
    {
        var response = await _http.PostAsJsonAsync("api/tickets", new
        {
            title,
            description,
            requesterName,
            priority
        });

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateStatusAsync(int id, TicketStatus status, string? assignedTo)
    {
        var response = await _http.PutAsJsonAsync($"api/tickets/{id}/status", new
        {
            status,
            assignedTo
        });

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteTicketAsync(int id)
    {
        var response = await _http.DeleteAsync($"api/tickets/{id}");
        return response.IsSuccessStatusCode;
    }
}
