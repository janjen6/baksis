namespace Baksis.IntegrationTests;

public sealed class CorsTests(BaksisApiFactory factory)
{
    [Theory]
    [InlineData("http://localhost:8081", true)]
    [InlineData("https://evil.example", false)]
    public async Task Only_known_pages_may_call_the_api_from_a_browser(string origin, bool isAllowed)
    {
        using var client = factory.CreateClient();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/v1/auth/login");
        preflight.Headers.Add("Origin", origin);
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type");

        using var response = await client.SendAsync(preflight, TestContext.Current.CancellationToken);

        Assert.Equal(isAllowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
