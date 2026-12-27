using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Sanaee.Delivery.UnitTests.Contract;

/// <summary>
/// اختبارات عقد API عبر HTTP حقيقي: المسارات، شكل الاستجابة،
/// ProblemDetails، الأكواد الثابتة، وصحة فحص الحياة.
/// </summary>
public sealed class ApiContractTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly HttpClient _authClient;

    public ApiContractTests(ApiWebApplicationFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        _authClient = factory.CreateAuthenticatedClient(userId: 1, role: "Admin");
    }

    [Fact]
    public async Task GetCategories_ReturnsPagedJsonContract()
    {
        var response = await _client.GetAsync("/api/Categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.True(root.TryGetProperty("items", out var items));
        Assert.Equal(JsonValueKind.Array, items.ValueKind);
        Assert.True(root.TryGetProperty("pageNumber", out _));
        Assert.True(root.TryGetProperty("pageSize", out _));
        Assert.True(root.TryGetProperty("totalCount", out _));
    }

    [Fact]
    public async Task GetOrder_WithInvalidId_ReturnsValidationProblemWithStableCode()
    {
        var response = await _authClient.GetAsync("/api/Orders/0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.Equal("VALIDATION_FAILED", GetCode(root));
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("title").GetString()));
    }

    [Fact]
    public async Task GetOrder_WhenMissing_ReturnsNotFoundProblemWithStableCode()
    {
        var response = await _authClient.GetAsync("/api/Orders/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        Assert.Equal(404, root.GetProperty("status").GetInt32());
        Assert.Equal("NOT_FOUND", GetCode(root));
        Assert.Equal("المورد المطلوب غير موجود.", root.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task LiveHealthCheck_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ErrorResponses_IncludeCorrelationId()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/Orders/999999");

        request.Headers.Add("X-Correlation-ID", "contract-test-correlation");

        var response = await _authClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "contract-test-correlation",
            response.Headers.GetValues("X-Correlation-ID").Single());

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("contract-test-correlation", GetCorrelationId(document.RootElement));
    }

    private static string? GetCode(JsonElement root)
        => root.TryGetProperty("code", out var code)
            ? code.GetString()
            : root.TryGetProperty("extensions", out var extensions) &&
              extensions.TryGetProperty("code", out var nestedCode)
                ? nestedCode.GetString()
                : null;

    private static string? GetCorrelationId(JsonElement root)
        => root.TryGetProperty("correlationId", out var correlationId)
            ? correlationId.GetString()
            : root.TryGetProperty("extensions", out var extensions) &&
              extensions.TryGetProperty("correlationId", out var nestedCorrelationId)
                ? nestedCorrelationId.GetString()
                : null;
}
