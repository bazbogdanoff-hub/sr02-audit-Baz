namespace ClinicReception;

public class SmsSender
{
    private const string ClinicName = "City Clinic #3";

    public static bool Enabled = true;
    private static int counter = 0;
    private readonly List<string> outbox = new();

    public int Count => counter;

    public IReadOnlyList<string> Outbox => outbox.AsReadOnly();

    public void Clear() => outbox.Clear();

    public bool Send(string phone, string text)
    {
        string to = NormalizePhone(phone);
        if (!Enabled || to == "")
            return false;
        counter++;
        outbox.Add(to + ": " + text);
        // TODO TD-03: шлюз не підключений; строк - наступний семестр
        Console.WriteLine("  [SMS " + counter + " -> " + to + "] " + text);
        return true;
    }

    public string Format(Appointment a, Patient p, Doctor d)
    {
        string vt = VisitCatalog.Find(a.VisitType).Name;
        return ClinicName + ": " + p.FullName + ", " + vt + " with Dr. " + d.Name + " at "
            + a.Start.ToString("HH:mm") + ", room " + d.Room + (a.Urgent ? " (URGENT)" : "");
    }

    // 067 123 45 67 / (067)123-45-67 / 380671234567 -> +380671234567
    public string NormalizePhone(string phone)
    {
        if (phone == null)
            return "";
        string s = phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
        if (s.StartsWith("+"))
            return s;
        if (s.StartsWith("380"))
            return "+" + s;
        if (s.StartsWith("0") && s.Length == 10)
            return "+38" + s;
        return "";
    }
}
