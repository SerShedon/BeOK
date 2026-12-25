namespace BeOk.Energy.Api.Domain;

public record Factor(string Title, string Question, string Explanation, string Action);
public record Zone(string Title, string Question);

public static class AssessmentScale
{
    // Order is part of the persisted v1 format.
    public static readonly Factor[] Factors =
    [
        new("Режим", "Приходилось работать после окончания рабочего дня", "Когда работа занимает вечер, труднее переключиться на отдых.", "Сегодня выберите время, когда закроете рабочие чаты."),
        new("Сон", "Мне не хватало сна", "Недосып может мешать сосредоточиться даже на знакомых задачах.", "Освободите немного времени перед сном от дел."),
        new("Нагрузка", "Мне не хватало времени на самые важные дела", "Когда на важное не хватает времени, бывает трудно разрешить себе отдых.", "Выберите одно дело, которое сегодня можно перенести."),
        new("Стресс", "Напряжённые ситуации не отпускали меня", "Мысленное возвращение к конфликту может занимать и свободное время.", "Запишите один вопрос, который хочется обсудить с близким человеком."),
        new("Восстановление", "У меня не было времени на отдых", "Без пауз трудно заметить усталость до конца дня.", "Оставьте пять минут между двумя делами без экрана.")
    ];

    public static readonly Zone[] Zones =
    [
        new("Эмоции", "Казалось, что эмоциональных сил не осталось"),
        new("Внимание", "Мне было трудно сосредоточиться"),
        new("Поведение", "Приходилось откладывать привычные дела из-за нехватки сил"),
        new("Физическое состояние", "Чувствовалась усталость в теле")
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
