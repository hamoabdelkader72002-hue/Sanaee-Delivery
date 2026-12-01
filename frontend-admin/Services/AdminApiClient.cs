using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SanaeeAdmin.Models;

namespace SanaeeAdmin.Services;

/// <summary>
/// عميل يتحدث مع واجهة Sanaee Delivery البرمجية (REST API).
/// يعمل من جهة الخادم (Blazor Server) لذا لا حاجة إلى CORS.
/// </summary>
public class AdminApiClient
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public AdminApiClient(HttpClient http) => _http = http;

    public string? LastError { get; private set; }

    // ---------- أساسيات ----------

    private async Task<T?> GetItemAsync<T>(string url)
    {
        try
        {
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                LastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} ({url})";
                return default;
            }
            if (response.StatusCode == HttpStatusCode.NoContent) return default;
            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json) || json == "null") return default;
            LastError = null;
            return JsonSerializer.Deserialize<T>(json, Json);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return default;
        }
    }

    /// <summary>يقرأ قائمة، ويدعم المغلّف { items: [...] } أو مصفوفة مباشرة.</summary>
    private async Task<List<T>> GetListAsync<T>(string url)
    {
        try
        {
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                LastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} ({url})";
                return new List<T>();
            }
            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json) || json == "null") return new List<T>();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            LastError = null;
            if (root.ValueKind == JsonValueKind.Array)
                return root.Deserialize<List<T>>(Json) ?? new List<T>();
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                return items.Deserialize<List<T>>(Json) ?? new List<T>();
            // بعض النقاط تُغلّف النتيجة بالشكل { value: [...], Count: n }
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Array)
                return value.Deserialize<List<T>>(Json) ?? new List<T>();
            var single = root.Deserialize<T>(Json);
            return single is null ? new List<T>() : new List<T> { single };
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return new List<T>();
        }
    }

    private async Task<PagedResult<T>> GetPagedAsync<T>(string url)
    {
        var result = await GetItemAsync<PagedResult<T>>(url);
        return result ?? new PagedResult<T>();
    }

    private async Task<bool> SendAsync(HttpMethod method, string url, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
                request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");

            using var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                LastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} ({url})";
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

    /// <summary>
    /// يرسل طلبًا ويُرجع رسالة خطأ مفهومة من الـ API عند الفشل
    /// (ValidationProblemDetails / ProblemDetails / ConflictException ...).
    /// </summary>
    private async Task<(bool Ok, string? Error, string? Body)> SendWithErrorAsync(HttpMethod method, string url, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
                request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");

            using var response = await _http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                LastError = null;
                return (true, null, text);
            }

            LastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} ({url})";
            return (false, ExtractErrorMessage(text) ?? LastError, text);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return (false, ex.Message, null);
        }
    }

    /// <summary>يستخرج رسالة الخطأ من ProblemDetails أو ValidationProblemDetails (بدون الاعتماد على شكل ثابت).</summary>
    private static string? ExtractErrorMessage(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;

            // أخطاء التحقق: { errors: { "Name": ["..."] } }
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = new List<string>();
                foreach (var field in errors.EnumerateObject())
                {
                    if (field.Value.ValueKind != JsonValueKind.Array) continue;
                    foreach (var item in field.Value.EnumerateArray())
                    {
                        var message = item.GetString();
                        if (!string.IsNullOrWhiteSpace(message)) messages.Add(message);
                    }
                }
                if (messages.Count > 0) return string.Join(" ", messages);
            }

            foreach (var name in new[] { "detail", "title" })
            {
                if (root.TryGetProperty(name, out var prop) && prop.ValueKind == JsonValueKind.String)
                {
                    var message = prop.GetString();
                    if (!string.IsNullOrWhiteSpace(message)) return message;
                }
            }
        }
        catch
        {
            // نص غير JSON: نتجاهله ونعيد رسالة الحالة العامة
        }

        return null;
    }

    // ---------- الطلبات ----------

    public Task<PagedResult<OrderDto>> GetOrdersAsync(int pageNumber, int pageSize, string? search = null)
    {
        var url = $"api/Orders/admin?pageNumber={pageNumber}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&searchTerm={Uri.EscapeDataString(search)}";
        return GetPagedAsync<OrderDto>(url);
    }

    public Task<OrderDto?> GetOrderAsync(int id) => GetItemAsync<OrderDto>($"api/Orders/{id}");

    public Task<List<OfferDto>> GetOffersForOrderAsync(int orderId) => GetListAsync<OfferDto>($"api/Offers?OrderId={orderId}");

    /// <summary>محادثة الطلب (رسائل العميل والفني) — GET /api/Messages?OrderId=...</summary>
    public async Task<(List<MessageDto> Items, bool Ok)> GetOrderMessagesSafeAsync(int orderId)
        => await GetListSafeAsync<MessageDto>($"api/Messages?OrderId={orderId}");

    /// <summary>تفاصيل العرض الكاملة (تكلفة العمالة/المواد، الملاحظات، المزوّد، التقييم).</summary>
    public Task<OfferDetailsDto?> GetOfferAsync(int offerId) => GetItemAsync<OfferDetailsDto>($"api/Offers/{offerId}");

    public Task<List<OrderDto>> GetAllOrdersAsync(int cap = 500)
        => FetchAllAsync<OrderDto>((page, size) => $"api/Orders/admin?pageNumber={page}&pageSize={size}", cap);

    // ---------- المزوّدون / العملاء / الفئات ----------

    public Task<PagedResult<ProviderDto>> GetProvidersAsync(int pageNumber = 1, int pageSize = 100)
        => GetPagedAsync<ProviderDto>($"api/Providers?pageNumber={pageNumber}&pageSize={pageSize}");

    /// <summary>قائمة المزوّدين كاملة (اسم/بريد/تقييم/تخصصات/توفّر) من نقطة /api/Providers مباشرة.</summary>
    public Task<List<ProviderListItemDto>> GetProviderListAsync(int cap = 500)
        => FetchAllAsync<ProviderListItemDto>((page, size) => $"api/Providers?pageNumber={page}&pageSize={size}", cap);

    public Task<ProviderAdminDto?> GetProviderForAdminAsync(int providerId)
        => GetItemAsync<ProviderAdminDto>($"api/Providers/admin/{providerId}");

    public Task<List<ProviderStatusHistoryDto>> GetProviderStatusHistoryAsync(int providerId)
        => GetListAsync<ProviderStatusHistoryDto>($"api/ProviderStatusHistories/{providerId}");

    public Task<List<ApplicationHistoryDto>> GetProviderApplicationHistoryAsync(int providerId)
        => GetListAsync<ApplicationHistoryDto>($"api/ApplicationHistories/{providerId}");

    /// <summary>المستندات غير المقبولة (بانتظار المراجعة/مرفوضة/منتهية/تحتاج إعادة رفع).</summary>
    public Task<List<ProviderDocumentDto>> GetNotApprovedProviderDocumentsAsync(int providerId)
        => GetListAsync<ProviderDocumentDto>($"api/ProviderDocuments/notapproved/{providerId}");

    /// <summary>
    /// يجلب قائمتي مستندات المزوّد (المقبولة وغير المقبولة) مع بيان نجاح كل نداء،
    /// ويعتبر 404 على راوت appoved حالة «لا توجد مستندات مقبولة» وليس خطأً.
    /// لا يلمس LastError.
    /// </summary>
    public async Task<ProviderDocumentsSummary> GetProviderDocumentsSummaryAsync(int providerId)
    {
        var approved = await GetListSafeAsync<ProviderDocumentDto>($"api/ProviderDocuments/appoved/{providerId}");
        var notApproved = await GetListSafeAsync<ProviderDocumentDto>($"api/ProviderDocuments/notapproved/{providerId}");
        return new ProviderDocumentsSummary(approved.Items, approved.Ok, notApproved.Items, notApproved.Ok);
    }

    /// <summary>كما GetListAsync لكنه لا يعدّل LastError (آمن للتنفيذ المتوازي) ويُرجع حالة النجاح.</summary>
    private async Task<(List<T> Items, bool Ok)> GetListSafeAsync<T>(string url)
    {
        try
        {
            using var response = await _http.GetAsync(url);

            // 404 على نقطتي المستندات يعني «لا توجد عناصر» وليس خطأً
            // (راوت appoved يرمي 404 عندما لا يملك المزوّد أي مستند مقبول).
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return (new List<T>(), true);

            if (!response.IsSuccessStatusCode) return (new List<T>(), false);

            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json) || json == "null") return (new List<T>(), true);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
                return (root.Deserialize<List<T>>(Json) ?? new List<T>(), true);
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                return (items.Deserialize<List<T>>(Json) ?? new List<T>(), true);
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.Array)
                return (value.Deserialize<List<T>>(Json) ?? new List<T>(), true);
            var single = root.Deserialize<T>(Json);
            return (single is null ? new List<T>() : new List<T> { single }, true);
        }
        catch
        {
            return (new List<T>(), false);
        }
    }

    /// <summary>
    /// تفاصيل المزوّدين الكاملة (userId + المستندات...): نقطة /api/Providers ترجع المعرّفات فقط،
    /// ثم نجلب تفاصيل كل مزوّد من /api/Providers/admin/{id} على دفعات متوازية.
    /// تُستخدم فقط عند الحاجة (مثل البحث برقم الهاتف) لتفادي النداءات المتكرّرة.
    /// </summary>
    public async Task<List<ProviderAdminDto>> GetAllProvidersForAdminAsync(int cap = 300)
    {
        var brief = await FetchAllAsync<ProviderDto>((page, size) => $"api/Providers?pageNumber={page}&pageSize={size}", cap);
        var ids = brief
            .Where(p => p.ProviderId is > 0)
            .Select(p => p.ProviderId!.Value)
            .Distinct()
            .ToList();

        var result = new List<ProviderAdminDto>(ids.Count);
        const int batchSize = 8;
        for (var i = 0; i < ids.Count; i += batchSize)
        {
            var chunk = ids.Skip(i).Take(batchSize);
            var details = await Task.WhenAll(chunk.Select(id => GetProviderForAdminAsync(id)));
            result.AddRange(details.Where(d => d is not null).Select(d => d!));
        }
        return result.OrderByDescending(p => p.ProviderId).ToList();
    }

    public Task<PagedResult<UserDto>> GetCustomersAsync(int pageNumber = 1, int pageSize = 100)
        => GetPagedAsync<UserDto>($"api/Customers/admin?pageNumber={pageNumber}&pageSize={pageSize}");

    public Task<UserDto?> GetCustomerAsync(int id) => GetItemAsync<UserDto>($"api/Customers/{id}");

    public Task<List<UserDto>> GetAllCustomersAsync(int cap = 1000)
        => FetchAllAsync<UserDto>((page, size) => $"api/Customers/admin?pageNumber={page}&pageSize={size}", cap);

    public Task<List<UserPhoneDto>> GetUserPhonesAsync(int userId) => GetListAsync<UserPhoneDto>($"api/UserPhones/{userId}");

    /// <summary>يجلب أرقام الهاتف لمجموعة مستخدمين (نداء لكل مستخدم على التوازي).</summary>
    public async Task<Dictionary<int, List<UserPhoneDto>>> GetUserPhonesBatchAsync(IEnumerable<int> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, List<UserPhoneDto>>();

        var tasks = ids.Select(async id => (Id: id, Phones: await GetUserPhonesAsync(id)));
        var results = await Task.WhenAll(tasks);
        return results.ToDictionary(r => r.Id, r => r.Phones);
    }

    public Task<List<AddressDto>> GetUserAddressesAsync(int userId) => GetListAsync<AddressDto>($"api/Addresses/{userId}");

    public async Task<List<OrderDto>> GetOrdersForUserAsync(int userId)
    {
        var all = await GetAllOrdersAsync();
        return all.Where(o => o.UserId == userId).OrderByDescending(o => o.CreatedAt).ToList();
    }

    public async Task<List<OrderDto>> GetProviderOrdersAsync(int providerId)
    {
        var all = await GetAllOrdersAsync();
        return all.Where(o => o.ProviderId == providerId).OrderByDescending(o => o.CreatedAt).ToList();
    }

    // ---------- الفئات ----------

    /// <summary>قائمة الفئات كاملة (النقطة مقسّمة على صفحات، فنجمع كل الصفحات).</summary>
    public Task<List<CategoryDto>> GetCategoriesAsync(int cap = 500)
        => FetchAllAsync<CategoryDto>((page, size) => $"api/Categories?pageNumber={page}&pageSize={size}", cap);

    /// <summary>قائمة الفئات للوحة الإدارة بما فيها المحذوفة (حذف ناعم) — /api/Categories/admin.</summary>
    public Task<List<CategoryDto>> GetAdminCategoriesAsync(int cap = 500)
        => FetchAllAsync<CategoryDto>((page, size) => $"api/Categories/admin?pageNumber={page}&pageSize={size}", cap);

    /// <summary>فئة واحدة للوحة الإدارة — تتجاوز فلتر الحذف الناعم، فتُرجع المحذوفة أيضًا.</summary>
    public Task<CategoryDto?> GetAdminCategoryAsync(int categoryId)
        => GetItemAsync<CategoryDto>($"api/Categories/admin/{categoryId}");

    public Task<CategoryDto?> GetCategoryAsync(int categoryId) => GetItemAsync<CategoryDto>($"api/Categories/{categoryId}");

    /// <summary>إنشاء فئة جديدة؛ يُرجع معرّف الفئة المُنشأة.</summary>
    public async Task<(bool Ok, int Id, string? Error)> CreateCategoryAsync(string name, string? description, string? iconUrl, int? parentCategoryId)
    {
        var result = await SendWithErrorAsync(HttpMethod.Post, "api/Categories",
            new { name, description, iconUrl, parentCategoryId });

        var id = 0;
        if (result.Ok && !string.IsNullOrWhiteSpace(result.Body))
        {
            try
            {
                using var doc = JsonDocument.Parse(result.Body);
                if (doc.RootElement.TryGetProperty("id", out var prop) && prop.TryGetInt32(out var parsed))
                    id = parsed;
            }
            catch
            {
                // تجاهل: المعرّف غير متاح لكن الإنشاء نجح
            }
        }

        return (result.Ok, id, result.Error);
    }

    /// <summary>تعديل فئة (PUT /api/Categories/{id}).</summary>
    public Task<(bool Ok, string? Error)> UpdateCategoryAsync(int categoryId, string? name, string? description, string? iconUrl, int? parentCategoryId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Put, $"api/Categories/{categoryId}",
            new { name, description, iconUrl, parentCategoryId }));

    /// <summary>حذف فئة (حذف ناعم) — DELETE /api/Categories/{id}.</summary>
    public Task<(bool Ok, string? Error)> DeleteCategoryAsync(int categoryId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Delete, $"api/Categories/{categoryId}"));

    /// <summary>استعادة فئة محذوفة (حذف ناعم) — PATCH /api/Categories/{id}.</summary>
    public Task<(bool Ok, string? Error)> RestoreCategoryAsync(int categoryId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, $"api/Categories/{categoryId}"));

    public Task<(bool Ok, string? Error)> ActivateCategoryAsync(int categoryId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, $"api/Categories/activate/{categoryId}"));

    public Task<(bool Ok, string? Error)> DeactivateCategoryAsync(int categoryId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, $"api/Categories/deactivate/{categoryId}"));

    private static async Task<(bool Ok, string? Error)> WithoutBody(Task<(bool Ok, string? Error, string? Body)> task)
    {
        var result = await task;
        return (result.Ok, result.Error);
    }

    // ---------- المالية ----------

    /// <summary>كل المحافظ (بما فيها الموقوفة) — تُجمع كل الصفحات.</summary>
    public Task<List<WalletDto>> GetWalletsAsync(int cap = 500)
        => FetchAllAsync<WalletDto>((page, size) => $"api/Wallets/Admin?pageNumber={page}&pageSize={size}", cap);

    /// <summary>حركات محفظة واحدة — /api/WalletTransaction/wallet/{id}.</summary>
    public Task<List<WalletTransactionDto>> GetWalletTransactionsAsync(int walletId)
        => GetListAsync<WalletTransactionDto>($"api/WalletTransaction/wallet/{walletId}");

    /// <summary>إيداع أو خصم إداري على محفظة أي مستخدم؛ يُرجع الرصيد الجديد عند النجاح.</summary>
    public async Task<(bool Ok, decimal? Balance, string? Error)> AdjustWalletBalanceAsync(int walletId, decimal amount, bool deposit, string? note = null, int adminId = CurrentAdminId)
    {
        var result = await SendWithErrorAsync(HttpMethod.Post,
            $"api/Wallets/admin/{walletId}/{(deposit ? "deposit" : "withdraw")}",
            new { amount, adminId, note });

        decimal? balance = null;
        if (result.Ok && !string.IsNullOrWhiteSpace(result.Body))
        {
            try
            {
                using var doc = JsonDocument.Parse(result.Body);
                if (doc.RootElement.TryGetProperty("balance", out var prop) && prop.TryGetDecimal(out var parsed))
                    balance = parsed;
            }
            catch
            {
                // تجاهل: العملية نجحت لكن الرصيد غير متاح في الاستجابة
            }
        }

        return (result.Ok, balance, result.Error);
    }

    /// <summary>تجميد/إعادة تفعيل محفظة من لوحة الإدارة.</summary>
    public Task<(bool Ok, string? Error)> SetWalletStatusAsync(int walletId, bool activate, int adminId = CurrentAdminId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch,
            $"api/Wallets/admin/{walletId}/{(activate ? "activate" : "deactivate")}?adminId={adminId}"));

    /// <summary>كل المدفوعات — تُجمع كل الصفحات.</summary>
    public Task<List<PaymentDto>> GetPaymentsAsync(int cap = 500)
        => FetchAllAsync<PaymentDto>((page, size) => $"api/Payments/admin?pageNumber={page}&pageSize={size}", cap);

    /// <summary>تأكيد عملية دفع معلّقة مع رقم المرجع.</summary>
    public Task<(bool Ok, string? Error)> MarkPaymentSuccessAsync(int paymentId, string transactionReference)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, "api/Payments/success",
            new { paymentId, transactionReference }));

    /// <summary>تعليم عملية دفع كمفشلة.</summary>
    public Task<(bool Ok, string? Error)> MarkPaymentFailedAsync(int paymentId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, "api/Payments/failed", new { paymentId }));

    /// <summary>استرداد عملية دفع ناجحة.</summary>
    public Task<(bool Ok, string? Error)> RefundPaymentAsync(int paymentId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, "api/Payments/refund", new { paymentId }));

    /// <summary>حسم نزاع تحصيل نقدي: اعتماد الدفع أو رفضه.</summary>
    public Task<(bool Ok, string? Error)> ResolvePaymentDisputeAsync(
        int paymentId, bool approve, string? note, int adminId = 1)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Post,
            $"api/Payments/admin/{paymentId}/resolve-dispute",
            new { adminId, approve, note }));

    /// <summary>سجل تعديلات اتفاق الطلب.</summary>
    public Task<List<OrderAmendmentDto>> GetOrderAmendmentsAsync(int orderId)
        => GetListAsync<OrderAmendmentDto>($"api/Orders/{orderId}/amendments");

    public Task<CashPaymentCodeDto?> GetCashCodeAsync(int paymentId, int userId)
        => GetItemAsync<CashPaymentCodeDto>($"api/Payments/{paymentId}/cash-code?userId={userId}");

    public async Task<(bool Ok, CashPaymentCodeDto? Code, string? Error)> ReissueCashCodeAsync(int paymentId, int userId)
    {
        var result = await SendWithErrorAsync(HttpMethod.Post, $"api/Payments/{paymentId}/cash-code/reissue", new { userId });
        if (!result.Ok) return (false, null, result.Error);
        CashPaymentCodeDto? code = null;
        if (!string.IsNullOrWhiteSpace(result.Body))
            code = JsonSerializer.Deserialize<CashPaymentCodeDto>(result.Body, Json);
        return (true, code, null);
    }

    public Task<(bool Ok, string? Error)> ConfirmCashAsync(int paymentId, string code)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Post, $"api/Payments/{paymentId}/confirm-cash", new { code }));

    public Task<(bool Ok, string? Error)> DisputePaymentAsync(int paymentId, int userId, string? reason)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Post, $"api/Payments/{paymentId}/dispute", new { userId, reason }));

    public Task<PagedResult<PaymentComplaintDto>> GetPaymentComplaintsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        PaymentComplaintStatus? status = null,
        string? search = null)
    {
        var url = $"api/Payments/admin/complaints?pageNumber={pageNumber}&pageSize={pageSize}";
        if (status is not null) url += $"&status={status}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&searchTerm={Uri.EscapeDataString(search.Trim())}";
        return GetPagedAsync<PaymentComplaintDto>(url);
    }

    public Task<(bool Ok, string? Error)> ResolvePaymentComplaintAsync(
        int complaintId,
        string? note,
        int adminId = CurrentAdminId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Post,
            $"api/Payments/admin/complaints/{complaintId}/resolve",
            new { adminId, note }));

    public Task<FinancialReconciliationDto?> GetReconciliationAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        var url = "api/Payments/admin/reconciliation";
        var qs = new List<string>();
        if (fromDate.HasValue) qs.Add($"fromDate={Uri.EscapeDataString(fromDate.Value.ToString("O"))}");
        if (toDate.HasValue) qs.Add($"toDate={Uri.EscapeDataString(toDate.Value.ToString("O"))}");
        if (qs.Count > 0) url += "?" + string.Join("&", qs);
        return GetItemAsync<FinancialReconciliationDto>(url);
    }

    public Task<bool> RequestOrderAmendmentAsync(int orderId, decimal laborCost, decimal? materialCost, string reason, string? photos, int requestedByUserId, AmendmentRequesterRole role)
        => SendAsync(HttpMethod.Post, $"api/Orders/{orderId}/amendments", new { laborCost, materialCost, reason, photos, requestedByUserId, requestedByRole = role });

    public Task<bool> RespondOrderAmendmentAsync(int amendmentId, int responderUserId, bool approve, string? note)
        => SendAsync(HttpMethod.Post, approve ? $"api/Orders/amendments/{amendmentId}/approve" : $"api/Orders/amendments/{amendmentId}/reject", new { responderUserId, note });

    public Task<List<CancelationReasonDto>> GetCancelReasonsAsync() => GetListAsync<CancelationReasonDto>("api/CancelationReason");

    /// <summary>إنشاء سبب إلغاء؛ يُرجع معرّف السبب المُنشأ.</summary>
    public async Task<(bool Ok, int Id, string? Error)> CreateCancelReasonAsync(string text, UserType applicableTo)
    {
        var result = await SendWithErrorAsync(HttpMethod.Post, "api/CancelationReason",
            new { text, applicableTo });

        var id = 0;
        if (result.Ok && !string.IsNullOrWhiteSpace(result.Body))
        {
            try
            {
                using var doc = JsonDocument.Parse(result.Body);
                if (doc.RootElement.TryGetProperty("id", out var prop) && prop.TryGetInt32(out var parsed))
                    id = parsed;
            }
            catch
            {
                // تجاهل: المعرّف غير متاح لكن الإنشاء نجح
            }
        }

        return (result.Ok, id, result.Error);
    }

    /// <summary>تعديل سبب إلغاء — PUT /api/CancelationReason.</summary>
    public Task<(bool Ok, string? Error)> UpdateCancelReasonAsync(int reasonId, string text, UserType applicableTo)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Put, "api/CancelationReason",
            new { reasonId, text, applicableTo }));

    public Task<(bool Ok, string? Error)> ActivateCancelReasonAsync(int reasonId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, $"api/CancelationReason/Activate/{reasonId}"));

    public Task<(bool Ok, string? Error)> DeactivateCancelReasonAsync(int reasonId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, $"api/CancelationReason/Deactivate/{reasonId}"));

    // ---------- التقييمات ----------

    /// <summary>كل التقييمات (بما فيها المحذوفة حذفًا ناعمًا) — تُجمع كل الصفحات.</summary>
    public Task<List<AdminReviewDto>> GetReviewsAsync(int cap = 1000)
        => FetchAllAsync<AdminReviewDto>((page, size) => $"api/Reviewes/admin?pageNumber={page}&pageSize={size}", cap);

    /// <summary>حذف تقييم حذفًا ناعمًا.</summary>
    public Task<(bool Ok, string? Error)> DeleteReviewAsync(int reviewId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Delete, $"api/Reviewes/{reviewId}"));

    /// <summary>استعادة تقييم محذوف حذفًا ناعمًا.</summary>
    public Task<(bool Ok, string? Error)> RestoreReviewAsync(int reviewId)
        => WithoutBody(SendWithErrorAsync(HttpMethod.Patch, $"api/Reviewes/{reviewId}/restore"));

    // ---------- سجل التدقيق ----------

    /// <summary>
    /// صفحة من سجل التدقيق مع الفلاتر والإحصاءات.
    /// GET /api/AuditLogs
    /// </summary>
    public async Task<AuditLogPageDto> GetAuditLogsAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm = null,
        string? entityName = null,
        string? action = null,
        bool? isSelfAction = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var query = new List<string>
        {
            $"pageNumber={Math.Max(1, pageNumber)}",
            $"pageSize={Math.Clamp(pageSize, 1, 200)}"
        };

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query.Add($"searchTerm={Uri.EscapeDataString(searchTerm.Trim())}");

        if (!string.IsNullOrWhiteSpace(entityName))
            query.Add($"entityName={Uri.EscapeDataString(entityName)}");

        if (!string.IsNullOrWhiteSpace(action))
            query.Add($"action={Uri.EscapeDataString(action)}");

        if (isSelfAction.HasValue)
            query.Add($"isSelfAction={isSelfAction.Value.ToString().ToLowerInvariant()}");

        if (fromDate.HasValue)
            query.Add($"fromDate={fromDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");

        if (toDate.HasValue)
            query.Add($"toDate={toDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");

        var result = await GetItemAsync<AuditLogPageDto>($"api/AuditLogs?{string.Join("&", query)}");
        return result ?? new AuditLogPageDto();
    }

    // ---------- لوحة المعلومات ----------

    public async Task<DashboardData> GetDashboardAsync()
    {
        var ordersTask = GetAllOrdersAsync();
        var providersTask = GetProvidersAsync();
        var customersTask = GetCustomersAsync();
        var walletsTask = GetWalletsAsync();
        var paymentsTask = GetPaymentsAsync();

        await Task.WhenAll(ordersTask, providersTask, customersTask, walletsTask, paymentsTask);

        var orders = ordersTask.Result;
        var providers = providersTask.Result.Items;
        var customers = customersTask.Result;
        var wallets = walletsTask.Result;
        var payments = paymentsTask.Result;

        var data = new DashboardData
        {
            TotalOrders = orders.Count,
            OpenOrders = orders.Count(o => o.Status == OrderStatus.Pending),
            InProgressOrders = orders.Count(o => o.Status == OrderStatus.InProgress),
            CompletedOrders = orders.Count(o => o.Status == OrderStatus.Completed),
            CancelledOrders = orders.Count(o => o.Status == OrderStatus.Cancelled),
            TotalProviders = providersTask.Result.TotalCount > 0 ? providersTask.Result.TotalCount : providers.Count,
            OnlineProviders = providers.Count(p => p.IsAvailable == true),
            TotalCustomers = customers.TotalCount,
            WalletLiability = wallets.Sum(w => w.Balance),
            CollectedPayments = payments.Where(p => p.Status == PaymentStatus.Success).Sum(p => p.Amount),
            RecentOrders = orders.OrderByDescending(o => o.CreatedAt).Take(6).ToList()
        };

        data.OrdersByStatus = Enum.GetValues<OrderStatus>().ToDictionary(s => s, s => orders.Count(o => o.Status == s));

        data.OrdersByCategory = orders
            .Where(o => !string.IsNullOrWhiteSpace(o.Name))
            .GroupBy(o => o.Name)
            .Select(g => (Category: g.Key, Count: g.Count()))
            .OrderByDescending(x => x.Count)
            .Take(6)
            .ToList();

        return data;
    }

    // ---------- العمليات (Mutations) ----------

    public Task<bool> StartOrderAsync(int orderId) => SendAsync(HttpMethod.Patch, $"api/Orders/inprogress/{orderId}");
    public Task<bool> CompleteOrderAsync(int orderId) => SendAsync(HttpMethod.Patch, $"api/Orders/complete/{orderId}");

    public Task<bool> CancelOrderAsAdminAsync(int orderId, int reasonId, string? notes, bool issueRefund)
        => SendAsync(HttpMethod.Patch, "api/Orders/admin-cancel",
            new { orderId, reasonId, notes, issueRefund, adminId = 1 });

    public Task<bool> ActivateUserAsync(int userId) => SendAsync(HttpMethod.Patch, $"api/Users/activate?UserId={userId}");
    public Task<bool> DeactivateUserAsync(int userId) => SendAsync(HttpMethod.Patch, $"api/Users/deactivate?UserId={userId}");

    /// <summary>يبدّل توفّر المزوّد (متاح/غير متاح) عبر PATCH /api/Providers/{id}.</summary>
    public Task<bool> ToggleProviderAvailabilityAsync(int providerId) => SendAsync(HttpMethod.Patch, $"api/Providers/{providerId}");

    /// <summary>
    /// معرّف المدير الحالي. الـ API لا يطبّق مصادقة، لذا نستخدم حساب المدير المزروع (System Admin).
    /// </summary>
    public const int CurrentAdminId = 1;

    /// <summary>مراجعة مستند مزوّد: قبول/رفض عبر PATCH /api/ProviderDocuments.</summary>
    public Task<bool> ChangeDocumentStatusAsync(int documentId, DocumentStatus status, int adminId = CurrentAdminId)
        => SendAsync(HttpMethod.Patch, "api/ProviderDocuments", new { documentId, status, adminId });

    // ---------- أدوات ----------

    private async Task<List<T>> FetchAllAsync<T>(Func<int, int, string> url, int cap)
    {
        const int size = 100;
        var all = new List<T>();
        var page = 1;
        while (all.Count < cap)
        {
            var result = await GetPagedAsync<T>(url(page, size));
            all.AddRange(result.Items);
            if (!result.HasNextPage || result.Items.Count == 0) break;
            page++;
            if (page > cap / size + 1) break;
        }
        return all;
    }
}
