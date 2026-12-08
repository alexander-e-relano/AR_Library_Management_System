using System.Globalization;

namespace Library.Domain;

public enum AvailabilityState
{
    InStock,
    AllOnLoan,
    InRepair,
    NotInStock
}

/// <summary>
/// Derived from the stock ledger and open loans. It is not stored.
/// </summary>
public readonly record struct Availability(int OnHand, int Available, int OnLoan, int InRepair, DateOnly? NextDue)
{
    public AvailabilityState State =>
        Available > 0 ? AvailabilityState.InStock
        : OnLoan > 0 ? AvailabilityState.AllOnLoan
        : InRepair > 0 ? AvailabilityState.InRepair
        : AvailabilityState.NotInStock;

    public string Label => State switch
    {
        AvailabilityState.InStock => $"Available · {Available} of {OnHand}",
        AvailabilityState.AllOnLoan when NextDue is DateOnly due =>
            $"All on loan · next due {due.ToString("d MMM", CultureInfo.InvariantCulture)}",
        AvailabilityState.AllOnLoan => "All on loan",
        AvailabilityState.InRepair => "In repair",
        _ => "Not in stock"
    };
}
