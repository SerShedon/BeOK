namespace BeOk.Energy.Api.Domain;

public record Factor(string Title, string Question, string Explanation, string Action);
public record Zone(string Title, string Question);

public static class AssessmentScale
{
    // Order is part of the persisted v1 format.
    public static readonly Factor[] Factors =
    [
        new("Режим", "Я работал(а) после окончания рабочего дня", "Когда работа занимает вечер, труднее переключиться на отдых.", "Сегодня выберите время, когда закроете рабочие чаты."),
        new("Сон", "Мне не хватало сна", "Недосып может мешать сосредоточиться даже на знакомых задачах.", "Освободите немного времени перед сном от дел."),
        new("Нагрузка", "Дел было больше, чем я успевал(а)", "Если задачи не помещаются в день, паузы часто исчезают первыми.", "Выберите одно дело, которое сегодня можно перенести."),
        new("Стресс", "Напряжённые ситуации не отпускали меня", "Мысленное возвращение к конфликту может занимать и свободное время.", "Запишите один вопрос, который хочется обсудить с близким человеком."),
        new("Восстановление", "У меня не было времени на отдых", "Без пауз трудно заметить усталость до конца дня.", "Оставьте пять минут между двумя делами без экрана.")
    ];

    public static readonly Zone[] Zones =
    [
        new("Эмоции", "Я ощущал(а) эмоциональное истощение"),
        new("Внимание", "Мне было трудно сосредоточиться"),
        new("Поведение", "Я избегал(а) привычных дел"),
        new("Физическое состояние", "Я ощущал(а) физическую усталость")
    ];

    public static bool Valid(int[]? values, int count) =>
        values?.Length == count && values.All(v => v is >= 0 and <= 3);

    public static IEnumerable<int> Rank(int[] factors) =>
        Enumerable.Range(0, factors.Length).OrderByDescending(i => factors[i]);

    public static object Profile(Assessment current, Assessment? previous) => new
    {
        current.Id,
        current.CreatedAt,
        current.Factors,
        Ranking = Rank(current.Factors),
        current.Zones,
        Risk = current.Zones.Average() switch { < 1 => "низкий", < 2 => "средний", _ => "высокий" },
        Changes = previous == null ? null : current.Zones.Zip(previous.Zones,
            (now, before) => now == before ? "без изменений" : now < before ? "улучшение" : "ухудшение").ToArray()
    };
}
