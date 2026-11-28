namespace ClinicReception;

// Розклад. Сюди ж смс, відпустки лікарів, статистика
public class SchedulePlanner
{
    private const int LunchHour = 13;
    private const int UrgentReserveMinutes = 30;
    private const int SlotStepMinutes = 5;
    private const int PatientGapMinutes = 30;
    private ClinicRepository repo;
    private FeeCalculator fees = new FeeCalculator();
    private string lastError = "";
    public HolidayCalendar Holidays { get; } = new HolidayCalendar();
    private string clinicName = "City Clinic #3";
    public DoctorReports Reports { get; }
    public SmsSender Sms { get; } = new SmsSender();
    public BookingStats Stats { get; } = new BookingStats();

    // Шов для тестів: без параметра береться спільне сховище, як і раніше.
    public SchedulePlanner(ClinicRepository repository = null)
    {
        repo = repository ?? ClinicRepository.Current;
        Reports = new DoctorReports(this, repo);
    }

    // Повертає null, причину див. у GetLastError()
    public Appointment Book(int patientId, int doctorId, string visitType, DateTime day,
        bool urgent)
    {
        lastError = "";
        Patient p = repo.FindPatient(patientId);
        Doctor d = repo.FindDoctor(doctorId);
        if (p == null || d == null)
        {
            lastError = "Patient or doctor not found";
            return null;
        }
        if (IsDateUnavailable(doctorId, day))
        {
            lastError = "Date is in the past or doctor is on holiday";
            return null;
        }
        int len = VisitCatalog.Find(visitType).Minutes;
        DateTime? slot = FindFreeSlot(d, patientId, day, len, urgent);
        if (slot == null)
        {
            Stats.AddFailure();
            lastError = "No free slot for " + visitType;
            return null;
        }
        Appointment ap = new Appointment { Id = ClinicRepository.NextId(), PatientId = patientId,
            DoctorId = doctorId, VisitType = visitType, Start = slot.Value, Minutes = len };
        ap.Urgent = urgent;
        ap.Status = AppointmentStatus.Booked;
        ap.Fee = fees.CalcFee(ap, p);
        repo.Appointments.Add(ap);
        Stats.Add(ap);
        Sms.Send(p.Phone, FormatSms(ap, p, d));
        AuditLog.Write("BOOK #" + ap.Id + " patient " + patientId + " doctor " + doctorId);
        return ap;
    }

    private bool IsDateUnavailable(int doctorId, DateTime day)
    {
        bool inPast = day.Date < DateTime.Today;
        return inPast || Holidays.IsOnHoliday(doctorId, day);
    }

    // перший час, коли вільні і лікар, і пацієнт
    private DateTime? FindFreeSlot(Doctor d, int patientId, DateTime day, int len, bool urgent)
    {
        List<Appointment> dayList = GetDoctorDay(d.Id, day);
        // записи пацієнта на цей день (до всіх лікарів)
        List<Appointment> mine = repo.FindForPatient(patientId, day);
        DateTime to = day.Date.AddHours(d.EndHour);
        if (!urgent)
            to = to.AddMinutes(-UrgentReserveMinutes); // кінець дня тільки для термінових
        DateTime from = FirstStart(d, day);
        for (DateTime t = from; t.AddMinutes(len) <= to; t = t.AddMinutes(SlotStepMinutes))
        {
            if (t.Hour != LunchHour && IsFree(t, len, dayList, mine))
                return t;
        }
        return null;
    }

    private static DateTime FirstStart(Doctor d, DateTime day)
    {
        DateTime from = day.Date.AddHours(d.StartHour);
        if (day.Date == DateTime.Today && from < DateTime.Now)
            from = DateTime.Today.AddHours(DateTime.Now.Hour + 1);
        return from;
    }

    private static bool IsFree(DateTime t, int len, List<Appointment> dayList,
        List<Appointment> mine)
    {
        bool doctorBusy = dayList.Any(a =>
            a.Start < t.AddMinutes(len) && t < a.Start.AddMinutes(a.Minutes));
        // пауза між візитами одного пацієнта
        bool patientBusy = mine.Any(a =>
            Math.Abs((a.Start - t).TotalMinutes) < PatientGapMinutes);
        return !doctorBusy && !patientBusy;
    }

    public string GetLastError() { return lastError; }

    public List<Appointment> GetDoctorDay(int doctorId, DateTime day)
    {
        List<Appointment> dayList = new List<Appointment>();
        foreach (Appointment x in repo.Appointments)
        {
            if (x.DoctorId != doctorId || x.Start.Date != day.Date)
                continue;
            if (x.Status == AppointmentStatus.Cancelled)
                continue;
            dayList.Add(x);
        }
        return dayList;
    }

    public Appointment Reschedule(int appointmentId, DateTime newDay)
    {
        Appointment old = repo.FindAppointment(appointmentId);
        if (old == null)
            return null;
        AppointmentStatus was = old.Status;
        old.Status = AppointmentStatus.Cancelled;
        Appointment n = Book(old.PatientId, old.DoctorId, old.VisitType, newDay, old.Urgent);
        if (n == null)
            old.Status = was;
        return n;
    }

    public string FormatSms(Appointment a, Patient p, Doctor d)
    {
        string vt = VisitCatalog.Find(a.VisitType).Name;
        return clinicName + ": " + p.FullName + ", " + vt + " with Dr. " + d.Name + " at "
            + a.Start.ToString("HH:mm") + ", room " + d.Room + (a.Urgent ? " (URGENT)" : "");
    }
}
