using System.Net;
using System.Text;
using Baksis.Application.Accounts;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Baksis.IntegrationTests.Accounts;

public sealed class AccessTokenTests(BaksisApiFactory factory) : IDisposable
{
    private readonly HttpClient _client = factory.CreateClient();

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Request_without_a_token_is_rejected()
    {
        using var response = await _client.GetMeAsync(accessToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    // The first row proves that the other rows fail for the reason in their name.
    [Theory]
    [InlineData("valid", HttpStatusCode.OK)]
    [InlineData("expired", HttpStatusCode.Unauthorized)]
    [InlineData("signed with another key", HttpStatusCode.Unauthorized)]
    [InlineData("for another audience", HttpStatusCode.Unauthorized)]
    [InlineData("for a deleted account", HttpStatusCode.Unauthorized)]
    public async Task Only_a_valid_token_is_accepted(string token, HttpStatusCode expected)
    {
        using var registered = await _client.RegisterAsync(AccountClient.NewEmail());
        var profile = await registered.ReadAsync<UserProfile>();

        var accessToken = CreateToken(
            token == "for a deleted account" ? Guid.NewGuid() : profile.Id,
            token == "expired" ? DateTime.UtcNow.AddMinutes(-1) : DateTime.UtcNow.AddMinutes(5),
            token == "signed with another key" ? new string('x', 40) : BaksisApiFactory.JwtSigningKey,
            token == "for another audience" ? "another-api" : "baksis-api");
        using var response = await _client.GetMeAsync(accessToken);

        Assert.Equal(expected, response.StatusCode);
    }

    private static string CreateToken(Guid userId, DateTime expires, string key, string audience) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "https://baksis.app",
            Audience = audience,
            NotBefore = expires.AddMinutes(-15),
            Expires = expires,
            Claims = new Dictionary<string, object> { ["sub"] = userId.ToString() },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256),
        });
}
