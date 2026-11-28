namespace ClinicReception;

// Відпустка лікаря. Останній день вже робочий, так було й раніше
public record Holiday(int DoctorId, DateTime From, DateTime To)
{
    public bool Covers(int doctorId, DateTime day) =>
        DoctorId == doctorId && day.Date >= From && day.Date < To;
}
