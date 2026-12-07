using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Entities;

namespace Monetra.Infra.Context;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>Schema dedicado: as tabelas não ficam no "public" do Supabase.</summary>
    public const string Schema = "monetra";
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Invitation> Invitations => Set<Invitation>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Month> Months => Set<Month>();
    public DbSet<Entry> Entries => Set<Entry>();
    public DbSet<MonthNote> MonthNotes => Set<MonthNote>();
    public DbSet<Recurrence> Recurrences => Set<Recurrence>();
    public DbSet<InstallmentPlan> InstallmentPlans => Set<InstallmentPlan>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<CardPurchase> CardPurchases => Set<CardPurchase>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<DuplicateDismissal> DuplicateDismissals => Set<DuplicateDismissal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable, Schema))
            .UseSnakeCaseNamingConvention();
}
