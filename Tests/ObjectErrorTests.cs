using System.Net;
using RestfulApi.Automation.Fixtures;
using RestfulApi.Automation.Models;
using RestfulApi.Automation.Support;

namespace RestfulApi.Automation.Tests;

[Trait("Category", "Negative")]
[Trait("Risk", "R3")]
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

    [Theory(DisplayName = "TC10: POST with a broken body returns 400")]
    [InlineData("{ \"name\": ")]
    [InlineData("not json")]
    [InlineData("[]")]
    public async Task Broken_body_is_refused(string body)
    {
        var response = await fixture.Api.CreateRawAsync(body);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal("Invalid request body", response.As<ApiError>().Error);
    }

    [Theory(DisplayName = "TC13: An unknown id cannot be changed, and is not created by accident")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    public async Task Unknown_id_cannot_be_changed(string method)
    {
        var id = Guid.NewGuid().ToString("N");
        var body = new ObjectRequest("Should not exist", null);

        var response = method == "PUT"
            ? await fixture.Api.ReplaceAsync(id, body)
            : await fixture.Api.ChangeAsync(id, body);

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Api.GetAsync(id)).Status);
    }

    [Trait("Known", "OBJ-2")]
    [Fact(DisplayName = "TC14: An object without a name is refused")]
    public async Task Name_is_required() => await KnownIssue.ExpectFailureAsync("OBJ-2", async () =>
    {
        var response = await fixture.Api.CreateRawAsync("""{ "data": { "price": 10 } }""");
        if (response.Status == HttpStatusCode.OK)
            fixture.DeleteLater(response.As<ApiObject>());

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
    });
}
