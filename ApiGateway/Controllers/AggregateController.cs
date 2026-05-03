using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/aggregate")]
[Authorize]
public class AggregateController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public AggregateController(IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    // Example API aggregation endpoint:
    // Client -> Gateway -> call multiple services -> return one payload
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] string? customerId)
    {
        var client = _httpClientFactory.CreateClient("gateway-aggregate");

        var orderBase = GetClusterAddress("order-cluster");
        var inventoryBase = GetClusterAddress("inventory-cluster");
        var accountingBase = GetClusterAddress("accounting-cluster");

        // Forward JWT to downstream services (zero-trust)
        var auth = Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(auth) && auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            client.DefaultRequestHeaders.Authorization = AuthenticationHeaderValue.Parse(auth);
        }

        // Forward correlation id if present
        if (Request.Headers.TryGetValue("X-Correlation-ID", out var cid) && !string.IsNullOrWhiteSpace(cid))
        {
            client.DefaultRequestHeaders.Remove("X-Correlation-ID");
            client.DefaultRequestHeaders.TryAddWithoutValidation("X-Correlation-ID", cid.ToString());
        }

        var ordersUrl = $"{orderBase}api/orders" + (!string.IsNullOrWhiteSpace(customerId) ? $"?customerId={Uri.EscapeDataString(customerId)}" : "");
        var inventoryUrl = $"{inventoryBase}api/inventory";
        var invoicesUrl = $"{accountingBase}api/invoices";

        var ordersTask = client.GetStringAsync(ordersUrl);
        var inventoryTask = client.GetStringAsync(inventoryUrl);
        var invoicesTask = client.GetStringAsync(invoicesUrl);

        await Task.WhenAll(ordersTask, inventoryTask, invoicesTask);

        return Ok(new
        {
            Orders = ordersTask.Result,
            Inventory = inventoryTask.Result,
            Invoices = invoicesTask.Result
        });
    }

    private string GetClusterAddress(string clusterId)
    {
        // ReverseProxy:Clusters:<clusterId>:Destinations:destination1:Address
        var addr = _configuration[$"ReverseProxy:Clusters:{clusterId}:Destinations:destination1:Address"];
        if (string.IsNullOrWhiteSpace(addr))
        {
            throw new InvalidOperationException($"Missing destination address for cluster '{clusterId}'.");
        }
        return addr.EndsWith("/") ? addr : $"{addr}/";
    }
}

