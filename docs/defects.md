# Реєстр дефектів

Номери рядків - за міткою `baseline`. Пріоритет = серйозність × частота (частота не більше 4).
Профільний дефект варіанта 4 - великий клас (D-01).

| ID | Місце (файл:рядки) | Дефект | Серйозність | Частота | Пріоритет |
|---|---|---|---|---|---|
| D-01 | SchedulePlanner.cs:4-288 | Великий клас | 5 | 1 | 5 |
| D-02 | SchedulePlanner.cs:21-103 | Довгий метод | 5 | 1 | 5 |
| D-03 | FeeCalculator.cs:33-41; SchedulePlanner.cs:171-179, 238-246 | Дублювання коду | 4 | 3 | 12 |
| D-04 | SchedulePlanner.cs:113-122, 225-233 | Дублювання коду | 3 | 2 | 6 |
| D-05 | SchedulePlanner.cs:40-44, 54-78, 259-261; FeeCalculator.cs:12-26 | Магічне число | 3 | 4 | 12 |
| D-06 | Models.cs:31; SchedulePlanner.cs:10, 142-157 | Одержимість елементарними типами | 4 | 4 | 16 |
| D-07 | SchedulePlanner.cs:153-159; AuditLog.cs:10-17 | Проковтнутий виняток | 4 | 2 | 8 |
| D-08 | SchedulePlanner.cs:27-36, 91; ReceptionDesk.cs:9-41 | Помилка кодом замість винятку | 4 | 4 | 16 |
| D-09 | SchedulePlanner.cs:46-47, 283-287 | Мертвий код | 2 | 2 | 4 |
| D-10 | ClinicRepository.cs:6-11; SchedulePlanner.cs:12-13; FeeCalculator.cs:6 | Глобальний стан | 4 | 4 | 16 |
| D-11 | SchedulePlanner.cs:32, 55-56; ReceptionDesk.cs; FeeCalculator.cs:25 | Прихована залежність від часу | 4 | 4 | 16 |
| D-12 | ReceptionDesk.cs:29-77 | Складні умови | 3 | 1 | 3 |
| D-13 | ClinicRepository.cs:56-57; ReceptionDesk.cs:9-10; Program.cs | Довгий список параметрів | 2 | 3 | 6 |
| D-14 | Models.cs:5-39; ClinicRepository.cs:9-11 | Відкриті поля і колекції | 3 | 3 | 9 |
| D-15 | SchedulePlanner.cs:268-272 | Заздрість до чужих даних | 2 | 1 | 2 |
| D-16 | SchedulePlanner.cs:8-9, 57, 83-94 | Тимчасове поле | 3 | 2 | 6 |

## Картки

### D-01. Великий клас

- **Місце:** SchedulePlanner.cs:4-288
- **Дефект:** 13 полів і 20 методів: запис, відпустки, смс, статистика, звіти
- **Доказ** (SchedulePlanner.cs, рядки 6-18):

```csharp
    private ClinicRepository repo = ClinicRepository.Current;
    private FeeCalculator fees = new FeeCalculator();
    private string lastError = "";
    private DateTime foundAt;
    private List<string> holidays = new List<string>(); // "doctorId|from|to"
    private string clinicName = "City Clinic #3";
    public static bool SmsEnabled = true;
    private static int smsCounter = 0;
    private List<string> outbox = new List<string>();
    private int bookedCount = 0;
    private int urgentCount = 0;
    private int failedCount = 0;
    private Dictionary<string, int> perType = new Dictionary<string, int>();
```

- **Чим шкодить:** будь-яка зміна зачіпає один файл, а перевірити частину окремо не можна
- **Категорія впливу:** читаність, змінюваність, тестованість
- **Серйозність:** 5 з 5; **Частота:** 1; **Пріоритет:** 5
- **Гіпотеза виправлення:** Extract Class, Move Method

### D-02. Довгий метод

- **Місце:** SchedulePlanner.cs:21-103
- **Дефект:** Book: 54 логічні рядки, CC = 21, вкладеність 5
- **Доказ** (SchedulePlanner.cs, рядки 64-80):

```csharp
            foreach (Appointment a in dayList)
            {
                if (a.Start < t.AddMinutes(len))
                {
                    if (t < a.Start.AddMinutes(a.Minutes))
                    {
                        ok = false;
                        break;
                    }
                }
            }
            foreach (Appointment a in mine)
            {
                // між візитами пацієнта мінімум 30 хв
                if (Math.Abs((a.Start - t).TotalMinutes) < 30)
                    ok = false;
            }
```

- **Чим шкодить:** щоб перевірити всі шляхи, треба понад 20 тестів, і правило легко зламати
- **Категорія впливу:** читаність, тестованість
- **Серйозність:** 5 з 5; **Частота:** 1; **Пріоритет:** 5
- **Гіпотеза виправлення:** Extract Method, Replace Temp with Query

### D-03. Дублювання коду

- **Місце:** FeeCalculator.cs:33-41; SchedulePlanner.cs:171-179, 238-246
- **Дефект:** один і той самий switch на 9 рядків, три входження
- **Доказ** (SchedulePlanner.cs, рядки 171-179):

```csharp
        string vt;
        switch (a.VisitType)
        {
            case "CONS": vt = "consultation"; break;
            case "FUP": vt = "follow-up"; break;
            case "PROC": vt = "procedure"; break;
            case "VACC": vt = "vaccination"; break;
            default: vt = "visit"; break;
        }
```

- **Чим шкодить:** новий вид візиту треба дописати в трьох місцях, і одне легко забути
- **Категорія впливу:** змінюваність, надійність
- **Серйозність:** 4 з 5; **Частота:** 3; **Пріоритет:** 12
- **Гіпотеза виправлення:** Extract Method, Replace Conditional with Table

### D-04. Дублювання коду

- **Місце:** SchedulePlanner.cs:113-122, 225-233
- **Дефект:** відбір записів лікаря за день написаний двічі
- **Доказ** (SchedulePlanner.cs, рядки 225-233):

```csharp
        List<Appointment> dayList = new List<Appointment>();
        foreach (Appointment x in repo.Appointments)
        {
            if (x.DoctorId != doctorId || x.Start.Date != day.Date)
                continue;
            if (x.Status == AppointmentStatus.Cancelled)
                continue;
            dayList.Add(x);
        }
```

- **Чим шкодить:** правило, які записи рахувати, може розійтися між звітом і добором часу
- **Категорія впливу:** змінюваність, надійність
- **Серйозність:** 3 з 5; **Частота:** 2; **Пріоритет:** 6
- **Гіпотеза виправлення:** Replace Temp with Query

### D-05. Магічне число

- **Місце:** SchedulePlanner.cs:40-44, 54-78, 259-261; FeeCalculator.cs:12-26
- **Дефект:** тривалості, ціни, ставки, обід і паузи записані числами
- **Доказ** (FeeCalculator.cs, рядки 18-27):

```csharp
        }
        if (UseOldPrices)
            fee = fee * 0.8m;
        if (a.Urgent)
            fee = fee * 1.25m; // націнка за терміновість
        // страхова покриває 30%, пенсіонерам (65+) ще -10%
        if (p.InsuranceNo != null && p.InsuranceNo != "")
            fee = fee * 0.7m;
        if (DateTime.Now.Year - p.BirthYear >= 65)
            fee = fee - fee * 0.1m;
```

- **Чим шкодить:** незрозуміло, що означає число, і міняти його доводиться шукати по коду
- **Категорія впливу:** читаність, змінюваність
- **Серйозність:** 3 з 5; **Частота:** 4; **Пріоритет:** 12
- **Гіпотеза виправлення:** Replace Magic Number with Constant

### D-06. Одержимість елементарними типами

- **Місце:** Models.cs:31; SchedulePlanner.cs:10, 142-157
- **Дефект:** вид візиту рядком, відпустка рядком "лікар|з|по"
- **Доказ** (SchedulePlanner.cs, рядки 142-156):

```csharp
        holidays.Add(doctorId + "|" + from.ToString("yyyy-MM-dd") + "|"
            + to.ToString("yyyy-MM-dd"));
        AuditLog.Write("HOLIDAY doctor " + doctorId);
        return true;
    }

    public bool IsOnHoliday(int doctorId, DateTime day)
    {
        foreach (string h in holidays)
        {
            string[] parts = h.Split('|');
            try
            {
                if (int.Parse(parts[0]) == doctorId && day.Date >= DateTime.Parse(parts[1])
                    && day.Date < DateTime.Parse(parts[2]))
```

- **Чим шкодить:** будь-яка помилка в рядку мовчки міняє поведінку
- **Категорія впливу:** надійність, змінюваність
- **Серйозність:** 4 з 5; **Частота:** 4; **Пріоритет:** 16
- **Гіпотеза виправлення:** Replace Primitive with Value Object

### D-07. Проковтнутий виняток

- **Місце:** SchedulePlanner.cs:153-159; AuditLog.cs:10-17
- **Дефект:** порожні блоки catch
- **Доказ** (AuditLog.cs, рядки 9-17):

```csharp
    {
        try
        {
            string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            File.AppendAllText(FileName, stamp + " " + message + "\n");
        }
        catch
        {
        }
```

- **Чим шкодить:** збій журналу чи зіпсована відпустка не видно зовсім
- **Категорія впливу:** надійність
- **Серйозність:** 4 з 5; **Частота:** 2; **Пріоритет:** 8
- **Гіпотеза виправлення:** ловити конкретний виняток і не мовчати

### D-08. Помилка кодом замість винятку

- **Місце:** SchedulePlanner.cs:27-36, 91; ReceptionDesk.cs:9-41
- **Дефект:** null і GetLastError, -1, false і LastMessage
- **Доказ** (SchedulePlanner.cs, рядки 87-92):

```csharp
        if (foundAt == DateTime.MinValue)
        {
            failedCount++;
            lastError = "No free slot for " + visitType;
            return null;
        }
```

- **Чим шкодить:** викликач може забути перевірити і впасти пізніше
- **Категорія впливу:** надійність
- **Серйозність:** 4 з 5; **Частота:** 4; **Пріоритет:** 16
- **Гіпотеза виправлення:** Replace Error Code with Exception

### D-09. Мертвий код

- **Місце:** SchedulePlanner.cs:46-47, 283-287
- **Дефект:** закоментований блок і метод IsLunchBreak, який ніхто не викликає
- **Доказ** (SchedulePlanner.cs, рядки 283-287):

```csharp
    private bool IsLunchBreak(DateTime t, int minutes)
    {
        DateTime lunch = t.Date.AddHours(13);
        return t < lunch.AddHours(1) && t.AddMinutes(minutes) > lunch;
    }
```

- **Чим шкодить:** читач думає, що обід перевіряється цим методом, а це не так
- **Категорія впливу:** читаність
- **Серйозність:** 2 з 5; **Частота:** 2; **Пріоритет:** 4
- **Гіпотеза виправлення:** Remove Dead Code

### D-10. Глобальний стан

- **Місце:** ClinicRepository.cs:6-11; SchedulePlanner.cs:12-13; FeeCalculator.cs:6
- **Дефект:** статичні Current, lastId, SmsEnabled, smsCounter, UseOldPrices
- **Доказ** (ClinicRepository.cs, рядки 4-11):

```csharp
public class ClinicRepository
{
    public static ClinicRepository Current = new ClinicRepository();
    private static int lastId = 1000;

    public List<Patient> Patients = new List<Patient>();
    public List<Doctor> Doctors = new List<Doctor>();
    public List<Appointment> Appointments = new List<Appointment>();
```

- **Чим шкодить:** тести впливають один на одного, сховище не підмінити
- **Категорія впливу:** тестованість, надійність
- **Серйозність:** 4 з 5; **Частота:** 4; **Пріоритет:** 16
- **Гіпотеза виправлення:** передати залежність у конструктор (шов)

### D-11. Прихована залежність від часу

- **Місце:** SchedulePlanner.cs:32, 55-56; ReceptionDesk.cs; FeeCalculator.cs:25
- **Дефект:** DateTime.Now і DateTime.Today прямо в логіці
- **Доказ** (SchedulePlanner.cs, рядки 53-56):

```csharp
        if (!urgent)
            to = to.AddMinutes(-30); // остання година - для термінових
        if (day.Date == DateTime.Today && from < DateTime.Now)
            from = DateTime.Today.AddHours(DateTime.Now.Hour + 1);
```

- **Чим шкодить:** результат залежить від дня запуску, межі не перевірити
- **Категорія впливу:** тестованість
- **Серйозність:** 4 з 5; **Частота:** 4; **Пріоритет:** 16
- **Гіпотеза виправлення:** параметр часу або метод для підміни (шов)

### D-12. Складні умови

- **Місце:** ReceptionDesk.cs:29-77
- **Дефект:** ChangeStatus: CC = 14, переходи станів у switch за рядком дії
- **Доказ** (ReceptionDesk.cs, рядки 40-52):

```csharp
            case "confirm":
                if (a.Status == AppointmentStatus.Booked)
                    a.Status = AppointmentStatus.Confirmed;
                break;
            case "complete":
                if (a.Status == AppointmentStatus.Cancelled)
                    throw new InvalidOperationException("Cannot complete a cancelled visit");
                if (a.Status == AppointmentStatus.Confirmed)
                    a.Status = AppointmentStatus.Completed;
                break;
            case "cancel":
                if (a.Status == AppointmentStatus.Booked || a.Status == AppointmentStatus.Confirmed)
                    a.Status = AppointmentStatus.Cancelled;
```

- **Чим шкодить:** яким переходом з якого стану можна, видно тільки після читання всього методу
- **Категорія впливу:** читаність, тестованість
- **Серйозність:** 3 з 5; **Частота:** 1; **Пріоритет:** 3
- **Гіпотеза виправлення:** Replace Conditional with Table

### D-13. Довгий список параметрів

- **Місце:** ClinicRepository.cs:56-57; ReceptionDesk.cs:9-10; Program.cs
- **Дефект:** AddDoctor 6 параметрів, RegisterPatient і Book по 5
- **Доказ** (ReceptionDesk.cs, рядки 9-10):

```csharp
    public int RegisterPatient(string fullName, string phone, int birthYear, string insuranceNo,
        string email)
```

- **Чим шкодить:** легко переплутати місцями два рядки чи два числа
- **Категорія впливу:** читаність, надійність
- **Серйозність:** 2 з 5; **Частота:** 3; **Пріоритет:** 6
- **Гіпотеза виправлення:** Introduce Parameter Object

### D-14. Відкриті поля і колекції

- **Місце:** Models.cs:5-39; ClinicRepository.cs:9-11
- **Дефект:** публічні поля Patient та Appointment і публічні списки сховища
- **Доказ** (ClinicRepository.cs, рядки 9-11):

```csharp
    public List<Patient> Patients = new List<Patient>();
    public List<Doctor> Doctors = new List<Doctor>();
    public List<Appointment> Appointments = new List<Appointment>();
```

- **Чим шкодить:** стан можна змінити з будь-якого місця в обхід правил
- **Категорія впливу:** надійність, змінюваність
- **Серйозність:** 3 з 5; **Частота:** 3; **Пріоритет:** 9
- **Гіпотеза виправлення:** Encapsulate Field / Collection

### D-15. Заздрість до чужих даних

- **Місце:** SchedulePlanner.cs:268-272
- **Дефект:** DescribeDoctor читає тільки поля Doctor
- **Доказ** (SchedulePlanner.cs, рядки 268-272):

```csharp
    public string DescribeDoctor(Doctor d)
    {
        return "Dr. " + d.Name + " (" + d.Specialty + "), room " + d.Room + ", "
            + d.StartHour + ":00-" + d.EndHour + ":00";
    }
```

- **Чим шкодить:** опис лікаря шукають не там, де лікар
- **Категорія впливу:** читаність
- **Серйозність:** 2 з 5; **Частота:** 1; **Пріоритет:** 2
- **Гіпотеза виправлення:** Move Method

### D-16. Тимчасове поле

- **Місце:** SchedulePlanner.cs:8-9, 57, 83-94
- **Дефект:** foundAt і lastError живуть тільки під час Book
- **Доказ** (SchedulePlanner.cs, рядки 82-88):

```csharp
            {
                foundAt = t;
                break;
            }
        }
        if (foundAt == DateTime.MinValue)
        {
```

- **Чим шкодить:** значення від попереднього виклику може вплинути на наступний
- **Категорія впливу:** надійність, читаність
- **Серйозність:** 3 з 5; **Частота:** 2; **Пріоритет:** 6
- **Гіпотеза виправлення:** Replace Temp with Query

## Знайдені помилки поведінки (не виправляються під час рефакторингу)

- Обід перевіряється тільки за годиною початку (`t.Hour == 13`), тому візит з 12:50 заходить
  на обід. Правильний метод `IsLunchBreak` є, але його не викликають.
- Пауза 30 хв між візитами пацієнта рахується між початками, а не між кінцем і початком.
- Останній день відпустки не вважається відпусткою (`day.Date < to`).
