using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SanaeeUI.Client.Models;
using SanaeeUI.Client.Services.Api;

namespace SanaeeUI.Client.Services;

// Live implementation talking to the real Sanaee-Delivery API.
//
// The API responses are camelCase with string enums. Most list endpoints return a
// PagedResult envelope ({ items: [...] }); a few return a bare array; several are
// per-entity only (e.g. offers/messages require an OrderId), so those are aggregated
// by iterating known parent ids. If the API is unreachable or returns an error the
// call fails gracefully and the UI surfaces LastError.
public class SanaeeApiClient : ISanaeeDataService
{
    private readonly HttpClient _http;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private const int PageSizeAll = 100; // API caps PageSize at 100 per request
    private const int AggregateCap = 20;  // bound N+1 aggregation for per-entity endpoints

    public SanaeeApiClient(HttpClient http) => _http = http;

    public DataMode Mode => DataMode.Live;
    public string? LastError { get; private set; }

    // ---- low-level helpers -------------------------------------------------

    // GET that tolerates a bare array, a PagedResult envelope, or a single object.
    private async Task<List<TApi>> GetRawListAsync<TApi>(string url)
    {
        try
        {
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                LastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} ({url})";
                return new List<TApi>();
            }
            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json) || json == "null") return new List<TApi>();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            switch (root.ValueKind)
            {
                case JsonValueKind.Array:
                    return root.Deserialize<List<TApi>>(Json) ?? new List<TApi>();
                case JsonValueKind.Object:
                    if (root.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                        return items.Deserialize<List<TApi>>(Json) ?? new List<TApi>();
                    var single = root.Deserialize<TApi>(Json);
                    return single is null ? new List<TApi>() : new List<TApi> { single };
                default:
                    return new List<TApi>();
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return new List<TApi>();
        }
    }

    private async Task<TApi?> GetRawItemAsync<TApi>(string url) where TApi : class
    {
        try
        {
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                LastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} ({url})";
                return null;
            }
            if (response.StatusCode == HttpStatusCode.NoContent) return null;
            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json) || json == "null") return null;
            return JsonSerializer.Deserialize<TApi>(json, Json);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
    }

    // Fetch a list for many parent ids in parallel and flatten the results.
    private async Task<List<TApi>> GetForParentsAsync<TApi>(IEnumerable<int> parentIds, Func<int, string> url)
    {
        var tasks = parentIds.Select(id => GetRawListAsync<TApi>(url(id)));
        var results = await Task.WhenAll(tasks);
        return results.SelectMany(r => r).ToList();
    }

    // Same, but the mapping for each item also receives the parent id (for DTOs
    // that omit it, e.g. messages).
    private async Task<List<TModel>> GetForParentsAsync<TApi, TModel>(
        IEnumerable<int> parentIds, Func<int, string> url, Func<int, TApi, TModel> map)
    {
        var tasks = parentIds.Select(async id =>
        {
            var dtos = await GetRawListAsync<TApi>(url(id));
            return dtos.Select(d => map(id, d)).ToList();
        });
        var results = await Task.WhenAll(tasks);
        return results.SelectMany(r => r).ToList();
    }

    private async Task<bool> SendAsync(HttpMethod method, string url, object? body)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
            {
                request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
            }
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

    private static string Name(string first, string last) => $"{first} {last}".Trim();
    private static string Address(string title, string region, string city) =>
        string.Join(", ", new[] { title, region, city }.Where(s => !string.IsNullOrWhiteSpace(s)));

    // ---- mappers (API DTO -> UI model) -------------------------------------

    private static OrderListItem MapOrder(GetAllOrdersDto d) => new()
    {
        Id = d.OrderId,
        UserId = d.UserId,
        CategoryId = d.CategoryId,
        AddressId = d.AddressId,
        Status = d.Status,
        Category = d.Name,
        Customer = Name(d.FirstName, d.LastName),
        Address = Address(d.Title, d.Region, d.City),
        AcceptedOfferId = d.AcceptedOfferId,
        ProviderId = d.ProviderId,
        AgreedAmount = d.AgreedAmount,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt,
        IsClientReviewed = d.IsClientReviewed,
        IsProviderReviewed = d.IsProviderReviewed
    };

    private static OrderListItem MapOrderDetail(GetOrderDto d) => new()
    {
        Id = d.OrderId,
        Status = d.Status,
        Category = d.Name,
        Customer = Name(d.FirstName, d.LastName),
        Address = Address(d.Title, d.Region, d.City),
        AcceptedOfferId = d.AcceptedOfferId,
        ProviderId = d.ProviderId,
        AgreedAmount = d.AgreedAmount,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt,
        IsClientReviewed = d.IsClientReviewed,
        IsProviderReviewed = d.IsProviderReviewed,
        VisitingTime = d.VisitingTime,
        ProblemDescription = d.ProblemDescription ?? string.Empty
    };

    private static OfferListItem MapOffer(GetAllOffersForOrderDto d) => new()
    {
        Id = d.OfferId,
        OrderId = d.OrderId,
        ProviderId = d.ProviderId,
        Provider = Name(d.FirstName, d.LastName),
        LaborCost = d.LaborCost,
        MaterialCost = d.MaterialCost,
        ArrivalTime = d.ArrivalTime,
        Status = d.Status,
        ExpiresAt = d.ExpiresAt,
        CreatedAt = d.CreatedAt
    };

    private static ProviderListItem MapProvider(ProviderDto d) => new()
    {
        Id = d.ProviderId ?? 0,
        Name = Name(d.FirstName, d.LastName),
        NationalNumber = d.NationalNumber ?? string.Empty,
        IsAvailable = d.IsAvailable ?? false
    };

    private static CustomerListItem MapCustomer(UserDto d) => new()
    {
        Id = d.UserId,
        Name = Name(d.FirstName, d.LastName),
        Email = d.Email,
        AverageRating = d.AverageRating,
        IsActive = !d.IsDeleted,
        CreatedAt = d.CreatedAt
    };

    private static CategoryListItem MapCategory(GetCategoryDto d) => new()
    {
        Id = d.CategoryId,
        Name = d.Name,
        Description = d.Description,
        IconUrl = d.IconUrl,
        IsActive = d.IsActive,
        ParentCategoryId = d.ParentCategoryId
    };

    private static CancelReasonListItem MapCancelReason(CancelationReason d) => new()
    {
        Id = d.ReasonId,
        Text = d.Text,
        ApplicableTo = d.ApplicableTo,
        IsActive = d.IsActive
    };

    private static ProviderDocumentListItem MapDocument(GetDocumentDto d) => new()
    {
        Id = d.DocumentId,
        Provider = Name(d.FirstName, d.LastName),
        Type = d.Type,
        Status = d.Status,
        DocumentUrl = d.DocumentUrl,
        ChangedBy = d.ChangedBy.ToString()
    };

    private static WalletListItem MapWallet(WalletDto d) => new()
    {
        Id = d.WalletId,
        UserId = d.UserId,
        User = Name(d.FirstName, d.LastName),
        Email = d.Email,
        Balance = d.Balance,
        IsActive = d.IsActive,
        TransactionCount = d.TransactionCount,
        CreatedAt = d.CreatedAt
    };

    private static WalletTransactionListItem MapTransaction(GetWalletTransactionDto d) => new()
    {
        Id = d.TransactionId,
        WalletId = d.WalletId,
        Amount = d.Amount,
        Type = d.Type,
        Description = d.Description,
        CreatedAt = d.CreatedAt,
        OrderId = d.OrderId
    };

    private static PaymentListItem MapPayment(GetPaymentDto d) => new()
    {
        Id = d.PaymentId,
        UserId = d.UserId,
        User = Name(d.FirstName, d.LastName),
        Amount = d.Amount,
        Method = d.Method,
        Status = d.Status,
        Type = d.Type,
        TransactionReference = d.TransactionReference,
        CreatedAt = d.CreatedAt,
        PaidAt = d.PaidAt,
        OrderId = d.OrderId,
        CashOtpExpiresAt = d.CashOtpExpiresAt,
        CashOtpAttempts = d.CashOtpAttempts,
        SettledAt = d.SettledAt,
        ExternalPaymentId = d.ExternalPaymentId,
        ExternalRefundId = d.ExternalRefundId,
        RefundedAt = d.RefundedAt,
        DisputedAt = d.DisputedAt,
        DisputeReason = d.DisputeReason,
        ResolvedAt = d.ResolvedAt,
        ResolutionNote = d.ResolutionNote
    };

    private static ReviewListItem MapReview(AdminReviewDto d) => new()
    {
        Id = d.ReviewId,
        ReviewerId = d.ReviewerId,
        Reviewer = Name(d.ReviewerFirstName, d.ReviewerLastName),
        ReviewerType = d.ReviewerType,
        RevieweeId = d.RevieweeId,
        Reviewee = Name(d.RevieweeFirstName, d.RevieweeLastName),
        RevieweeType = d.RevieweeType,
        Rating = d.Rating,
        Comment = d.Comment,
        CreatedAt = d.CreatedAt,
        UpdatedAt = d.UpdatedAt,
        IsEdited = d.IsEdited,
        IsDeleted = d.IsDeleted,
        DeletedAt = d.DeletedAt,
        OrderId = d.OrderId,
        ProviderId = d.ProviderId,
        Direction = d.Direction
    };

    private static AddressListItem MapAddress(AddressDto d) => new()
    {
        Id = d.AddressId,
        UserId = d.UserId,
        Title = d.Title,
        City = d.City,
        Region = d.Region,
        Street = d.Street,
        BuildingNumber = d.BuildingNumber,
        ApartmentNumber = d.ApartmentNumber,
        IsDefault = d.IsDefault,
        Latitude = d.Latitude,
        Longitude = d.Longitude
    };

    private static OrderStatusHistoryListItem MapHistory(GetHistoryDto d) => new()
    {
        Id = d.HistoryId,
        OrderId = d.OrderId,
        Status = d.Status,
        Notes = d.Notes,
        CreatedAt = d.CreatedAt,
        By = Name(d.FirstName, d.LastName),
        Reason = d.Text
    };

    private static AuditLogListItem MapAuditLog(AuditLogDto d) => new()
    {
        Id = d.LogId,
        EntityName = d.EntityName,
        EntityId = d.EntityId,
        Action = d.Action,
        Reason = d.Reason,
        CreatedDate = d.CreatedDate,
        PerformedById = d.PerformedById,
        PerformedBy = Name(d.PerformedByFirstName ?? string.Empty, d.PerformedByLastName ?? string.Empty),
        PerformedByEmail = d.PerformedByEmail,
        PerformedByType = d.PerformedByType,
        PerformedByIsActive = d.PerformedByIsActive,
        PerformedByIsDeleted = d.PerformedByIsDeleted,
        IsSelfAction = d.IsSelfAction,
        IpAddress = d.IpAddress,
        UserAgent = d.UserAgent
    };

    private static OrderAmendmentListItem MapAmendment(OrderAmendmentDto d) => new()
    {
        AmendmentId = d.AmendmentId,
        OrderId = d.OrderId,
        OldAmount = d.OldAmount,
        NewAmount = d.NewAmount,
        LaborCost = d.LaborCost,
        MaterialCost = d.MaterialCost,
        Reason = d.Reason,
        Photos = d.Photos,
        Status = d.Status,
        RequestedByRole = d.RequestedByRole,
        RequestedByUserId = d.RequestedByUserId,
        RequestedByName = d.RequestedByName,
        CreatedAt = d.CreatedAt,
        RespondedAt = d.RespondedAt,
        RespondedByUserId = d.RespondedByUserId,
        ResponseNote = d.ResponseNote
    };

    private static CashPaymentCode MapCashCode(CashPaymentCodeDto d) => new()
    {
        PaymentId = d.PaymentId,
        Code = d.Code,
        ExpiresAt = d.ExpiresAt
    };

    private static FinancialReconciliation MapReconciliation(FinancialReconciliationDto d) => new()
    {
        GeneratedAt = d.GeneratedAt,
        FromDate = d.FromDate,
        ToDate = d.ToDate,
        TotalPayments = d.TotalPayments,
        TotalPaymentAmount = d.TotalPaymentAmount,
        PendingPayments = d.PendingPayments,
        PendingPaymentAmount = d.PendingPaymentAmount,
        SuccessfulPayments = d.SuccessfulPayments,
        SuccessfulPaymentAmount = d.SuccessfulPaymentAmount,
        FailedPayments = d.FailedPayments,
        FailedPaymentAmount = d.FailedPaymentAmount,
        RefundedPayments = d.RefundedPayments,
        RefundedPaymentAmount = d.RefundedPaymentAmount,
        DisputedPayments = d.DisputedPayments,
        DisputedPaymentAmount = d.DisputedPaymentAmount,
        SettledPayments = d.SettledPayments,
        SettledPaymentAmount = d.SettledPaymentAmount,
        UnsettledSuccessfulPayments = d.UnsettledSuccessfulPayments,
        UnsettledSuccessfulPaymentAmount = d.UnsettledSuccessfulPaymentAmount,
        TotalProviderSettlements = d.TotalProviderSettlements,
        CashCollectedByProvider = d.CashCollectedByProvider,
        TotalPlatformCommission = d.TotalPlatformCommission,
        WalletTopUpAmount = d.WalletTopUpAmount,
        WalletWithdrawalAmount = d.WalletWithdrawalAmount,
        TotalWalletDeposits = d.TotalWalletDeposits,
        TotalWalletWithdrawals = d.TotalWalletWithdrawals,
        TotalRefunds = d.TotalRefunds,
        TotalCommission = d.TotalCommission,
        ProviderSettlements = d.ProviderSettlements
    };

    // ---- reads -------------------------------------------------------------

    public async Task<IReadOnlyList<OrderListItem>> GetOrdersAsync()
    {
        var dtos = await GetRawListAsync<GetAllOrdersDto>($"api/Orders/admin?pageNumber=1&pageSize={PageSizeAll}");
        return dtos.Select(MapOrder).ToList();
    }

    public async Task<OrderListItem?> GetOrderAsync(int id)
    {
        var dto = await GetRawItemAsync<GetOrderDto>($"api/Orders/{id}");
        return dto is null ? null : MapOrderDetail(dto);
    }

    public async Task<IReadOnlyList<OfferListItem>> GetOffersAsync()
    {
        // Offers are only exposed per order.
        var orderIds = (await GetOrdersAsync()).Select(o => o.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        var dtos = await GetForParentsAsync<GetAllOffersForOrderDto>(orderIds, id => $"api/Offers?OrderId={id}");
        return dtos.Select(MapOffer).ToList();
    }

    public async Task<IReadOnlyList<ProviderListItem>> GetProvidersAsync()
    {
        var baseList = await GetRawListAsync<ProviderDto>($"api/Providers?pageNumber=1&pageSize={PageSizeAll}");
        var ids = baseList.Where(p => p.ProviderId.HasValue).Select(p => p.ProviderId!.Value).Take(AggregateCap).ToList();
        var admins = await GetForParentsAsync<GetProviderForAdminDto>(ids, id => $"api/Providers/admin/{id}");
        var byId = admins.Where(a => a.ProviderId != 0).GroupBy(a => a.ProviderId).ToDictionary(g => g.Key, g => g.First());

        var list = new List<ProviderListItem>();
        foreach (var p in baseList)
        {
            var item = MapProvider(p);
            if (p.ProviderId.HasValue && byId.TryGetValue(p.ProviderId.Value, out var admin))
            {
                item.UserId = admin.UserId;
                item.AverageRating = admin.AverageRating;
                item.TotalReviewCount = admin.TotalReviewCount ?? 0;
                item.CategoriesCount = admin.Categories?.Count ?? 0;
            }
            list.Add(item);
        }
        return list;
    }

    public async Task<IReadOnlyList<CustomerListItem>> GetCustomersAsync()
    {
        var dtos = await GetRawListAsync<UserDto>($"api/Customers/admin?pageNumber=1&pageSize={PageSizeAll}");
        return dtos.Select(MapCustomer).ToList();
    }

    public async Task<IReadOnlyList<CategoryListItem>> GetCategoriesAsync()
    {
        var dtos = await GetRawListAsync<GetCategoryDto>("api/Categories");
        return dtos.Select(MapCategory).ToList();
    }

    public async Task<IReadOnlyList<CancelReasonListItem>> GetCancelReasonsAsync()
    {
        var dtos = await GetRawListAsync<CancelationReason>("api/CancelationReason");
        return dtos.Select(MapCancelReason).ToList();
    }

    public async Task<IReadOnlyList<ProviderDocumentListItem>> GetDocumentsAsync()
    {
        // Documents are only exposed per provider.
        var providerIds = (await GetProvidersAsync()).Select(p => p.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        var approved = await GetForParentsAsync<GetDocumentDto>(providerIds, id => $"api/ProviderDocuments/approved/{id}");
        var notApproved = await GetForParentsAsync<GetDocumentDto>(providerIds, id => $"api/ProviderDocuments/notapproved/{id}");
        return approved.Concat(notApproved).Select(MapDocument).ToList();
    }

    public async Task<IReadOnlyList<WalletListItem>> GetWalletsAsync()
    {
        var dtos = await GetRawListAsync<WalletDto>($"api/Wallets/Admin?pageNumber=1&pageSize={PageSizeAll}");
        return dtos.Select(MapWallet).ToList();
    }

    public async Task<IReadOnlyList<WalletTransactionListItem>> GetTransactionsAsync()
    {
        var dtos = await GetRawListAsync<GetWalletTransactionDto>($"api/WalletTransaction/admin?pageNumber=1&pageSize={PageSizeAll}");
        return dtos.Select(MapTransaction).ToList();
    }

    public async Task<IReadOnlyList<PaymentListItem>> GetPaymentsAsync()
    {
        var dtos = await GetRawListAsync<GetPaymentDto>($"api/Payments/admin?pageNumber=1&pageSize={PageSizeAll}");
        return dtos.Select(MapPayment).ToList();
    }

    public async Task<IReadOnlyList<ReviewListItem>> GetReviewsAsync()
    {
        var dtos = await GetRawListAsync<AdminReviewDto>($"api/Reviewes/admin?pageNumber=1&pageSize={PageSizeAll}");
        return dtos.Select(MapReview).ToList();
    }

    public async Task<IReadOnlyList<AddressListItem>> GetAddressesAsync()
    {
        var customerIds = (await GetCustomersAsync()).Select(c => c.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        var dtos = await GetForParentsAsync<AddressDto>(customerIds, id => $"api/Addresses/{id}");
        return dtos.Select(MapAddress).ToList();
    }

    public async Task<IReadOnlyList<MessageListItem>> GetMessagesAsync()
    {
        var orderIds = (await GetOrdersAsync()).Select(o => o.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        return await GetForParentsAsync<GetMessageDto, MessageListItem>(orderIds, id => $"api/Messages?OrderId={id}",
            (orderId, d) => new MessageListItem
            {
                OrderId = orderId,
                Sender = d.SenderId.ToString(),
                Recipient = d.RecipientId.ToString(),
                Content = d.Content,
                Type = d.Type,
                SentAt = d.SentAt,
                ReadAt = d.ReadAt,
                IsSystemMessage = d.IsSystemMessage
            });
    }

    public async Task<IReadOnlyList<PhoneListItem>> GetPhonesAsync()
    {
        var customerIds = (await GetCustomersAsync()).Select(c => c.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        var dtos = await GetForParentsAsync<GetUserPhonesDto>(customerIds, id => $"api/UserPhones/{id}");
        return dtos.Select(d => new PhoneListItem { Id = d.PhoneId, PhoneNumber = d.PhoneNumber ?? string.Empty }).ToList();
    }

    public async Task<IReadOnlyList<ProviderCategoryListItem>> GetProviderCategoriesAsync()
    {
        // Exposed through each provider's admin detail (Categories).
        var providerIds = (await GetProvidersAsync()).Select(p => p.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        var admins = await GetForParentsAsync<GetProviderForAdminDto>(providerIds, id => $"api/Providers/admin/{id}");
        var list = new List<ProviderCategoryListItem>();
        foreach (var a in admins)
        {
            foreach (var c in a.Categories ?? new List<CategoryDtoHelper>())
            {
                list.Add(new ProviderCategoryListItem
                {
                    Id = c.ProviderCategoryId,
                    Provider = Name(a.FirstName, a.LastName),
                    Category = c.Name,
                    YearsOfExperience = c.YearsOfExperience
                });
            }
        }
        return list;
    }

    public async Task<IReadOnlyList<ApplicationHistoryListItem>> GetApplicationHistoriesAsync()
    {
        var providerIds = (await GetProvidersAsync()).Select(p => p.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        var dtos = await GetForParentsAsync<GetApplicationHistoriesDto>(providerIds, id => $"api/ApplicationHistories/{id}");
        return dtos.Select(d => new ApplicationHistoryListItem
        {
            Id = d.HistoryId,
            Provider = Name(d.FirstName, d.LastName),
            Status = d.Status,
            Notes = d.Notes,
            ChangedAt = d.ChangedAt,
            ChangedBy = d.ChangedBy.ToString()
        }).ToList();
    }

    public async Task<IReadOnlyList<ProviderStatusHistoryListItem>> GetProviderStatusHistoriesAsync()
    {
        var providerIds = (await GetProvidersAsync()).Select(p => p.Id).Where(id => id != 0).Take(AggregateCap).ToList();
        var dtos = await GetForParentsAsync<GetProviderStatusHistoriesDto>(providerIds, id => $"api/ProviderStatusHistories/{id}");
        return dtos.Select(d => new ProviderStatusHistoryListItem
        {
            Id = d.HistoryId,
            Provider = Name(d.FirstName, d.LastName),
            Status = d.Status,
            Notes = d.Notes,
            ChangedAt = d.ChangedAt,
            ChangedBy = d.ChangedBy.ToString()
        }).ToList();
    }

    public async Task<IReadOnlyList<OrderStatusHistoryListItem>> GetOrderStatusHistoriesAsync()
    {
        var dtos = await GetRawListAsync<GetHistoryDto>($"api/OrderStatusHistories/admin?pageNumber=1&pageSize={PageSizeAll}");
        return dtos.Select(MapHistory).ToList();
    }

    public async Task<IReadOnlyList<AuditLogListItem>> GetAuditLogsAsync()
    {
        var page = await GetRawItemAsync<AuditLogPageDto>("api/AuditLogs?pageNumber=1&pageSize=" + PageSizeAll);
        return (page?.Items ?? Array.Empty<AuditLogDto>()).Select(MapAuditLog).ToList();
    }

    public async Task<CashPaymentCode?> GetCashCodeAsync(int paymentId, int userId)
    {
        var dto = await GetRawItemAsync<CashPaymentCodeDto>($"api/Payments/{paymentId}/cash-code?userId={userId}");
        return dto is null ? null : MapCashCode(dto);
    }

    public async Task<CashPaymentCode?> ReissueCashCodeAsync(int paymentId, int userId)
    {
        var ok = await SendAsync(HttpMethod.Post, $"api/Payments/{paymentId}/cash-code/reissue", new { userId });
        if (!ok) return null;
        return await GetCashCodeAsync(paymentId, userId);
    }

    public Task<bool> ConfirmCashAsync(int paymentId, string code) =>
        SendAsync(HttpMethod.Post, $"api/Payments/{paymentId}/confirm-cash", new { code });

    public Task<bool> DisputePaymentAsync(int paymentId, int userId, string? reason) =>
        SendAsync(HttpMethod.Post, $"api/Payments/{paymentId}/dispute", new { userId, reason });

    public Task<bool> ResolvePaymentDisputeAsync(int paymentId, bool approve, string? note) =>
        SendAsync(HttpMethod.Post, $"api/Payments/admin/{paymentId}/resolve-dispute", new { adminId = 1, approve, note });

    public async Task<FinancialReconciliation?> GetReconciliationAsync(DateTime? fromDate = null, DateTime? toDate = null)
    {
        var url = "api/Payments/admin/reconciliation";
        var qs = new List<string>();
        if (fromDate.HasValue) qs.Add($"fromDate={Uri.EscapeDataString(fromDate.Value.ToString("O"))}");
        if (toDate.HasValue) qs.Add($"toDate={Uri.EscapeDataString(toDate.Value.ToString("O"))}");
        if (qs.Count > 0) url += "?" + string.Join("&", qs);
        var dto = await GetRawItemAsync<FinancialReconciliationDto>(url);
        return dto is null ? null : MapReconciliation(dto);
    }

    public async Task<IReadOnlyList<OrderAmendmentListItem>> GetOrderAmendmentsAsync(int orderId)
    {
        var dtos = await GetRawListAsync<OrderAmendmentDto>($"api/Orders/{orderId}/amendments");
        return dtos.Select(MapAmendment).ToList();
    }

    public Task<bool> RequestOrderAmendmentAsync(int orderId, decimal laborCost, decimal? materialCost, string reason, string? photos, int requestedByUserId, AmendmentRequesterRole role) =>
        SendAsync(HttpMethod.Post, $"api/Orders/{orderId}/amendments", new
        {
            laborCost,
            materialCost,
            reason,
            photos,
            requestedByUserId,
            requestedByRole = role
        });

    public Task<bool> RespondOrderAmendmentAsync(int amendmentId, int responderUserId, bool approve, string? note) =>
        SendAsync(HttpMethod.Post, approve
            ? $"api/Orders/amendments/{amendmentId}/approve"
            : $"api/Orders/amendments/{amendmentId}/reject",
            new { responderUserId, note });

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var orders = await GetOrdersAsync();
        var providers = await GetProvidersAsync();
        var documents = await GetDocumentsAsync();
        var customers = await GetCustomersAsync();
        var payments = await GetPaymentsAsync();
        var wallets = await GetWalletsAsync();
        var reviews = await GetReviewsAsync();

        var stats = new DashboardStats
        {
            TotalOrders = orders.Count,
            OpenOrders = orders.Count(o => o.Status == OrderStatus.Pending),
            InProgressOrders = orders.Count(o => o.Status == OrderStatus.InProgress),
            CompletedOrders = orders.Count(o => o.Status == OrderStatus.Completed),
            CancelledOrders = orders.Count(o => o.Status == OrderStatus.Cancelled),
            TotalProviders = providers.Count,
            OnlineProviders = providers.Count(p => p.IsAvailable),
            PendingDocuments = documents.Count(d => d.Status == DocumentStatus.Pending),
            TotalCustomers = customers.Count,
            TotalRevenue = payments.Where(p => p.Status == PaymentStatus.Success).Sum(p => p.Amount),
            WalletLiability = wallets.Sum(w => w.Balance),
            AverageRating = reviews.Count == 0 ? 0 : Math.Round(reviews.Average(r => r.Rating), 2)
        };
        stats.OrdersByStatus = Enum.GetValues<OrderStatus>()
            .Select(s => new OrderStatusBucket { Status = s, Count = orders.Count(o => o.Status == s) })
            .ToList();
        stats.OrdersByCategory = orders.GroupBy(o => o.Category)
            .Select(g => new CategoryBucket { Category = g.Key, Count = g.Count() })
            .OrderByDescending(c => c.Count).ToList();
        return stats;
    }

    // ---- mutations ---------------------------------------------------------

    public async Task<CreateOrderRequest?> CreateOrderAsync(CreateOrderRequest request)
    {
        // POST api/Orders/{UserId} — body is CreateOrderDto (UserId lives in the route).
        var body = new
        {
            visitingTime = request.VisitingTime,
            problemPhoto = request.ProblemPhoto,
            problemDescription = request.ProblemDescription,
            categoryId = request.CategoryId,
            addressId = request.AddressId
        };
        var ok = await SendAsync(HttpMethod.Post, $"api/Orders/{request.UserId}", body);
        return ok ? request : null;
    }

    public async Task<CreateOfferRequest?> CreateOfferAsync(CreateOfferRequest request)
    {
        var body = new
        {
            orderId = request.OrderId,
            notes = request.Notes,
            providerId = request.ProviderId,
            laborCost = request.LaborCost,
            arrivalTime = request.ArrivalTime,
            materialCost = request.MaterialCost
        };
        var ok = await SendAsync(HttpMethod.Post, "api/Offers", body);
        return ok ? request : null;
    }

    public Task AcceptOfferAsync(int offerId) => SendAsync(HttpMethod.Patch, $"api/Offers/accept/{offerId}", null);
    public Task RejectOfferAsync(int offerId) => SendAsync(HttpMethod.Patch, $"api/Offers/reject/{offerId}", null);
    public Task CancelOfferAsync(int offerId, string reason) => SendAsync(HttpMethod.Patch, $"api/Offers/cancel/{offerId}", null);

    public Task CancelOrderAsync(int orderId, int reasonId, string? notes, UserType actor)
    {
        var route = actor switch
        {
            UserType.Provider => "provider-cancel",
            UserType.Admin => "admin-cancel",
            _ => "customer-cancel"
        };
        object body = actor == UserType.Admin
            ? new { orderId, reasonId, notes, issueRefund = false }
            : new { orderId, reasonId, notes };
        return SendAsync(HttpMethod.Patch, $"api/Orders/{route}", body);
    }

    public Task<bool> MarkPaymentSuccessAsync(int paymentId, string transactionReference) =>
        SendAsync(HttpMethod.Patch, "api/Payments/success", new { paymentId, transactionReference, adminId = 1 });

    public Task<bool> MarkPaymentFailedAsync(int paymentId) =>
        SendAsync(HttpMethod.Patch, "api/Payments/failed", new { paymentId, adminId = 1 });

    public Task<bool> RefundPaymentAsync(int paymentId) =>
        SendAsync(HttpMethod.Patch, "api/Payments/refund", new { paymentId, adminId = 1 });

    public Task StartOrderAsync(int orderId) => SendAsync(HttpMethod.Patch, $"api/Orders/inprogress/{orderId}", null);
    public Task CompleteOrderAsync(int orderId) => SendAsync(HttpMethod.Patch, $"api/Orders/complete/{orderId}", null);

    public Task ApproveDocumentAsync(int documentId) =>
        SendAsync(HttpMethod.Patch, "api/ProviderDocuments", new { documentId, status = DocumentStatus.Approved, adminId = 1 });

    public Task RejectDocumentAsync(int documentId, string reason) =>
        SendAsync(HttpMethod.Patch, "api/ProviderDocuments", new { documentId, status = DocumentStatus.ReUploadRequired, adminId = 1 });

    // The API endpoint toggles availability (ChangeAvailability(Id)); it takes no body,
    // so the requested value is ignored and the current state is flipped.
    public Task SetProviderAvailabilityAsync(int providerId, bool available) =>
        SendAsync(HttpMethod.Patch, $"api/Providers/{providerId}", null);
}
