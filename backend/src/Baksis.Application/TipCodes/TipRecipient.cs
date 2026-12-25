namespace Baksis.Application.TipCodes;

/// <summary>What a guest sees after scanning a QR. Anybody with the code can read this, so it holds no id or email.</summary>
public sealed record TipRecipient(string DisplayName, bool CanReceiveTips);
