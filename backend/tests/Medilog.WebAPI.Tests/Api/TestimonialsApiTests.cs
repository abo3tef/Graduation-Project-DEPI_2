using System.Net;
using System.Text.Json;
using Medilog.WebAPI.Tests.Support;

namespace Medilog.WebAPI.Tests.Api;

public sealed class TestimonialsApiTests
{
    [Fact]
    public async Task Get_returns_a_list_without_authentication()
    {
        using var factory = new WebApiFactory(useTestAuthentication: false);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/testimonials");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
    }
}
