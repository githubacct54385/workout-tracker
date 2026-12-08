using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    public DbSet<Exercise> Exercises => Set<Exercise>();

    public DbSet<ExerciseHelperMuscle> ExerciseHelperMuscles => Set<ExerciseHelperMuscle>();

    public DbSet<ExerciseEquipment> ExerciseEquipment => Set<ExerciseEquipment>();

    public DbSet<ExerciseSubmission> ExerciseSubmissions => Set<ExerciseSubmission>();

    public DbSet<WorkoutPlan> WorkoutPlans => Set<WorkoutPlan>();

    public DbSet<PlanDay> PlanDays => Set<PlanDay>();

    public DbSet<PlannedExercise> PlannedExercises => Set<PlannedExercise>();

    public DbSet<WorkoutSession> WorkoutSessions => Set<WorkoutSession>();

    public DbSet<SetLog> SetLogs => Set<SetLog>();

    public DbSet<ExerciseSwap> ExerciseSwaps => Set<ExerciseSwap>();

    public DbSet<CardioEntry> CardioEntries => Set<CardioEntry>();

    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    public DbSet<InviteCode> InviteCodes => Set<InviteCode>();

    /// <summary>Keys that sign the sign-in cookie, kept so sign-ins survive restarts.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Timestamps are stored as UTC ticks (INTEGER) so SQLite can sort and
        // compare them inside queries.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();

        // Enums are stored by name so the data stays readable and safe to reorder.
        StoreAsName<ExerciseKind>(configurationBuilder);
        StoreAsName<ExerciseStatus>(configurationBuilder);
        StoreAsName<MuscleGroup>(configurationBuilder);
        StoreAsName<Equipment>(configurationBuilder);
        StoreAsName<PlanFocus>(configurationBuilder);
        StoreAsName<CardioType>(configurationBuilder);
        StoreAsName<WeightUnit>(configurationBuilder);
        StoreAsName<DistanceUnit>(configurationBuilder);
        StoreAsName<DayOfWeek>(configurationBuilder);
    }

    private static void StoreAsName<TEnum>(ModelConfigurationBuilder configurationBuilder)
        where TEnum : struct, Enum =>
        configurationBuilder.Properties<TEnum>().HaveConversion<string>().HaveMaxLength(20);
}
