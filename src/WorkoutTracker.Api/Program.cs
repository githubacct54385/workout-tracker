using WorkoutTracker.Api.Commands;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Api.Email;
using WorkoutTracker.Api.Monitoring;
using WorkoutTracker.Api.Repositories;
using WorkoutTracker.Api.Security;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Api.Services.Planning;
using WorkoutTracker.Shared.Dtos;

var builder = WebApplication.CreateBuilder(args);

builder.AddErrorReporting();

builder.Services.AddControllers()
    .AddJsonOptions(options => ApiJson.Configure(options.JsonSerializerOptions));
builder.Services.AddAppDatabase();
builder.Services.AddAppIdentity();
builder.Services.AddSignInRateLimit();
builder.Services.AddScoped<PasswordService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<ExportService>();
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddSingleton<EmailOutbox>();
builder.Services.AddHostedService(services => services.GetRequiredService<EmailOutbox>());
builder.Services.AddSingleton<ResetEmailCooldown>();
builder.Services.AddScoped<PasswordResetService>();
builder.Services.AddScoped<IInviteCodeRepository, InviteCodeRepository>();
builder.Services.AddScoped<InviteService>();
builder.Services.Configure<RegistrationOptions>(builder.Configuration.GetSection(RegistrationOptions.SectionName));

// Everything that needs "now" asks TimeProvider, so tests can move the clock.
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IUserSettingsRepository, UserSettingsRepository>();
builder.Services.AddScoped<UserSettingsService>();
builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
builder.Services.AddScoped<ExerciseService>();
builder.Services.AddScoped<IExerciseSubmissionRepository, ExerciseSubmissionRepository>();
builder.Services.AddScoped<SubmissionService>();
builder.Services.AddScoped<IUserClock, UserClock>();
builder.Services.AddScoped<IWorkoutPlanRepository, WorkoutPlanRepository>();
builder.Services.AddScoped<IWorkoutLogRepository, WorkoutLogRepository>();
builder.Services.AddSingleton<PlanGenerator>();
builder.Services.AddScoped<PlanService>();
builder.Services.AddScoped<PlanEditService>();
builder.Services.AddScoped<TodayService>();
builder.Services.AddScoped<IExerciseSwapRepository, ExerciseSwapRepository>();
builder.Services.AddScoped<SwapService>();
builder.Services.AddScoped<HistoryService>();
builder.Services.AddScoped<ICardioRepository, CardioRepository>();
builder.Services.AddScoped<CardioService>();
builder.Services.AddScoped<SetLogService>();
builder.Services.AddScoped<SetSyncService>();

var app = builder.Build();

// Maintenance commands instead of the web server.
if (args is [ResetPasswordCommand.Name, ..])
{
    return await ResetPasswordCommand.RunAsync(
        app.Services, args, ResetPasswordCommand.ReadSecretFromConsole, Console.Out);
}

if (args is [CreateAdminCommand.Name, ..])
{
    return await CreateAdminCommand.RunAsync(
        app.Services, args, ResetPasswordCommand.ReadSecretFromConsole, Console.Out);
}

if (args is [TestAlertCommand.Name, ..])
{
    return await TestAlertCommand.RunAsync(app.Services, Console.Out);
}

app.MigrateDatabase();

// HTTPS is terminated in front of the app (Fly.io's proxy in production),
// so the app itself only listens on HTTP and does not redirect.

app.UseSecurityHeaders();

// Serves the Blazor WebAssembly front end (including _framework files)
// from the same host as the API.
app.MapStaticAssets();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

// Unknown API routes return 404 instead of the front end.
app.Map("api/{**path}", () => Results.NotFound());

// Every other unknown route goes to the front end's client-side router.
app.MapFallbackToFile("index.html");

app.Run();
return 0;

// Exposes the entry point to WebApplicationFactory in the integration tests.
public partial class Program;
