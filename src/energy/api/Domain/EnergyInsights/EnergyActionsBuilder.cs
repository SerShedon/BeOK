namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Builds a short prioritized list of weekly actions from aggregated drainer and restorer insights.
/// </summary>
public static class EnergyActionsBuilder
{
    private const int MaxActions = 3;

    /// <summary>
    /// Builds up to three prioritized actions based on aggregated drainer and restorer statistics.
    /// </summary>
    public static IReadOnlyList<EnergyAction> Build(
        IReadOnlyList<EnergyTypeAggregate> drainerItems,
        IReadOnlyList<EnergyTypeAggregate> restorerItems)
    {
        var actions = new List<EnergyAction>();
        var quickWin = restorerItems.FirstOrDefault(item =>
            item.AverageImpact >= 4 && item.AverageEffort <= 2);

        if (quickWin is not null)
        {
            actions.Add(new EnergyAction
            {
                Title = $"Запланировать «{quickWin.Type}» дважды на следующую неделю",
                Detail = "Начните с уже проверенного восстановления, не добавляя новую привычку.",
                Effect = EffectLabel(quickWin.AverageImpact),
                Difficulty = "Низкая сложность",
            });
        }

        foreach (var item in drainerItems.Take(2))
        {
            actions.Add(new EnergyAction
            {
                Title = $"Сделать одну границу для «{item.Type}»",
                Detail = $"Это повторялось {item.Count} {PluralizeOccurrences(item.Count)}; выберите один момент, где можно сократить воздействие.",
                Effect = EffectLabel(item.AverageImpact),
                Difficulty = DifficultyLabel(item.Count >= 4 ? 3.5 : 2),
            });
        }

        foreach (var item in restorerItems.Where(item => quickWin is null || item.Type != quickWin.Type))
        {
            if (actions.Count >= MaxActions)
            {
                break;
            }

            actions.Add(new EnergyAction
            {
                Title = $"Оставить место для «{item.Type}»",
                Detail = "Повторите знакомый способ восстановления в удобный момент, без обязательства делать его идеально.",
                Effect = EffectLabel(item.AverageImpact),
                Difficulty = DifficultyLabel(item.AverageEffort is > 0 ? item.AverageEffort : 2),
            });
        }

        return actions.Take(MaxActions).ToList();
    }

    /// <summary>
    /// Returns restorers that combine high impact with low effort, limited to the top three.
    /// </summary>
    public static IReadOnlyList<EnergyTypeAggregate> SelectQuickWins(
        IReadOnlyList<EnergyTypeAggregate> restorerItems)
    {
        return restorerItems
            .Where(item => item.AverageImpact >= 4 && item.AverageEffort <= 2)
            .Take(MaxActions)
            .ToList();
    }

    private static string EffectLabel(double averageImpact)
    {
        if (averageImpact >= 4)
        {
            return "Высокий эффект";
        }

        if (averageImpact >= 3)
        {
            return "Средний эффект";
        }

        return "Небольшой эффект";
    }

    private static string DifficultyLabel(double value)
    {
        if (value <= 2)
        {
            return "Низкая сложность";
        }

        if (value <= 3.5)
        {
            return "Средняя сложность";
        }

        return "Высокая сложность";
    }

    private static string PluralizeOccurrences(int count)
    {
        var mod10 = count % 10;
        var mod100 = count % 100;

        if (mod10 == 1 && mod100 != 11)
        {
            return "раз";
        }

        if (mod10 is >= 2 and <= 4 && (mod100 < 10 || mod100 >= 20))
        {
            return "раза";
        }

        return "раз";
    }
}
