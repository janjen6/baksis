namespace Baksis.Application.Receivers;

public enum ReceiverStatus
{
    /// <summary>The user never asked to receive tips.</summary>
    NotStarted,

    /// <summary>Stripe still needs information from the user, or is checking it.</summary>
    Pending,

    Active,
}
