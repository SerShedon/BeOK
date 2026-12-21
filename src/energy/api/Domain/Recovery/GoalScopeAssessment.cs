using System.Text.RegularExpressions;

namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Result of checking whether a recovery goal is too broad for a short cycle.
/// </summary>
public sealed record GoalScopeResult
{
    /// <summary>
    /// Gets whether the goal is considered over-scoped.
    /// </summary>
    public required bool IsOverscoped { get; init; }

    /// <summary>
    /// Gets the human-readable reasons the goal is over-scoped.
    /// </summary>
    public required IReadOnlyList<string> Reasons { get; init; }

    /// <summary>
    /// Gets the suggestion for narrowing the goal, or an empty string when the goal is acceptable.
    /// </summary>
    public required string Suggestion { get; init; }
}

/// <summary>
/// Detects recovery goals that are too broad or absolute for a short recovery cycle.
/// </summary>
public static class GoalScopeAssessment
{
    private const int MaxLength = 180;
    private static readonly Regex SplitterPattern = new(@"\b(и|или|плюс|также)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly string[] BroadWords = ["все", "полностью", "всегда", "никогда", "максимум", "идеал", "сразу"];

    /// <summary>
    /// Assesses the combined goal and criteria text for over-scoping signals.
    /// </summary>
    public static GoalScopeResult Assess(string? goalText, string? criteriaText = null)
    {
        var text = $"{goalText?.Trim()} {criteriaText?.Trim()}".Trim();
        var lower = text.ToLowerInvariant();
        var reasons = new List<string>();

        if (text.Length > MaxLength)
        {
            reasons.Add("Формулировка слишком длинная для короткого цикла.");
        }

        if (SplitterPattern.Matches(lower).Count >= 3)
        {
            reasons.Add("В цели слишком много направлений одновременно.");
        }

        if (BroadWords.Any(lower.Contains))
        {
            reasons.Add("Есть слишком широкие или абсолютные формулировки.");
        }

        var isOverscoped = reasons.Count > 0;
        var suggestion = isOverscoped
            ? "Сузьте цель до одного результата на 7-14 дней и добавьте 1-2 измеримых критерия прогресса."
            : string.Empty;

        return new GoalScopeResult
        {
            IsOverscoped = isOverscoped,
            Reasons = reasons,
            Suggestion = suggestion,
        };
    }
}
