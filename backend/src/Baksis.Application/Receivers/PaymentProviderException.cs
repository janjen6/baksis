namespace Baksis.Application.Receivers;

/// <summary>Stripe did not answer, refused the request, or is not configured. The caller can only try again later.</summary>
public sealed class PaymentProviderException(string message, Exception? innerException = null)
    : Exception(message, innerException);
