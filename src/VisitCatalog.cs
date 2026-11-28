namespace ClinicReception;

// Назва, тривалість і ціна кожного виду візиту в одному місці
public record VisitKind(string Name, int Minutes, decimal Fee);

public static class VisitCatalog
{
    private static readonly VisitKind Unknown = new("visit", 20, 450m);

    private static readonly Dictionary<string, VisitKind> Kinds = new()
    {
        ["CONS"] = new("consultation", 20, 450m),
        ["FUP"] = new("follow-up", 15, 300m),
        ["PROC"] = new("procedure", 40, 900m),
        ["VACC"] = new("vaccination", 10, 250m),
    };

    public static VisitKind Find(string code) =>
        code != null && Kinds.TryGetValue(code, out var kind) ? kind : Unknown;
}
