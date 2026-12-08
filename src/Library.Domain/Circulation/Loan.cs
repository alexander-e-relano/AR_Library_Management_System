namespace Library.Domain;

public enum ReturnDisposition
{
    Good,
    Damaged,
    Lost
}

public sealed class Loan
{
    public Guid Id { get; set; }
    public Guid CopyId { get; set; }
    public Guid MemberId { get; set; }
    public DateOnly IssuedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public DateOnly? ReturnedOn { get; set; }
    public ReturnDisposition? Disposition { get; set; }

    public bool IsOpen => ReturnedOn is null;
}
