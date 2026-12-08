namespace Library.Domain;

public sealed class CirculationPolicy
{
    public int MaxOpenLoans { get; set; } = 6;
    public int LoanPeriodDays { get; set; } = 14;
    public decimal DailyFineRate { get; set; } = 10m;
    public decimal DamageFee { get; set; } = 500m;
    public decimal LossFee { get; set; } = 1500m;
}
