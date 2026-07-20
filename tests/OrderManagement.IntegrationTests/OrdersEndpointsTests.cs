using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace OrderManagement.IntegrationTests;

public class OrdersEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly CustomWebApplicationFactory _factory;

    public OrdersEndpointsTests(CustomWebApplicationFactory factory) => _factory = factory;

    // Local response shapes so the tests don't depend on the API's DTOs.
    private record TokenResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc);
    private record ItemResponse(Guid Id, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
    private record OrderResponse(Guid Id, Guid CustomerId, string Status, DateTime CreatedAt, decimal TotalAmount, List<ItemResponse> Items);
    private record PagedResponse(List<OrderResponse> Items, int Page, int PageSize, int TotalCount, int TotalPages);

    private async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();

        var login = await client.PostAsJsonAsync("/auth/login",
            new { email = "dev@martech.com", password = "Senha@123" });
        login.EnsureSuccessStatusCode();

        var token = await login.Content.ReadFromJsonAsync<TokenResponse>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
        return client;
    }

    [Fact]
    public async Task GetOrders_WithoutToken_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithBadCredentials_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/auth/login",
            new { email = "dev@martech.com", password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task FullOrderLifecycle_Create_Get_Cancel_Works()
    {
        var client = await CreateAuthenticatedClientAsync();

        // Create
        var createResponse = await client.PostAsJsonAsync("/api/orders", new
        {
            customerId = Guid.NewGuid(),
            items = new[]
            {
                new { productName = "Keyboard", quantity = 2, unitPrice = 100.00m },
                new { productName = "Mouse", quantity = 1, unitPrice = 49.90m }
            }
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<OrderResponse>(Json);
        Assert.NotNull(created);
        Assert.Equal("Pending", created!.Status);
        Assert.Equal(249.90m, created.TotalAmount); // computed by the domain
        Assert.Equal(2, created.Items.Count);

        // Get by id
        var getResponse = await client.GetAsync($"/api/orders/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var fetched = await getResponse.Content.ReadFromJsonAsync<OrderResponse>(Json);
        Assert.Equal(created.Id, fetched!.Id);

        // List (paginated)
        var listResponse = await client.GetAsync("/api/orders?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResponse>(Json);
        Assert.True(page!.TotalCount >= 1);
        Assert.Contains(page.Items, o => o.Id == created.Id);

        // Cancel
        var cancelResponse = await client.PatchAsync($"/api/orders/{created.Id}/cancel", content: null);
        Assert.Equal(HttpStatusCode.NoContent, cancelResponse.StatusCode);

        // Cancelling again -> 409 Conflict (only Pending orders can be cancelled)
        var secondCancel = await client.PatchAsync($"/api/orders/{created.Id}/cancel", content: null);
        Assert.Equal(HttpStatusCode.Conflict, secondCancel.StatusCode);

        // Verify final state
        var finalGet = await client.GetFromJsonAsync<OrderResponse>($"/api/orders/{created.Id}", Json);
        Assert.Equal("Cancelled", finalGet!.Status);
    }

    [Fact]
    public async Task CreateOrder_WithNoItems_Returns400()
    {
        var client = await CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/orders", new
        {
            customerId = Guid.NewGuid(),
            items = Array.Empty<object>()
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetOrderById_Unknown_Returns404()
    {
        var client = await CreateAuthenticatedClientAsync();
        var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
