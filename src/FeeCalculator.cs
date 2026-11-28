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
        decimal fee;
        switch (a.VisitType)
        {
            case "CONS": fee = 450m; break;
            case "FUP": fee = 300m; break;
            case "PROC": fee = 900m; break;
            case "VACC": fee = 250m; break;
            default: fee = 450m; break;
        }
        if (UseOldPrices)
            fee = fee * OldPriceFactor;
        if (a.Urgent)
            fee = fee * UrgentFactor; // націнка за терміновість
        // спочатку страхова, потім пенсійна знижка
        if (p.InsuranceNo != null && p.InsuranceNo != "")
            fee = fee * InsuredFactor;
        if (DateTime.Now.Year - p.BirthYear >= PensionAge)
            fee = fee - fee * PensionerDiscount;
        return Math.Round(fee, 2);
    }

    public string FormatInvoice(Appointment a, Patient p)
    {
        string vt;
        switch (a.VisitType)
        {
            case "CONS": vt = "consultation"; break;
            case "FUP": vt = "follow-up"; break;
            case "PROC": vt = "procedure"; break;
            case "VACC": vt = "vaccination"; break;
            default: vt = "visit"; break;
        }
        string s = "Invoice #" + a.Id + ": " + p.FullName + ", " + vt;
        if (a.Urgent)
            s = s + " (urgent)";
        return s + " - " + a.Fee.ToString("0.00") + " UAH";
    }
}
