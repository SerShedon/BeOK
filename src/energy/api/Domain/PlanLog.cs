namespace BeOk.Energy.Api.Domain;

public sealed record PlanVersion(DateTimeOffset ChangedAt, string Goal, string Criteria,
    string[] Priorities, string[] Practices);

public sealed record PlanDay(DateOnly Date, string[] Done, string[] Hidden);

public sealed record PlanLog(PlanVersion[] Versions, PlanDay[] Days);
