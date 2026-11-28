namespace ClinicReception;

// Те, що завжди передають разом, коли записують пацієнта
public record BookingRequest(int PatientId, int DoctorId, string VisitType, DateTime Day,
    bool Urgent);
