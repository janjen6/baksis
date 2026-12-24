using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Baksis.Api.Authentication;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public required string Issuer { get; init; }

    [Required]
    public required string Audience { get; init; }

    [Range(1, 60)]
    public required int AccessTokenMinutes { get; init; }

    /// <summary>A secret. It comes from user secrets or an environment variable, never from Git.</summary>
    [Required, MinLength(32)]
    public required string SigningKey { get; init; }

    public SymmetricSecurityKey GetSecurityKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
