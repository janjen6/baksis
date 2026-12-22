using System.Net;
using System.Net.Http.Json;
using System.Text;
using Baksis.Application.Accounts;
using Baksis.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Baksis.IntegrationTests.Accounts;

public class RegisterTests(BaksisApiFactory factory)
{
    private const string Password = "correct horse battery";

    [Fact]
    public async Task New_account_is_created_and_its_password_is_hashed()
    {
        var email = NewEmail();

        using var response = await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var profile = await response.Content.ReadFromJsonAsync<UserProfile>(TestContext.Current.CancellationToken);
        Assert.Equal(new UserProfile(profile!.Id, email, "Ana"), profile);

        await using var scope = factory.Services.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<BaksisDbContext>()
            .Users.SingleAsync(user => user.Id == profile.Id, TestContext.Current.CancellationToken);
        Assert.NotNull(user.PasswordHash);
        Assert.DoesNotContain(Password, user.PasswordHash);
    }

    [Fact]
    public async Task Email_can_be_registered_once_regardless_of_letter_case()
    {
        var email = NewEmail();
        using var first = await RegisterAsync(email);

        using var second = await RegisterAsync(email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Same_email_sent_many_times_at_once_creates_one_account()
    {
        var email = NewEmail();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => RegisterAsync(email)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(7, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("not-an-email", Password, "Ana", "Email")]
    [InlineData("ana@example.com", "too short", "Ana", "Password")]
    [InlineData("ana@example.com", Password, " ", "DisplayName")]
    [InlineData(null, Password, "Ana", "Email")]
    public async Task Invalid_input_is_rejected_with_the_field_name(
        string? email, string password, string displayName, string field)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register", new { email, password, displayName }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.Equal([field], problem!.Errors.Keys);
    }

    [Fact]
    public async Task Body_that_is_not_json_is_a_bad_request()
    {
        using var client = factory.CreateClient();
        using var content = new StringContent("{not json", Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(
            "/api/v1/auth/register", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private async Task<HttpResponseMessage> RegisterAsync(string email)
    {
        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email, password = Password, displayName = "Ana" },
            TestContext.Current.CancellationToken);
    }
}
