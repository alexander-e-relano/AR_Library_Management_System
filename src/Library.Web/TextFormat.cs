using System.Globalization;
using Library.Domain;

namespace Library.Web;

public static class TextFormat
{
    public static string Date(DateOnly date) =>
        date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    public static string Money(decimal amount) =>
        "₱" + amount.ToString("N2", CultureInfo.InvariantCulture);

    public static string SignedQty(int quantity) =>
        quantity > 0 ? $"+{quantity}" : quantity.ToString(CultureInfo.InvariantCulture);

    public static string LedgerType(LedgerEntryType type) => type switch
    {
        LedgerEntryType.Receipt => "Receipt",
        LedgerEntryType.Adjustment => "Adjustment",
        LedgerEntryType.WriteOff => "Write-off",
        LedgerEntryType.RepairOut => "To repair",
        LedgerEntryType.RepairIn => "From repair",
        _ => type.ToString()
    };

    public static string Average(decimal averageCost, int onHand) =>
        onHand == 0 ? "—" : Money(decimal.Round(averageCost, 2, MidpointRounding.AwayFromZero));

    public static bool TryDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    public static bool TryMoney(string? text, out decimal amount) =>
        decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
}
