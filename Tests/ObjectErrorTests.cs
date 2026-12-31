using System.Net;
using RestfulApi.Automation.Fixtures;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.Tests;

[Trait("Category", "Negative")]
public sealed class ObjectErrorTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact(DisplayName = "TC07: GET with an unknown id returns 404 and names the id")]
    public async Task Unknown_id_is_not_found()
    {
        var id = Guid.NewGuid().ToString("N");

        var response = await fixture.Api.GetAsync(id);

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        Assert.Contains(id, response.As<ApiError>().Error);
    }

    [Fact(DisplayName = "TC08: DELETE with an unknown id returns 404")]
    public async Task Unknown_id_cannot_be_deleted()
    {
        var response = await fixture.Api.DeleteAsync(Guid.NewGuid().ToString("N"));

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
    }

    [Fact(DisplayName = "TC09: DELETE on a built-in object is refused with 405")]
    public async Task Built_in_object_cannot_be_deleted()
    {
        var response = await fixture.Api.DeleteAsync("1");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.Status);
        Assert.Contains("reserved id", response.As<ApiError>().Error);
    }

    [Fact(DisplayName = "TC10: POST with broken JSON returns 400")]
    public async Task Broken_json_is_refused()
    {
        var response = await fixture.Api.CreateRawAsync("{ \"name\": ");

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal("Invalid request body", response.As<ApiError>().Error);
    }
}
