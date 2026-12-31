using BeOk.Energy.Api.Contracts.EnergyEvents;

namespace BeOk.Energy.Api.Domain;

public static class EnergyEventValidation
{
    private const int MaxTextLength = 500;

    public static Dictionary<string, string[]> Validate(CreateEnergyEventRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var hasValidKind = EnergyEventKindMapping.TryParse(request.Kind, out var kind);

        if (!hasValidKind)
        {
            errors["kind"] = ["Вид события должен быть drainer или restorer."];
        }

        if (string.IsNullOrWhiteSpace(request.Type) || request.Type.Trim().Length > MaxTextLength)
        {
            errors["type"] = [$"Тип обязателен и должен содержать не более {MaxTextLength} символов."];
        }

        if (string.IsNullOrWhiteSpace(request.Context) || request.Context.Trim().Length > MaxTextLength)
        {
            errors["context"] = [$"Контекст обязателен и должен содержать не более {MaxTextLength} символов."];
        }

        if (request.MoodImpact is < -2 or > 2)
        {
            errors["moodImpact"] = ["Изменение настроения должно быть от −2 до +2."];
        }

        if (request.Impact is < 1 or > 5)
        {
            errors["impact"] = ["Влияние должно быть числом от 1 до 5."];
        }

        if (hasValidKind && kind == EnergyEventKind.Drainer && request.Effort is not null)
        {
            errors["effort"] = ["Для события потери энергии стоимость не задаётся."];
        }
        else if (hasValidKind && kind == EnergyEventKind.Restorer && request.Effort is not (>= 1 and <= 5))
        {
            errors["effort"] = ["Для восстановителя стоимость должна быть числом от 1 до 5."];
        }

        return errors;
    }
}
