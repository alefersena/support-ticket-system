using SupportTicketSystem.Web.Components;
using SupportTicketSystem.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Cliente da API. O endereço vem do appsettings.json (Api:BaseUrl).
// No Docker, o endereço é o nome do serviço da API no compose.
builder.Services.AddHttpClient<TicketApiClient>(client =>
{
    var apiUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5001";
    client.BaseAddress = new Uri(apiUrl);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
