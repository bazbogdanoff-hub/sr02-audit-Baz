using System.Globalization;
using ClinicReception;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Legacy.Tests;

// Фіксуємо, як код працює зараз. Це не означає, що так правильно.
public class CharacterizationTests
{
    private static readonly DateTime Day = new(2030, 6, 3);
    private readonly ClinicRepository repo = new();
    private readonly SchedulePlanner planner;
    private readonly ReceptionDesk desk;

    public CharacterizationTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        SmsSender.Enabled = false;
        AuditLog.FileName = Path.Combine(Path.GetTempPath(), "sr02_tests.log");
        repo.AddDoctor(1, "Ann", "therapist", 1, 8, 14);
        repo.AddDoctor(2, "Bob", "surgeon", 2, 8, 13);
        repo.AddDoctor(3, "Kate", "therapist", 3, 12, 15);
        repo.AddDoctor(4, "Ira", "cardiologist", 4, 15, 16);
        repo.Patients.Add(new Patient { Id = 1, FullName = "Petro", Phone = "0671234567",
            BirthYear = 1940, InsuranceNo = "UA-1" });
        repo.Patients.Add(new Patient { Id = 2, FullName = "Maria", Phone = "0501234567",
            BirthYear = 2000 });
        planner = new SchedulePlanner(repo);
        desk = new ReceptionDesk(repo);
    }

    private Appointment Book(int patient, int doctor, string type, bool urgent = false) =>
        planner.Book(new BookingRequest(patient, doctor, type, Day, urgent));

    [Theory]
    [InlineData("CONS", 20, 450)]
    [InlineData("FUP", 15, 300)]
    [InlineData("PROC", 40, 900)]
    [InlineData("VACC", 10, 250)]
    [InlineData("XRAY", 20, 450)]
    public void Book_EmptyDay_StartsAtDoctorStartWithTypeLengthAndFee(
        string type, int minutes, int fee)
    {
        var a = Book(2, 1, type);

        Assert.Equal(Day.AddHours(8), a.Start);
        Assert.Equal(minutes, a.Minutes);
        Assert.Equal((decimal)fee, a.Fee);
    }

    [Fact]
    public void Book_InsuredPensioner_GetsBothDiscounts()
    {
        Assert.Equal(283.50m, Book(1, 1, "CONS").Fee);
    }

    [Fact]
    public void Book_Urgent_AddsQuarterToFee()
    {
        Assert.Equal(562.50m, Book(2, 1, "CONS", true).Fee);
    }

    [Fact]
    public void Book_BusyDoctor_TakesNextFreeTime()
    {
        Book(1, 1, "CONS");

        Assert.Equal(Day.AddHours(8).AddMinutes(20), Book(2, 1, "CONS").Start);
    }

    [Fact]
    public void Book_SamePatientOtherDoctor_KeepsHalfHourBetweenStarts()
    {
        Book(2, 1, "CONS");

        Assert.Equal(Day.AddHours(8).AddMinutes(30), Book(2, 2, "CONS").Start);
    }

    // Помилка, яку фіксуємо: 40-хвилинний візит з 12:40 заходить на обід.
    [Fact]
    public void Book_BeforeLunch_VisitOverlapsLunchHour()
    {
        Book(1, 3, "PROC");

        Assert.Equal(Day.AddHours(12).AddMinutes(40), Book(2, 3, "PROC").Start);
    }

    [Fact]
    public void Book_AfterEarlyVisits_SkipsLunchHour()
    {
        Book(1, 3, "PROC");
        Book(2, 3, "PROC");

        Assert.Equal(Day.AddHours(14), Book(1, 3, "CONS").Start);
    }

    [Fact]
    public void Book_LastHalfHour_OnlyForUrgent()
    {
        Assert.Null(Book(2, 4, "PROC"));
        Assert.Equal("No free slot for PROC", planner.GetLastError());
        Assert.Equal(Day.AddHours(15), Book(2, 4, "PROC", true).Start);
    }

    [Fact]
    public void Book_UnknownPatient_ReturnsNullWithMessage()
    {
        Assert.Null(Book(42, 1, "CONS"));
        Assert.Equal("Patient or doctor not found", planner.GetLastError());
    }

    [Fact]
    public void Book_PastDate_ReturnsNull()
    {
        Assert.Null(planner.Book(new BookingRequest(1, 1, "CONS", new DateTime(2000, 1, 3), false)));
        Assert.Equal("Date is in the past or doctor is on holiday", planner.GetLastError());
    }

    // Останній день відпустки вже вважається робочим.
    [Fact]
    public void Book_Holiday_RefusedButLastDayIsFree()
    {
        planner.Holidays.Add(1, Day, Day.AddDays(2));

        Assert.Null(Book(1, 1, "CONS"));
        Assert.NotNull(planner.Book(new BookingRequest(1, 1, "CONS", Day.AddDays(2), false)));
        Assert.Equal(1, planner.Holidays.Cancel(1));
        Assert.False(planner.Holidays.Add(1, Day, Day.AddDays(-1)));
    }

    [Fact]
    public void Reschedule_FreeDay_CancelsOldAndBooksNew()
    {
        var old = Book(2, 1, "CONS");

        var moved = planner.Reschedule(old.Id, Day.AddDays(1));

        Assert.Equal(AppointmentStatus.Cancelled, old.Status);
        Assert.Equal(Day.AddDays(1).AddHours(8), moved.Start);
        Assert.Null(planner.Reschedule(999, Day));
    }

    [Fact]
    public void Reschedule_PastDay_KeepsOldStatus()
    {
        var old = Book(2, 1, "CONS");

        Assert.Null(planner.Reschedule(old.Id, new DateTime(2000, 1, 3)));
        Assert.Equal(AppointmentStatus.Booked, old.Status);
    }

    [Fact]
    public void BuildDayReport_OneVisit_ReturnsExactText()
    {
        Book(2, 1, "CONS");

        Assert.Equal(
            "Day report: Dr. Ann (therapist), room 1, 8:00-14:00\n"
            + "  08:00 consultation, Maria [Booked]\n"
            + "  total: 1 visits, 20 min",
            planner.Reports.BuildDayReport(1, Day));
        Assert.Equal("", planner.Reports.BuildDayReport(9, Day));
    }

    [Fact]
    public void GetLoadPercent_OneVisit_CountsWithoutLunch()
    {
        Book(2, 1, "CONS");

        Assert.Equal(6, planner.Reports.GetLoadPercent(1, Day));
        Assert.Equal(-1, planner.Reports.GetLoadPercent(9, Day));
    }

    [Theory]
    [InlineData("067 123 45 67", "+380671234567")]
    [InlineData("(067)123-45-67", "+380671234567")]
    [InlineData("380671234567", "+380671234567")]
    [InlineData("+48123", "+48123")]
    [InlineData("123", "")]
    public void NormalizePhone_DifferentFormats_ReturnsCapturedValue(string input, string expected)
    {
        Assert.Equal(expected, planner.Sms.NormalizePhone(input));
    }

    [Fact]
    public void FormatInvoice_Urgent_ReturnsExactLine()
    {
        var a = Book(2, 1, "CONS", true);

        Assert.Equal(
            $"Invoice #{a.Id}: Maria, consultation (urgent) - 562.50 UAH",
            new FeeCalculator().FormatInvoice(a, repo.FindPatient(2)));
    }

    [Theory]
    [InlineData("Ol", "0671234567", 1990, "Name is too short")]
    [InlineData("Olena", "12", 1990, "Phone number is too short")]
    [InlineData("Olena", "0671234567", 1800, "Wrong birth year")]
    public void RegisterPatient_BadData_ReturnsMinusOne(
        string name, string phone, int year, string message)
    {
        Assert.Equal(-1, desk.RegisterPatient(name, phone, year, "", ""));
        Assert.Equal(message, desk.LastMessage);
    }

    [Fact]
    public void RegisterPatient_GoodData_ReturnsNextId()
    {
        Assert.Equal(3, desk.RegisterPatient("Olena", "0671234567", 1990, "", ""));
    }

    [Fact]
    public void ChangeStatus_UnknownId_ReturnsFalse()
    {
        Assert.False(desk.ChangeStatus(5, "confirm"));
        Assert.Equal("Appointment #5 not found", desk.LastMessage);
    }

    [Fact]
    public void ChangeStatus_ConfirmThenComplete_Allowed()
    {
        var a = Book(2, 1, "CONS");

        Assert.True(desk.ChangeStatus(a.Id, "confirm"));
        Assert.True(desk.ChangeStatus(a.Id, "complete"));
        Assert.False(desk.ChangeStatus(a.Id, "confirm"));
        Assert.Equal(
            $"Cannot confirm appointment #{a.Id} in status Completed", desk.LastMessage);
    }

    [Fact]
    public void ChangeStatus_CompleteCancelled_Throws()
    {
        var a = Book(2, 1, "CONS");
        desk.ChangeStatus(a.Id, "cancel");

        Assert.Throws<InvalidOperationException>(() => desk.ChangeStatus(a.Id, "complete"));
    }

    // Неявку можна поставити тільки коли час прийому минув.
    [Fact]
    public void ChangeStatus_NoShow_OnlyAfterStart()
    {
        var future = Book(2, 1, "CONS");
        desk.ChangeStatus(future.Id, "confirm");
        var past = new Appointment { Id = 7, PatientId = 2, DoctorId = 1,
            Start = new DateTime(2000, 1, 3, 9, 0, 0), Status = AppointmentStatus.Confirmed };
        repo.Appointments.Add(past);

        Assert.False(desk.ChangeStatus(future.Id, "noshow"));
        Assert.True(desk.ChangeStatus(7, "noshow"));
    }
}
