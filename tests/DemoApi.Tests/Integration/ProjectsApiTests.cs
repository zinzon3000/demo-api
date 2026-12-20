using System.Net;
using System.Net.Http.Json;
using DemoApi.Domain;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DemoApi.Tests.Integration;

[Collection(ApiCollection.Name)]
public class ProjectsApiTests(WebApplicationFactory<Program> factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Create_ReturnsCreatedWithLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new { name = TestApi.Unique("project") });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsConflict()
    {
        var name = TestApi.Unique("duplicate");
        (await _client.PostAsJsonAsync("/api/projects", new { name })).EnsureSuccessStatusCode();

        var response = await _client.PostAsJsonAsync("/api/projects", new { name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_EmptyName_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/projects", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Get_Unknown_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/projects/{int.MaxValue}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Stats_CountsTasksByStatusAndOverdue()
    {
        var project = await _client.CreateProjectAsync();
        var inProgress = await _client.CreateTaskAsync(project.Id, "В работе");
        (await _client.ChangeStatusAsync(inProgress.Id, TaskItemStatus.InProgress)).EnsureSuccessStatusCode();
        await _client.CreateTaskAsync(project.Id, "Обычная");
        (await _client.PostAsJsonAsync("/api/tasks", new
        {
            projectId = project.Id,
            title = "Просрочена",
            dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)),
        })).EnsureSuccessStatusCode();

        var stats = await _client.GetFromJsonAsync<ProjectStats>($"/api/projects/{project.Id}/stats", TestApi.Json);

        Assert.NotNull(stats);
        Assert.Equal(project.Id, stats.ProjectId);
        Assert.Equal(3, stats.Total);
        Assert.Equal(2, stats.Todo);
        Assert.Equal(1, stats.InProgress);
        Assert.Equal(0, stats.Done);
        Assert.Equal(1, stats.Overdue);
    }

    [Fact]
    public async Task Stats_UnknownProject_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/projects/{int.MaxValue}/stats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Rename_ReturnsRenamedProject()
    {
        var project = await _client.CreateProjectAsync();
        var newName = $"renamed-{Guid.NewGuid():N}";

        var response = await _client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = newName });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var renamed = await response.Content.ReadFromJsonAsync<Project>(TestApi.Json);
        Assert.NotNull(renamed);
        Assert.Equal(project.Id, renamed.Id);
        Assert.Equal(newName, renamed.Name);
    }

    [Fact]
    public async Task Rename_ToTakenName_ReturnsConflict()
    {
        var first = await _client.CreateProjectAsync();
        var second = await _client.CreateProjectAsync();

        var response = await _client.PutAsJsonAsync($"/api/projects/{second.Id}", new { name = first.Name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Rename_UnknownProject_ReturnsNotFound()
    {
        var taken = await _client.CreateProjectAsync();

        var response = await _client.PutAsJsonAsync($"/api/projects/{int.MaxValue}", new { name = taken.Name });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
