using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SanaeeProvider.Models;

namespace SanaeeProvider.Services;

/// <summary>
/// عميل HTTP لواجهة المزوّد. يتحدث مع Sanaee Delivery API مباشرة من الخادم
/// (Blazor Server) لذلك لا توجد حاجة إلى CORS.
/// </summary>
public class ProviderApiClient
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public ProviderApiClient(HttpClient http) => _http = http;

    public string? LastError { get; private set; }

    // ---------- الملف الشخصي ----------

    public Task<ProviderProfile?> GetProfileAsync(int providerId)
        => GetItemAsync<ProviderProfile>("api/Providers/me");

    /// <summary>بيانات العميل (مقدّم الطلب) لعرضها قبل تقديم العرض.</summary>
    public Task<CustomerInfo?> GetCustomerAsync(int userId)
        => GetItemAsync<CustomerInfo>($"api/Customers/{userId}");

    public async Task<IReadOnlyList<ProviderSummary>> GetAllProvidersAsync()
    {
        var items = await GetListAsync<ProviderSummary>("api/Providers?pageNumber=1&pageSize=100");
        return items.Where(p => !p.IsUserDeleted).ToList();
    }

    // ---------- التصنيفات ----------

    public async Task<IReadOnlyList<CategoryItem>> GetCategoriesAsync()
        => await GetListAsync<CategoryItem>("api/Categories");

    public Task<CategoryItem?> GetCategoryAsync(int categoryId)
        => GetItemAsync<CategoryItem>($"api/Categories/{categoryId}");

    /// <summary>
    /// يربط المزوّد بتصنيف جديد (بسنوات الخبرة) ويرسل معه تصريح العمل الخاص بالتصنيف.
    /// التصنيف يُضاف فورًا لكن العروض عليه تنتظر اعتماد الإدارة للتصريح.
    /// </summary>
    public async Task<int?> CreateProviderCategoryAsync(
        int providerId,
        int categoryId,
        int yearsOfExperience,
        string documentUrl)
    {
        var result = await PostItemAsync<IdResult>("api/ProviderCategories", new
        {
            providerId,
            categoryId,
            yearsOfExperience,
            documentUrl
        });
        return result?.Id;
    }

    // ---------- توثيق المزوّد ----------

    /// <summary>
    /// كل مستندات المزوّد: المرفوعة عند التسجيل وما أُضيف لاحقًا، بحالاتها.
    /// (راوت approved يرمي 404 عند عدم وجود مستندات مقبولة، لذا ندمج الراوتين.)
    /// </summary>
    public async Task<IReadOnlyList<ProviderDocumentInfo>> GetProviderDocumentsAsync(int providerId)
    {
        var approved = await GetListAsync<ProviderDocumentInfo>($"api/ProviderDocuments/approved/{providerId}");
        var others = await GetListAsync<ProviderDocumentInfo>($"api/ProviderDocuments/notapproved/{providerId}");

        return approved.Concat(others)
            .GroupBy(d => d.DocumentId)
            .Select(g => g.First())
            .OrderBy(d => d.Type)
            .ToList();
    }

    /// <summary>رفع مستند توثيق جديد من نوع لم يُرفع بعد (مع إمكانية ربطه بتصنيف).</summary>
    public async Task<int?> CreateProviderDocumentAsync(
        int providerId,
        DocumentType type,
        string documentUrl,
        int? categoryId = null)
    {
        var result = await PostItemAsync<IdResult>($"api/ProviderDocuments/{providerId}", new
        {
            type,
            documentUrl,
            categoryId
        });
        return result?.Id;
    }

    /// <summary>إعادة رفع مستند مرفوض/مطلوب إعادة رفعه، أو تحديث رابط مستند قيد المراجعة.</summary>
    public Task<bool> ReUploadProviderDocumentAsync(int providerId, int documentId, string documentUrl)
        => SendNoContentAsync(
            HttpMethod.Put,
            $"api/ProviderDocuments/reupload/{documentId}",
            new { documentUrl });

    // ---------- الطلبات ----------

    /// <summary>كل الطلبات من لوحة الإدارة (مرقّمة) لتصفيتها في واجهة المزوّد.</summary>
    public async Task<IReadOnlyList<ProviderOrder>> GetAllOrdersAsync()
    {
        const int pageSize = 100;
        var all = new List<ProviderOrder>();

        for (var page = 1; page <= 20; page++)
        {
            var items = await GetListAsync<ProviderOrder>($"api/Orders/provider?PageNumber={page}&PageSize={pageSize}");
            if (items.Count == 0) break;

            all.AddRange(items);
            if (items.Count < pageSize) break;
        }

        return all;
    }

    /// <summary>يحمّل كل الطلبات مع عروضها (حتى نستطيع معرفة عروض المزوّد الحالي).</summary>
    public async Task<IReadOnlyList<OrderWithOffers>> LoadOrdersWithOffersAsync()
    {
        var orders = await GetAllOrdersAsync();
        var result = new List<OrderWithOffers>(orders.Count);

        foreach (var order in orders)
        {
            var offers = await GetOffersAsync(order.OrderId);
            result.Add(new OrderWithOffers { Order = order, Offers = offers });
        }

        return result;
    }

    public Task<ProviderOrderDetails?> GetOrderAsync(int orderId)
        => GetItemAsync<ProviderOrderDetails>($"api/Orders/{orderId}");

    // ---------- العروض ----------

    public async Task<IReadOnlyList<OfferItem>> GetOffersAsync(int orderId)
        => await GetListAsync<OfferItem>($"api/Offers?OrderId={orderId}");

    public async Task<int?> CreateOfferAsync(CreateOfferRequest request)
    {
        var result = await PostItemAsync<CreateOfferResult>("api/Offers", request);
        return result?.Id;
    }

    public Task<bool> CancelOfferAsync(int offerId)
        => SendNoContentAsync(HttpMethod.Patch, $"api/Offers/cancel/{offerId}");

    // ---------- تنفيذ الطلب ----------

    public Task<bool> StartOrderAsync(int orderId)
        => SendNoContentAsync(HttpMethod.Patch, $"api/Orders/inprogress/{orderId}");

    public Task<bool> CompleteOrderAsync(int orderId)
        => SendNoContentAsync(HttpMethod.Patch, $"api/Orders/complete/{orderId}");

    public Task<bool> CancelOrderAsync(int orderId, int reasonId, string? notes, int actorId)
        => SendNoContentAsync(HttpMethod.Patch, "api/Orders/provider-cancel", new
        {
            orderId,
            reasonId,
            notes
        });

    public async Task<IReadOnlyList<CancelReason>> GetCancelReasonsAsync()
        => await GetListAsync<CancelReason>("api/CancelationReason/provider-reasons");

    /// <summary>كل أسباب الإلغاء (بما فيها غير المفعّلة) لاستخدامها كبديل عند عدم وجود أسباب للمزوّد.</summary>
    public async Task<IReadOnlyList<CancelReasonFull>> GetAllCancelReasonsAsync()
        => await GetListAsync<CancelReasonFull>("api/CancelationReason");

    public async Task<IReadOnlyList<PaymentInfo>> GetPaymentsForOrderAsync(int orderId)
        => await GetListAsync<PaymentInfo>($"api/Payments/order/{orderId}");

    public async Task<IReadOnlyList<OrderAmendmentInfo>> GetOrderAmendmentsAsync(int orderId)
        => await GetListAsync<OrderAmendmentInfo>($"api/Orders/{orderId}/amendments");

    public Task<bool> RespondOrderAmendmentAsync(int amendmentId, bool approve, string? note)
        => SendNoContentAsync(
            HttpMethod.Post,
            approve ? $"api/Orders/amendments/{amendmentId}/approve" : $"api/Orders/amendments/{amendmentId}/reject",
            new { note });

    // ---------- المحفظة ----------

    public Task<WalletInfo?> GetWalletAsync(int userId)
        => GetItemAsync<WalletInfo>("api/Wallets/me");

    public async Task<IReadOnlyList<WalletTransaction>> GetWalletTransactionsAsync(int walletId)
        => await GetListAsync<WalletTransaction>($"api/WalletTransaction/wallet/{walletId}");

    // ---------- المحادثة ----------

    public async Task<IReadOnlyList<MessageItem>> GetMessagesAsync(int orderId)
        => await GetListAsync<MessageItem>($"api/Messages?OrderId={orderId}&PageNumber=1&PageSize=100");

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

    // ---------- التقييمات ----------

    public async Task<IReadOnlyList<ReviewItem>> GetReviewsAsync(int revieweeId)
        => await GetListAsync<ReviewItem>($"api/Reviewes/reviewee/{revieweeId}?pageNumber=1&pageSize=50");

    // ---------- التوفر ----------

    public Task<bool> ToggleAvailabilityAsync(int providerId)
        => SendNoContentAsync(HttpMethod.Patch, $"api/Providers/{providerId}");

    // ---------- التسجيل ----------

    public async Task<bool> SendRegistrationOtpAsync(string phoneNumber)
    {
        var result = await PostItemAsync<MessageResult>(
            "api/UserPhones/send-otp",
            new { phoneNumber, purpose = "Registration" });

        return result is not null;
    }

    public async Task<int?> RegisterAsync(ProviderRegistrationRequest request)
    {
        var result = await PostItemAsync<RegisterResult>("api/auth/register/provider", request);
        return result?.Id;
    }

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

    private sealed class CreateOfferResult
    {
        public int Id { get; set; }
        public string? Message { get; set; }
    }

    private sealed class IdResult
    {
        public int Id { get; set; }
        public string? Message { get; set; }
    }
}