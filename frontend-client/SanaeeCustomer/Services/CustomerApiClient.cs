using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SanaeeCustomer.Models;

namespace SanaeeCustomer.Services;

/// <summary>
/// عميل HTTP لواجهة العميل. يتحدث مع Sanaee Delivery API مباشرة من الخادم
/// (Blazor Server) لذلك لا توجد حاجة إلى CORS.
/// </summary>
public class CustomerApiClient
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public CustomerApiClient(HttpClient http) => _http = http;

    public string? LastError { get; private set; }

    // ---------- قراءة ----------

    public Task<CustomerProfile?> GetProfileAsync(int userId)
        => GetItemAsync<CustomerProfile>($"api/Customers/{userId}");

    public async Task<IReadOnlyList<CustomerSummary>> GetCustomersAsync()
    {
        var items = await GetListAsync<CustomerSummary>("api/Customers/admin?pageNumber=1&pageSize=100");
        return items.Where(c => !c.IsDeleted).ToList();
    }

    public async Task<IReadOnlyList<CategoryItem>> GetCategoriesAsync()
        => await GetListAsync<CategoryItem>("api/Categories");

    public Task<CategoryItem?> GetCategoryAsync(int categoryId)
        => GetItemAsync<CategoryItem>($"api/Categories/{categoryId}");

    public async Task<IReadOnlyList<AddressItem>> GetAddressesAsync(int userId)
        => await GetListAsync<AddressItem>($"api/Addresses/{userId}");

    public async Task<WalletInfo?> GetWalletAsync(int userId)
    {
        var wallets = await GetListAsync<WalletInfo>("api/Wallets/Admin?pageNumber=1&pageSize=100");
        return wallets.FirstOrDefault(w => w.UserId == userId);
    }

    public async Task<IReadOnlyList<WalletTransaction>> GetWalletTransactionsAsync(int walletId)
        => await GetListAsync<WalletTransaction>($"api/WalletTransaction/wallet/{walletId}");

    public async Task<IReadOnlyList<CustomerOrder>> GetOrdersAsync(
        int userId,
        string? search = null,
        OrderStatus? status = null)
    {
        // خيار "الكل": الباك اند يعيد المفتوحة فقط عند غياب الحالة،
        // لذلك نجمع أيضاً الملغية والمكتملة حتى تظهر جميع الطلبات.
        if (status is not null)
            return await GetListAsync<CustomerOrder>(BuildOrdersUrl(userId, search, status));

        var active = await GetListAsync<CustomerOrder>(BuildOrdersUrl(userId, search, null));
        var cancelled = await GetListAsync<CustomerOrder>(BuildOrdersUrl(userId, search, OrderStatus.Cancelled));
        var completed = await GetListAsync<CustomerOrder>(BuildOrdersUrl(userId, search, OrderStatus.Completed));

        return active
            .Concat(cancelled)
            .Concat(completed)
            .GroupBy(order => order.OrderId)
            .Select(group => group.First())
            .OrderByDescending(order => order.CreatedAt)
            .ToList();
    }

    private static string BuildOrdersUrl(int userId, string? search, OrderStatus? status)
    {
        var url = $"api/Orders/customer/{userId}";
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(search)) qs.Add($"searchTerm={Uri.EscapeDataString(search.Trim())}");
        if (status is not null) qs.Add($"status={Uri.EscapeDataString(status.Value.ToString())}");
        if (qs.Count > 0) url += "?" + string.Join("&", qs);
        return url;
    }

    public Task<CustomerOrderDetails?> GetOrderAsync(int orderId)
        => GetItemAsync<CustomerOrderDetails>($"api/Orders/{orderId}");

    public async Task<IReadOnlyList<OfferItem>> GetOffersAsync(int orderId)
        => await GetListAsync<OfferItem>($"api/Offers?OrderId={orderId}");

    public async Task<IReadOnlyList<CancelReason>> GetCancelReasonsAsync()
        => await GetListAsync<CancelReason>("api/CancelationReason/customer-reasons");

    public async Task<IReadOnlyList<MessageItem>> GetMessagesAsync(int orderId)
        => await GetListAsync<MessageItem>($"api/Messages?OrderId={orderId}&PageNumber=1&PageSize=100");

    public Task<ProviderAdminInfo?> GetProviderAsync(int providerId)
        => GetItemAsync<ProviderAdminInfo>($"api/Providers/admin/{providerId}");

    // ---------- إنشاء وتحديث ----------

    public async Task<int?> CreateOrderAsync(int userId, CreateOrderRequest request)
    {
        var result = await PostItemAsync<CreateOrderResult>($"api/Orders/{userId}", request);
        return result?.OrderId;
    }

    public async Task<int?> CreateAddressAsync(CreateAddressRequest request)
    {
        var result = await PostItemAsync<CreateAddressResult>("api/Addresses", request);
        return result?.Id;
    }

    public async Task<bool> AcceptOfferAsync(int offerId)
        => await SendNoContentAsync(HttpMethod.Patch, $"api/Offers/accept/{offerId}");

    public async Task<bool> RejectOfferAsync(int offerId)
        => await SendNoContentAsync(HttpMethod.Patch, $"api/Offers/reject/{offerId}");

    public async Task<bool> CancelOrderAsync(int orderId, int reasonId, string? notes, int userId)
        => await SendNoContentAsync(HttpMethod.Patch, "api/Orders/customer-cancel", new
        {
            orderId,
            reasonId,
            notes,
            actorId = userId,
            actorRole = "Customer"
        });

    public async Task<int?> CreatePaymentAsync(CreatePaymentRequest request)
    {
        var result = await PostItemAsync<PaymentCreateResult>("api/Payments", request);
        return result?.Id;
    }

    public Task<CashPaymentCode?> GetCashCodeAsync(int paymentId, int userId)
        => GetItemAsync<CashPaymentCode>($"api/Payments/{paymentId}/cash-code?userId={userId}");

    public Task<bool> ConfirmCashAsync(int paymentId, string code)
        => SendNoContentAsync(HttpMethod.Post, $"api/Payments/{paymentId}/confirm-cash", new { code });

    public async Task<IReadOnlyList<PaymentInfo>> GetPaymentsForOrderAsync(int orderId)
    {
        var payments = await GetListAsync<PaymentInfo>("api/Payments/admin?PageNumber=1&PageSize=100");
        return payments.Where(p => p.OrderId == orderId).ToList();
    }

    public async Task<IReadOnlyList<OrderAmendmentInfo>> GetOrderAmendmentsAsync(int orderId)
        => await GetListAsync<OrderAmendmentInfo>($"api/Orders/{orderId}/amendments");

    public Task<bool> RequestAmendmentAsync(int orderId, decimal laborCost, decimal? materialCost, string reason, int requestedByUserId)
        => SendNoContentAsync(HttpMethod.Post, $"api/Orders/{orderId}/amendments", new
        {
            laborCost,
            materialCost,
            reason,
            photos = (string?)null,
            requestedByUserId,
            requestedByRole = "Customer"
        });

    public Task<bool> DisputePaymentAsync(int paymentId, int userId, string reason)
        => SendNoContentAsync(HttpMethod.Post, $"api/Payments/{paymentId}/dispute", new { userId, reason });

    public Task<bool> CreateComplaintAsync(int paymentId, int userId, string reason)
        => SendNoContentAsync(HttpMethod.Post, $"api/Payments/{paymentId}/complaints", new { userId, reason });

    public Task<bool> SendTextAsync(int orderId, int senderId, int recipientId, string content)
        => SendNoContentAsync(HttpMethod.Post, "api/Messages/text", new
        {
            senderId,
            dto = new { recipientId, orderId, content }
        });

    /// <summary>يعلّم رسائل الطرف الآخر في الطلب كمقروءة.</summary>
    public Task<bool> MarkMessagesReadAsync(int orderId, int otherPartyUserId)
        => SendNoContentAsync(HttpMethod.Patch, "api/Messages", new
        {
            senderId = otherPartyUserId,
            orderId
        });

    public Task<bool> SendMediaAsync(int orderId, int senderId, int recipientId, MessageType type, string attachmentUrl, string? caption = null)
        => SendNoContentAsync(HttpMethod.Post, "api/Messages/media", new
        {
            senderId,
            dto = new { recipientId, orderId, type, attachmentUrl, content = caption }
        });

    public Task<bool> SendVoiceAsync(int orderId, int senderId, int recipientId, string attachmentUrl, int durationInSeconds)
        => SendNoContentAsync(HttpMethod.Post, "api/Messages/voice", new
        {
            senderId,
            dto = new { recipientId, orderId, attachmentUrl, durationInSeconds }
        });

    public Task<bool> CreateReviewAsync(int reviewerId, int orderId, int revieweeId, int rating, string? comment)
        => SendNoContentAsync(HttpMethod.Post, "api/Reviews", new
        {
            reviewerId,
            dto = new { rating, comment, revieweeId, orderId }
        });

    // ---------- HTTP helpers ----------

    private async Task<List<T>> GetListAsync<T>(string url)
    {
        try
        {
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                LastError = await ReadErrorAsync(response);
                return new List<T>();
            }

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json) || json == "null") { LastError = null; return new List<T>(); }

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            LastError = null;

            if (root.ValueKind == JsonValueKind.Array)
                return root.Deserialize<List<T>>(Json) ?? new List<T>();

            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                    return items.Deserialize<List<T>>(Json) ?? new List<T>();
                if (root.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Array)
                    return value.Deserialize<List<T>>(Json) ?? new List<T>();

                var single = root.Deserialize<T>(Json);
                return single is null ? new List<T>() : new List<T> { single };
            }

            return new List<T>();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return new List<T>();
        }
    }

    private async Task<T?> GetItemAsync<T>(string url) where T : class
    {
        try
        {
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                LastError = await ReadErrorAsync(response);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json) || json == "null") { LastError = null; return null; }

            LastError = null;
            return JsonSerializer.Deserialize<T>(json, Json);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
    }

    private async Task<T?> PostItemAsync<T>(string url, object body) where T : class
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json")
            };

            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                LastError = await ReadErrorAsync(response);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            LastError = null;
            return string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<T>(json, Json);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
    }

    private async Task<bool> SendNoContentAsync(HttpMethod method, string url, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
                request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");

            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                LastError = await ReadErrorAsync(response);
                return false;
            }

            LastError = null;
            return true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        var fallback = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
        try
        {
            var body = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(body)) return fallback;

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                return message.GetString() ?? fallback;

            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                return detail.GetString() ?? fallback;

            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                return title.GetString() ?? fallback;

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    if (field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() > 0)
                        return field.Value[0].GetString() ?? fallback;
                }
            }

            return response.StatusCode == HttpStatusCode.Unauthorized
                ? "الجلسة غير صالحة. أعد المحاولة."
                : fallback;
        }
        catch
        {
            return fallback;
        }
    }

    private sealed class CreateOrderResult
    {
        public int OrderId { get; set; }
        public string? Message { get; set; }
    }

    private sealed class CreateAddressResult
    {
        public int Id { get; set; }
        public string? Message { get; set; }
    }
}
