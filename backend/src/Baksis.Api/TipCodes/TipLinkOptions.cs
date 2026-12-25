using System.ComponentModel.DataAnnotations;

namespace Baksis.Api.TipCodes;

public sealed class TipLinkOptions
{
    public const string SectionName = "TipLinks";

    /// <summary>
    /// The start of every link in a QR. "baksis://t" opens only in the app.
    /// Use https only with a domain that we own, because a phone camera opens that address too.
    /// </summary>
    [Required, RegularExpression(@"^(baksis|https)://\S*[^/\s]$")]
    public required string BaseUrl { get; init; }

    public string GetLink(string code) => $"{BaseUrl}/{code}";
}
