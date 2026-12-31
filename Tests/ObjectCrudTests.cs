using System.Net;
using RestfulApi.Automation.Fixtures;
using RestfulApi.Automation.Models;

namespace RestfulApi.Automation.Tests;

[Trait("Category", "Crud")]
public sealed class ObjectCrudTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact(DisplayName = "TC01: GET /objects returns a list where every object has an id")]
    public async Task List_is_not_empty_and_has_ids()
    {
        var response = await fixture.Api.GetAllAsync();

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var objects = response.As<List<ApiObject>>();
        Assert.NotEmpty(objects);
        Assert.All(objects, o => Assert.False(string.IsNullOrWhiteSpace(o.Id)));
    }

    [Fact(DisplayName = "TC02: GET /objects?id=1&id=3 returns only those two")]
    public async Task List_can_be_filtered_by_id()
    {
        var response = await fixture.Api.GetByIdsAsync("1", "3");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(["1", "3"], response.As<List<ApiObject>>().Select(o => o.Id));
    }

    [Fact(DisplayName = "TC03: POST creates an object that GET then returns")]
    public async Task Created_object_can_be_read_back()
    {
        var request = ApiFixture.LoadRequest("create-ipad.json");

        var created = await fixture.CreateObjectAsync(request);

        Assert.NotNull(created.CreatedAt);
        var response = await fixture.Api.GetAsync(created.Id);
        Assert.Equal(HttpStatusCode.OK, response.Status);
        AssertSame(request, response.As<ApiObject>());
    }

    [Fact(DisplayName = "TC04: PUT replaces the name and all of the data")]
    public async Task Put_replaces_everything()
    {
        var created = await fixture.CreateObjectAsync(ApiFixture.LoadRequest("create-ipad.json"));
        var replacement = ApiFixture.LoadRequest("update-ipad.json");

        var response = await fixture.Api.ReplaceAsync(created.Id, replacement);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.True(response.As<ApiObject>().UpdatedAt >= created.CreatedAt, "updatedAt should not be before createdAt");
        AssertSame(replacement, (await fixture.Api.GetAsync(created.Id)).As<ApiObject>());
    }

    [Fact(DisplayName = "TC05: PATCH with only a name keeps the data")]
    public async Task Patch_changes_only_the_name()
    {
        var request = ApiFixture.LoadRequest("create-ipad.json");
        var created = await fixture.CreateObjectAsync(request);

        var response = await fixture.Api.ChangeAsync(created.Id, new { name = "Renamed tablet" });

        Assert.Equal(HttpStatusCode.OK, response.Status);
        AssertSame(request with { Name = "Renamed tablet" }, (await fixture.Api.GetAsync(created.Id)).As<ApiObject>());
    }

    [Fact(DisplayName = "TC06: DELETE removes the object")]
    public async Task Deleted_object_is_gone()
    {
        var created = await fixture.CreateObjectAsync(ApiFixture.LoadRequest("create-ipad.json"));

        var response = await fixture.Api.DeleteAsync(created.Id);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        fixture.AlreadyDeleted(created.Id);
        Assert.Contains(created.Id, response.As<DeleteResult>().Message);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Api.GetAsync(created.Id)).Status);
    }

    private static void AssertSame(ObjectRequest expected, ApiObject actual)
    {
        Assert.Equal(expected.Name, actual.Name);
        Assert.NotNull(actual.Data);
        Assert.Equal(
            expected.Data.OrderBy(d => d.Key).Select(d => $"{d.Key}={d.Value}"),
            actual.Data.OrderBy(d => d.Key).Select(d => $"{d.Key}={d.Value}"));
    }
}
