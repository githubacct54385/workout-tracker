using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using WorkoutTracker.Web;
using WorkoutTracker.Web.Auth;
using WorkoutTracker.Web.Cardio;
using WorkoutTracker.Web.History;
using WorkoutTracker.Web.Http;
using WorkoutTracker.Web.Offline;
using WorkoutTracker.Web.Plans;
using WorkoutTracker.Web.Settings;
using WorkoutTracker.Web.Today;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The API is served from the same address, so the browser sends the sign-in
// cookie with every request automatically. Every request also carries the
// browser's local date, which the API uses as the user's "today".
builder.Services.AddScoped(sp => new HttpClient(new LocalDateHandler(TimeProvider.System) { InnerHandler = new HttpClientHandler() })
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
});

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<CookieAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CookieAuthenticationStateProvider>());

builder.Services.AddScoped<DeviceStore>();
builder.Services.AddScoped<PendingSets>();
builder.Services.AddScoped<PendingSwaps>();
builder.Services.AddScoped<DisplayUnits>();
builder.Services.AddScoped<PlanClient>();
builder.Services.AddScoped<TodayClient>();
builder.Services.AddScoped<HistoryClient>();
builder.Services.AddScoped<CardioClient>();

await builder.Build().RunAsync();
