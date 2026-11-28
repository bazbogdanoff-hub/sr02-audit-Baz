namespace ClinicReception;

public class FeeCalculator
{
    private const decimal OldPriceFactor = 0.8m;
    private const decimal UrgentFactor = 1.25m;
    private const decimal InsuredFactor = 0.7m;
    private const decimal PensionerDiscount = 0.1m;
    private const int PensionAge = 65;

    // тимчасово: бухгалтерія перераховує 2023 рік
    public static bool UseOldPrices = false;

    public decimal CalcFee(Appointment a, Patient p)
    {
        decimal fee = VisitCatalog.Find(a.VisitType).Fee;
        if (UseOldPrices)
            fee = fee * OldPriceFactor;
        if (a.Urgent)
            fee = fee * UrgentFactor; // націнка за терміновість
        // спочатку страхова, потім пенсійна знижка
        bool isInsured = !string.IsNullOrEmpty(p.InsuranceNo);
        // TODO TD-06: вік тільки за роком; строк - грудень
        bool isPensioner = DateTime.Now.Year - p.BirthYear >= PensionAge;
        if (isInsured)
            fee = fee * InsuredFactor;
        if (isPensioner)
            fee = fee - fee * PensionerDiscount;
        return Math.Round(fee, 2);
    }

    public string FormatInvoice(Appointment a, Patient p)
    {
        string vt = VisitCatalog.Find(a.VisitType).Name;
        string s = "Invoice #" + a.Id + ": " + p.FullName + ", " + vt;
        if (a.Urgent)
            s = s + " (urgent)";
        return s + " - " + a.Fee.ToString("0.00") + " UAH";
    }
}
