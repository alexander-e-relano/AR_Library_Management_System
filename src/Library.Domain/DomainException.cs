namespace Library.Domain;

/// <summary>
/// A circulation or inventory rule was broken. Nothing has been changed yet.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
