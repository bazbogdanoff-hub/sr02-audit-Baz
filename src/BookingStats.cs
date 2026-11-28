namespace ClinicReception;

public class BookingStats
{
    private int urgent = 0;
    private int failed = 0;
    private readonly Dictionary<string, int> perType = new();

    public int Booked { get; private set; }

    public void Add(Appointment appointment)
    {
        Booked++;
        if (appointment.Urgent)
            urgent++;
        perType[appointment.VisitType] = perType.GetValueOrDefault(appointment.VisitType) + 1;
    }

    public void AddFailure() => failed++;

    public void Print(int smsSent)
    {
        Console.WriteLine("Booked: " + Booked + ", urgent: " + urgent + ", failed: " + failed);
        foreach (KeyValuePair<string, int> kv in perType)
            Console.WriteLine("  " + kv.Key + " = " + kv.Value);
        Console.WriteLine("SMS sent: " + smsSent);
    }
}
