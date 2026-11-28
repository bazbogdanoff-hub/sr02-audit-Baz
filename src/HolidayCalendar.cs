namespace ClinicReception;

public class HolidayCalendar
{
    private readonly List<Holiday> holidays = new();

    public bool Add(int doctorId, DateTime from, DateTime to)
    {
        if (to < from)
            return false;
        holidays.Add(new Holiday(doctorId, from.Date, to.Date));
        AuditLog.Write("HOLIDAY doctor " + doctorId);
        return true;
    }

    public bool IsOnHoliday(int doctorId, DateTime day) =>
        holidays.Any(h => h.Covers(doctorId, day));

    public int Cancel(int doctorId) => holidays.RemoveAll(h => h.DoctorId == doctorId);
}
