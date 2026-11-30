using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BallastLane.Application.DTOs;
using BallastLane.Domain.Common;
using BallastLane.Domain.Entities;
using BallastLane.Infrastructure.Configuration;
using BallastLane.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using NpgsqlTypes;

namespace BallastLane.Tests.Api;

public sealed class ApiEndpointsIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly WebApplicationFactory<Program> _factory;
    private readonly List<Guid> _createdUserIds = [];

    public ApiEndpointsIntegrationTests(WebApplicationFactory<Program> factory)
    {
        DotEnvLoader.LoadFromAncestorDotEnv();
        _factory = factory;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (_createdUserIds.Count == 0)
        {
            return;
        }

        var connStr = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr))
        {
            return;
        }

        await using var connection = new NpgsqlConnection(connStr);
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM users WHERE id = ANY(@ids);", connection);
        cmd.Parameters.Add(new NpgsqlParameter("@ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid)
        {
            Value = _createdUserIds.ToArray()
        });
        await cmd.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task PublicEndpoints_HealthAndPublicStats_Return200WithCamelCaseJsonWithoutAuth()
    {
        using var client = _factory.CreateClient();

        var healthResponse = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, healthResponse.StatusCode);

        using var healthDoc = JsonDocument.Parse(await healthResponse.Content.ReadAsStringAsync());
        Assert.Equal("ok", healthDoc.RootElement.GetProperty("status").GetString());
        Assert.Equal("connected", healthDoc.RootElement.GetProperty("database").GetString());
        Assert.EndsWith("Z", healthDoc.RootElement.GetProperty("timestampUtc").GetString());

        var statsResponse = await client.GetAsync("/api/tasks/public-stats");
        Assert.Equal(HttpStatusCode.OK, statsResponse.StatusCode);

        using var statsDoc = JsonDocument.Parse(await statsResponse.Content.ReadAsStringAsync());
        Assert.True(statsDoc.RootElement.GetProperty("totalUsers").GetInt32() >= 1);
        Assert.True(statsDoc.RootElement.GetProperty("totalTasks").GetInt32() >= 3);
        Assert.True(statsDoc.RootElement.GetProperty("completedTasks").GetInt32() >= 1);
        Assert.EndsWith("Z", statsDoc.RootElement.GetProperty("serverTimeUtc").GetString());
    }

    [Fact]
    public async Task CorsPreflight_FromLocalhost4200_ReturnsAllowedOriginHeader()
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/tasks");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        var response = await client.SendAsync(request);

        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.Contains("http://localhost:4200", origins);
    }

    [Theory]
    [InlineData("GET", "/api/users/me")]
    [InlineData("GET", "/api/tasks")]
    [InlineData("POST", "/api/tasks")]
    [InlineData("PUT", "/api/tasks/7c9e6679-7425-40de-944b-e07fc1f90ae7")]
    [InlineData("DELETE", "/api/tasks/7c9e6679-7425-40de-944b-e07fc1f90ae7")]
    public async Task ProtectedEndpoints_MissingOrInvalidJwt_Return401WithStandardErrorEnvelope(string method, string path)
    {
        using var client = _factory.CreateClient();

        using var missingReq = new HttpRequestMessage(new HttpMethod(method), path);
        var missingRes = await client.SendAsync(missingReq);
        Assert.Equal(HttpStatusCode.Unauthorized, missingRes.StatusCode);
        using var missingDoc = JsonDocument.Parse(await missingRes.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.Unauthorized, missingDoc.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(missingDoc.RootElement.GetProperty("message").GetString()));

        using var invalidReq = new HttpRequestMessage(new HttpMethod(method), path);
        invalidReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");
        var invalidRes = await client.SendAsync(invalidReq);
        Assert.Equal(HttpStatusCode.Unauthorized, invalidRes.StatusCode);
        using var invalidDoc = JsonDocument.Parse(await invalidRes.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.Unauthorized, invalidDoc.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task DemoLoginAndUsersMe_ValidInvalidAndBlankPayloads_MatchContract()
    {
        using var client = _factory.CreateClient();

        var demoLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequestDto(DatabaseInitializer.DemoEmail, DatabaseInitializer.DemoPassword));
        Assert.Equal(HttpStatusCode.OK, demoLogin.StatusCode);

        var authDto = await demoLogin.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        Assert.NotNull(authDto);
        Assert.Equal(DatabaseInitializer.DemoFullName, authDto.User.FullName);
        Assert.Equal(DatabaseInitializer.DemoEmail, authDto.User.Email);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authDto.Token);
        var meResponse = await client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var meDto = await meResponse.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
        Assert.NotNull(meDto);
        Assert.Equal(DatabaseInitializer.DemoEmail, meDto.Email);

        client.DefaultRequestHeaders.Authorization = null;
        var wrongPass = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequestDto(DatabaseInitializer.DemoEmail, "WrongPassword!"));
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPass.StatusCode);
        using var wrongDoc = JsonDocument.Parse(await wrongPass.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.InvalidCredentials, wrongDoc.RootElement.GetProperty("code").GetString());

        var blankLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto("", ""));
        Assert.Equal(HttpStatusCode.BadRequest, blankLogin.StatusCode);
        using var blankDoc = JsonDocument.Parse(await blankLogin.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.ValidationError, blankDoc.RootElement.GetProperty("code").GetString());
        Assert.True(blankDoc.RootElement.GetProperty("errors").TryGetProperty("email", out _));
    }

    [Fact]
    public async Task RegisterConflictValidationAndFullTasksCrudWithCrossUserIsolation()
    {
        using var clientA = _factory.CreateClient();
        using var clientB = _factory.CreateClient();

        var emailA = $"api-a-{Guid.NewGuid():N}@ballastlane.test";
        var emailB = $"api-b-{Guid.NewGuid():N}@ballastlane.test";

        var regA = await clientA.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequestDto("User Alpha", emailA, "StrongPass123!"));
        Assert.Equal(HttpStatusCode.Created, regA.StatusCode);
        var authA = (await regA.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions))!;
        _createdUserIds.Add(authA.User.Id);

        var conflict = await clientA.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequestDto("Duplicate Alpha", emailA.ToUpperInvariant(), "StrongPass123!"));
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var conflictDoc = JsonDocument.Parse(await conflict.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.EmailAlreadyExists, conflictDoc.RootElement.GetProperty("code").GetString());

        var badReg = await clientA.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequestDto("A", "bad-email", "123"));
        Assert.Equal(HttpStatusCode.BadRequest, badReg.StatusCode);

        var regB = await clientB.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequestDto("User Beta", emailB, "StrongPass123!"));
        Assert.Equal(HttpStatusCode.Created, regB.StatusCode);
        var authB = (await regB.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions))!;
        _createdUserIds.Add(authB.User.Id);

        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authA.Token);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authB.Token);

        // Create task for User A
        var createRes = await clientA.PostAsJsonAsync(
            "/api/tasks",
            new SaveTaskRequestDto("API Integration Task", "Test full lifecycle", "Todo", "2026-12-15"));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var createdTask = (await createRes.Content.ReadFromJsonAsync<TaskItemDto>(JsonOptions))!;
        Assert.Equal($"/api/tasks/{createdTask.Id}", createRes.Headers.Location?.ToString());
        Assert.Equal("2026-12-15", createdTask.DueDate);

        // Validation failure on POST /api/tasks and malformed JSON
        var invalidTaskRes = await clientA.PostAsJsonAsync(
            "/api/tasks",
            new SaveTaskRequestDto("", "Desc", "WrongStatus", "not-a-date"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidTaskRes.StatusCode);
        using var invalidTaskDoc = JsonDocument.Parse(await invalidTaskRes.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.ValidationError, invalidTaskDoc.RootElement.GetProperty("code").GetString());
        Assert.True(invalidTaskDoc.RootElement.GetProperty("errors").TryGetProperty("title", out _));
        Assert.True(invalidTaskDoc.RootElement.GetProperty("errors").TryGetProperty("status", out _));
        Assert.True(invalidTaskDoc.RootElement.GetProperty("errors").TryGetProperty("dueDate", out _));

        using var malformedContent = new StringContent("{bad-json", Encoding.UTF8, "application/json");
        var malformedRes = await clientA.PostAsync("/api/tasks", malformedContent);
        Assert.Equal(HttpStatusCode.BadRequest, malformedRes.StatusCode);
        using var malformedDoc = JsonDocument.Parse(await malformedRes.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.ValidationError, malformedDoc.RootElement.GetProperty("code").GetString());

        // Filter tasks for User A
        var todoListRes = await clientA.GetAsync("/api/tasks?status=Todo");
        Assert.Equal(HttpStatusCode.OK, todoListRes.StatusCode);
        var todoList = (await todoListRes.Content.ReadFromJsonAsync<TaskItemDto[]>(JsonOptions))!;
        Assert.Single(todoList);

        var invalidFilterRes = await clientA.GetAsync("/api/tasks?status=Unknown");
        Assert.Equal(HttpStatusCode.BadRequest, invalidFilterRes.StatusCode);

        // Cross-user isolation: User B gets 404 NOT_FOUND on User A's task
        var getByB = await clientB.GetAsync($"/api/tasks/{createdTask.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getByB.StatusCode);
        using var notFoundDoc = JsonDocument.Parse(await getByB.Content.ReadAsStringAsync());
        Assert.Equal(ErrorCodes.NotFound, notFoundDoc.RootElement.GetProperty("code").GetString());

        var nonGuidGet = await clientA.GetAsync("/api/tasks/not-a-guid");
        Assert.Equal(HttpStatusCode.NotFound, nonGuidGet.StatusCode);

        var putByB = await clientB.PutAsJsonAsync(
            $"/api/tasks/{createdTask.Id}",
            new SaveTaskRequestDto("Hijacked", "", "Done", "2026-12-15"));
        Assert.Equal(HttpStatusCode.NotFound, putByB.StatusCode);

        var delByB = await clientB.DeleteAsync($"/api/tasks/{createdTask.Id}");
        Assert.Equal(HttpStatusCode.NotFound, delByB.StatusCode);

        // Update by owner User A -> 200 OK
        var updateRes = await clientA.PutAsJsonAsync(
            $"/api/tasks/{createdTask.Id}",
            new SaveTaskRequestDto("Updated API Task", "All checks green", "Done", "2026-12-20"));
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updatedDto = (await updateRes.Content.ReadFromJsonAsync<TaskItemDto>(JsonOptions))!;
        Assert.Equal("Done", updatedDto.Status);
        Assert.Equal("2026-12-20", updatedDto.DueDate);

        // Delete by owner User A -> 204 No Content
        var deleteRes = await clientA.DeleteAsync($"/api/tasks/{createdTask.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);
        Assert.Equal(string.Empty, await deleteRes.Content.ReadAsStringAsync());

        // Subsequent GET -> 404 Not Found
        var afterDeleteGet = await clientA.GetAsync($"/api/tasks/{createdTask.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDeleteGet.StatusCode);
    }
}
