using System.Text.Json;
using RestfulApi.Automation.Api;
using RestfulApi.Automation.Fixtures;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.Tests;

/// <summary>Apps read these answers, so their fields, types and dates are promises.</summary>
[Trait("Category", "Contract")]
[Trait("Risk", "R4")]
public sealed class ContractTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private static readonly TimeSpan ClockDifference = TimeSpan.FromMinutes(5);

    [Fact(DisplayName = "TC15: A saved object has its fields, its type and the time it was saved")]
    public async Task Saved_object_has_the_agreed_shape()
    {
        var response = await fixture.Api.CreateAsync(ApiFixture.LoadRequest("create-ipad.json"));
        var created = fixture.DeleteLater(response.As<ApiObject>());

        Assert.Equal("application/json", response.ContentType);
        var savedAt = DateTimeOffset.FromUnixTimeMilliseconds(created.CreatedAt!.Value);
        Assert.Equal(DateTimeOffset.UtcNow, savedAt, ClockDifference);
    }

    [Theory(DisplayName = "TC16: The contract check notices a changed answer")]
    [InlineData("""{ "id": "1", "name": "A", "data": null, "surprise": true }""")]
    [InlineData("""{ "id": 1, "name": "A", "data": null }""")]
    [InlineData("""{ "name": "A", "data": null }""")]
    [InlineData("<html>Down for maintenance</html>")]
    public void Contract_check_works(string body) =>
        Assert.Throws<JsonException>(() => new ApiResponse(default, body, null).As<ApiObject>());
}
