namespace Baksis.Domain.TipCodes;

/// <summary>The public code inside a QR link. It can be deactivated, but never reactivated.</summary>
public sealed class TipCode
{
    public const int CodeLength = 8;

    // Used by EF Core.
    private TipCode()
    {
    }

    public TipCode(string code, TipCodeOwnerType ownerType, Guid ownerId, DateTimeOffset createdAt)
    {
        if (code is null || code.Length != CodeLength || !code.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException($"Code must be {CodeLength} ASCII letters or digits.", nameof(code));
        }

        if (!Enum.IsDefined(ownerType))
        {
            throw new ArgumentOutOfRangeException(nameof(ownerType));
        }

        if (ownerId == Guid.Empty)
        {
            throw new ArgumentException("Owner is required.", nameof(ownerId));
        }

        // Version 7 ids are ordered by time, which keeps inserts at the end of the primary key index.
        Id = Guid.CreateVersion7(createdAt);
        Code = code;
        OwnerType = ownerType;
        OwnerId = ownerId;
        CreatedAt = createdAt;
        IsActive = true;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; } = null!;

    public TipCodeOwnerType OwnerType { get; private set; }

    public Guid OwnerId { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void Deactivate() => IsActive = false;
}
