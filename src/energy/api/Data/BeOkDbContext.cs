using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Data;

public sealed class BeOkDbContext(DbContextOptions<BeOkDbContext> options) : DbContext(options)
{
    // Модель сконфигурирована через Fluent API в OnModelCreating, а не через DataAnnotations
    // ([Required], [Range], [MaxLength]) на сущностях:
    // 1. Это проектная конвенция: все маппинги (имена таблиц/колонок, enum->smallint, индексы,
    //    внешние ключи и SQL CHECK-констрейнты) собраны в одном месте и не смешаны с доменным кодом.
    // 2. Проверки диапазонов (impact/effort/energy/stress 1..5, horizon 3..21) должны быть именно
    //    SQL CHECK-констрейнтами в PostgreSQL; [Range] такие констрейнты не создаёт — аналога-атрибута нет.
    // 3. Преобразование enum в smallint (HasConversion) и CHECK-констрейнты доступны только через Fluent.
    // Бизнес-валидация входных запросов (с русскими сообщениями и кросс-полевыми правилами) живёт в Domain,
    // а не в DataAnnotations на DTO, чтобы не дублировать источник правды.
    public DbSet<User> Users => Set<User>();

    public DbSet<EnergyEvent> EnergyEvents => Set<EnergyEvent>();

    public DbSet<RecoveryPlan> RecoveryPlans => Set<RecoveryPlan>();

    public DbSet<RecoveryCheckIn> RecoveryCheckIns => Set<RecoveryCheckIn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().Property(x => x.ProgressRevision).IsConcurrencyToken();
        var reflection = modelBuilder.Entity<Reflection>();
        reflection.ToTable("reflections", t => t.HasCheckConstraint("ck_reflection_scores",
            """ "Interest" BETWEEN 1 AND 5 AND "Meaning" BETWEEN 1 AND 5 AND "Energy" BETWEEN 1 AND 5 """));
        reflection.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        reflection.HasIndex(x => new { x.OwnerId, x.CreatedAt });
        reflection.Property(x => x.Moment).HasMaxLength(2000);
        reflection.Property(x => x.Wish).HasMaxLength(2000);
        reflection.Property(x => x.Notes).HasMaxLength(2000);
        reflection.Property(x => x.Step).HasMaxLength(120);

        var template = modelBuilder.Entity<EventTemplate>();
        template.ToTable("event_templates", t => t.HasCheckConstraint("ck_template_values",
            """ "Impact" BETWEEN 1 AND 5 AND ("Effort" IS NULL OR "Effort" BETWEEN 1 AND 5) """));
        template.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        template.Property(x => x.Type).HasMaxLength(500);
        template.Property(x => x.Context).HasMaxLength(500);
        modelBuilder.Entity<User>().ToTable(t => t.HasCheckConstraint("ck_user_rest", """ "RestDays" BETWEEN 0 AND 127 """));
        var quest = modelBuilder.Entity<PersonalQuest>();
        quest.ToTable("personal_quests", t => t.HasCheckConstraint("ck_quest_period", """ "Period" BETWEEN 0 AND 3 """));
        quest.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        quest.HasIndex(x => new { x.OwnerId, x.SourceId, x.Occurrence }).IsUnique();
        quest.Property(x => x.Rating).HasMaxLength(12);
        quest.Property(x => x.Title).HasMaxLength(120);
        quest.Property(x => x.Gift).HasMaxLength(120);

        var daily = modelBuilder.Entity<DailyState>();
        daily.ToTable("daily_states", table =>
        {
            table.HasCheckConstraint("ck_daily_ratings", """ "Mood" BETWEEN 1 AND 5 AND "Energy" BETWEEN 1 AND 5 """);
            table.HasCheckConstraint("ck_daily_minutes", """ "Screen" BETWEEN 0 AND 1440 AND "Sleep" BETWEEN 0 AND 1440 """);
            table.HasCheckConstraint("ck_daily_steps", """ "Steps" BETWEEN 0 AND 200000 AND "Goal" BETWEEN 1 AND 200000 """);
        });
        daily.HasKey(x => new { x.OwnerId, x.Day });
        daily.Property(x => x.Revision).IsConcurrencyToken();
        daily.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);

        var feedback = modelBuilder.Entity<ActionFeedback>();
        feedback.ToTable("action_feedback", table =>
            table.HasCheckConstraint("ck_feedback_rating", "\"Rating\" IN ('helped', 'neutral', 'worse')"));
        feedback.Property(x => x.ActionKey).HasMaxLength(64);
        feedback.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        feedback.HasIndex(x => new { x.OwnerId, x.ActionKey }).IsUnique();

        var bat = modelBuilder.Entity<Bat12Assessment>();
        bat.ToTable("bat12_ru_work_v1", table =>
            table.HasCheckConstraint("ck_bat12_answers", """cardinality("Answers") = 12 AND array_position("Answers", NULL) IS NULL AND 1 <= ALL("Answers") AND 5 >= ALL("Answers")"""));
        bat.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        bat.HasIndex(x => new { x.OwnerId, x.CreatedAt });

        var assessment = modelBuilder.Entity<Assessment>();
        assessment.ToTable("assessments", table =>
        {
            table.HasCheckConstraint("ck_assessment_factors", """cardinality("Factors") = 5 AND 0 <= ALL("Factors") AND 3 >= ALL("Factors")""");
            table.HasCheckConstraint("ck_assessment_zones", """cardinality("Zones") = 4 AND 0 <= ALL("Zones") AND 3 >= ALL("Zones")""");
        });
        assessment.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        assessment.HasIndex(x => new { x.OwnerId, x.CreatedAt });

        ConfigureUser(modelBuilder);
        ConfigureEnergyEvent(modelBuilder);
        ConfigureRecoveryPlan(modelBuilder);
        ConfigureRecoveryCheckIn(modelBuilder);
    }

    private static void ConfigureUser(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<User>();
        entity.ToTable("users");
        entity.HasKey(item => item.Id);
        entity.Property(item => item.ExternalId).HasMaxLength(256).IsRequired();
        entity.Property(item => item.Username).HasMaxLength(256).IsRequired();
        entity.Property(item => item.CreatedAt).IsRequired();
        entity.HasIndex(item => item.ExternalId).IsUnique();
    }

    private static void ConfigureEnergyEvent(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<EnergyEvent>();
        entity.ToTable("energy_events", table =>
        {
            table.HasCheckConstraint("ck_energy_events_mood", "\"MoodImpact\" BETWEEN -2 AND 2");
            table.HasCheckConstraint("ck_energy_events_kind", "\"Kind\" IN (1, 2)");
            table.HasCheckConstraint("ck_energy_events_impact", "\"Impact\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_energy_events_effort", "\"Effort\" IS NULL OR \"Effort\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_energy_events_effort_by_kind", "(\"Kind\" = 1 AND \"Effort\" IS NULL) OR (\"Kind\" = 2 AND \"Effort\" IS NOT NULL)");
        });
        entity.HasKey(item => item.Id);
        entity.Property(item => item.Kind)
            .HasConversion<short>()
            .HasColumnType("smallint")
            .IsRequired();
        entity.Property(item => item.Type).HasMaxLength(500).IsRequired();
        entity.Property(item => item.Context).HasMaxLength(500).IsRequired();
        entity.Property(item => item.CreatedAt).IsRequired();
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(item => item.OwnerId);
        entity.HasIndex(item => item.CreatedAt);
    }

    // Logs are replaced as a whole. Array reference equality cannot detect equivalent snapshots.
    private static string SerializeLog(PlanLog? log) => System.Text.Json.JsonSerializer.Serialize(log);

    private static void ConfigureRecoveryPlan(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<RecoveryPlan>();
        entity.Property(x => x.Log).HasColumnType("jsonb").HasConversion(
            log => System.Text.Json.JsonSerializer.Serialize(log, System.Text.Json.JsonSerializerOptions.Default),
            json => System.Text.Json.JsonSerializer.Deserialize<PlanLog>(json, System.Text.Json.JsonSerializerOptions.Default))
            .IsConcurrencyToken()
            .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<PlanLog?>(
                (a, b) => SerializeLog(a) == SerializeLog(b),
                log => SerializeLog(log).GetHashCode(),
                log => log));
        entity.Property(x => x.IsActive).IsConcurrencyToken();
        entity.ToTable("recovery_plans", table =>
        {
            table.HasCheckConstraint("ck_recovery_plans_horizon", "\"HorizonDays\" BETWEEN 3 AND 21");
            table.HasCheckConstraint("ck_recovery_plans_load", "\"LoadScore\" >= 0");
        });
        entity.HasKey(item => item.Id);
        entity.Property(item => item.GoalText).HasMaxLength(500).IsRequired();
        entity.Property(item => item.CriteriaText).HasMaxLength(500).IsRequired();
        entity.Property(item => item.HorizonDays).IsRequired();
        entity.Property(item => item.LoadScore).IsRequired();
        entity.Property(item => item.IsActive).IsRequired();
        entity.Property(item => item.CreatedAt).IsRequired();
        entity.Property(item => item.Priorities).HasColumnType("text[]").IsRequired();
        entity.Property(item => item.Practices).HasColumnType("text[]").IsRequired();
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(item => item.OwnerId);
        entity.HasIndex(item => item.OwnerId, "UX_recovery_active_owner")
            .IsUnique()
            .HasFilter("\"IsActive\"");
    }

    private static void ConfigureRecoveryCheckIn(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<RecoveryCheckIn>();
        entity.ToTable("recovery_checkins", table =>
        {
            table.HasCheckConstraint("ck_recovery_checkins_energy", "\"Energy\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_recovery_checkins_stress", "\"Stress\" BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_recovery_checkins_progress", "\"Progress\" IN (1, 2, 3)");
        });
        entity.HasKey(item => item.Id);
        entity.Property(item => item.Progress)
            .HasConversion<short>()
            .HasColumnType("smallint")
            .IsRequired();
        entity.Property(item => item.Energy).IsRequired();
        entity.Property(item => item.Stress).IsRequired();
        entity.Property(item => item.Overload).IsRequired();
        entity.Property(item => item.CreatedAt).IsRequired();
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasOne(item => item.RecoveryPlan)
            .WithMany()
            .HasForeignKey(item => item.RecoveryPlanId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(item => item.OwnerId);
        entity.HasIndex(item => item.RecoveryPlanId);
        entity.HasIndex(item => item.CreatedAt);
    }
}
