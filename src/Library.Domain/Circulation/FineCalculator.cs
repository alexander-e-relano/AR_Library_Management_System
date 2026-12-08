namespace Library.Domain;

public static class FineCalculator
{
    public static int DaysLate(DateOnly dueOn, DateOnly asOf) =>
        asOf > dueOn ? asOf.DayNumber - dueOn.DayNumber : 0;

    public static decimal OverdueFine(DateOnly dueOn, DateOnly asOf, decimal dailyRate)
    {
        if (dailyRate < 0)
            throw new DomainException("Daily fine rate cannot be negative.");

        return DaysLate(dueOn, asOf) * dailyRate;
    }
}
