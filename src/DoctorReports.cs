namespace ClinicReception;

// Звіти по лікарю за день
public class DoctorReports
{
    private const int LunchHour = 13;
    private const int LunchMinutes = 60;

    private readonly ClinicRepository repo;
    private readonly SchedulePlanner planner;

    public DoctorReports(SchedulePlanner planner, ClinicRepository repository = null)
    {
        this.planner = planner;
        repo = repository ?? ClinicRepository.Current;
    }

    // звіт для старшої медсестри в кінці зміни
    public string BuildDayReport(int doctorId, DateTime day)
    {
        Doctor d = repo.FindDoctor(doctorId);
        if (d == null)
            return "";
        List<Appointment> dayList = planner.GetDoctorDay(doctorId, day);
        string r = "Day report: " + d.Describe() + "\n";
        int mins = 0;
        foreach (Appointment a in dayList)
        {
            string vt = VisitCatalog.Find(a.VisitType).Name;
            r += "  " + a.Start.ToString("HH:mm") + " " + vt + ", "
                + repo.FindPatient(a.PatientId).FullName + " [" + a.Status + "]\n";
            mins += a.Minutes;
        }
        return r + "  total: " + dayList.Count + " visits, " + mins + " min";
    }

    public int GetLoadPercent(int doctorId, DateTime day)
    {
        Doctor d = repo.FindDoctor(doctorId);
        if (d == null)
            return -1;
        int total = (d.EndHour - d.StartHour) * 60;
        if (d.StartHour < LunchHour && d.EndHour > LunchHour)
            total = total - LunchMinutes;
        int busy = 0;
        foreach (Appointment a in planner.GetDoctorDay(doctorId, day))
            busy += a.Minutes;
        return busy * 100 / total;
    }
}
