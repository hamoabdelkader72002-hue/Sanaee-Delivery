using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using SanaeeCustomer.Components;
using SanaeeCustomer.Services;

var builder = WebApplication.CreateBuilder(args);

// مفتاح توقيع روابط /uploads إلزامي خارج التطوير (لا يُخزَّن في المستودع).
if (!builder.Environment.IsDevelopment() &&
    string.IsNullOrWhiteSpace(builder.Configuration["MediaStorage:SigningKey"]))
{
    throw new InvalidOperationException(
        "MediaStorage:SigningKey is required outside Development. Set MediaStorage__SigningKey (at least 32 chars).");
}

builder.Services.AddMudServices();

// مخطط Cookie يستخدم فقط لتوجيه الطلبات الكاملة غير المصادَق عليها إلى /login.
// لا تُصدر أي كوكي: جلسة المصادقة الحقيقية محفوظة في Circuit عبر AuthSession + JWT.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
    });
builder.Services.AddAuthorization();

var apiBaseUrl = builder.Configuration["SanaeeApi:BaseUrl"] ?? "http://localhost:5270/";
if (!apiBaseUrl.EndsWith('/')) apiBaseUrl += "/";

// ===== المصادقة (تخزين التوكن server-side داخل Circuit) =====
builder.Services.AddScoped<AuthSession>();
builder.Services.AddScoped<AuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<AuthStateProvider>());
builder.Services.AddScoped<AuthApiClient>(_ => new AuthApiClient(new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl),
    Timeout = TimeSpan.FromSeconds(30)
}));
builder.Services.AddScoped<AuthMessageHandler>();
builder.Services.AddScoped<CustomerApiClient>(sp =>
{
    var handler = sp.GetRequiredService<AuthMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();

    var http = new HttpClient(handler)
    {
        BaseAddress = new Uri(apiBaseUrl),
        Timeout = TimeSpan.FromSeconds(30)
    };

    return new CustomerApiClient(http);
});

builder.Services.AddScoped<CustomerSession>();
builder.Services.AddScoped<MediaStorage>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// ترويسات أمان موحّدة لكل الاستجابات (صفحات، ملفات ثابتة، رفع، أخطاء).
app.Use((context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";
        headers["Content-Security-Policy"] = "frame-ancestors 'none'; base-uri 'self'; object-src 'none'";
        return Task.CompletedTask;
    });

    return next();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Serve local category icon files (e.g. E:\icons\plumbing.png) to the browser.
app.MapGet("/category-icon/{id:int}", async (int id, HttpContext context, CustomerApiClient api) =>
{
    var category = await api.GetCategoryAsync(id);
    var icon = category?.IconUrl?.Trim();

    if (string.IsNullOrWhiteSpace(icon)) return Results.NotFound();
    if (CategoryIconResolver.IsWebUrl(icon)) return Results.Redirect(icon);
    if (icon.StartsWith('/')) return Results.Redirect(icon);
    if (!CategoryIconResolver.LocalFileIsUsable(icon)) return Results.NotFound();

    var contentType = CategoryIconResolver.GetContentType(icon);
    if (contentType is null) return Results.NotFound();

    var bytes = await File.ReadAllBytesAsync(icon);
    context.Response.Headers.CacheControl = "no-cache";
    return Results.File(bytes, contentType);
});

// Serve uploaded chat media (images / video / audio / documents).
// الوصول فقط عبر رابط موقّع (HMAC) صادر عن MediaStorage.SaveAsync، والملفات مخزّنة خارج wwwroot.
app.MapGet("/uploads/{fileName}", (string fileName, string? token, MediaStorage storage, HttpContext context) =>
{
    var safe = Path.GetFileName(fileName);
    if (string.IsNullOrWhiteSpace(safe) || !storage.ValidateToken(safe, token))
        return Results.NotFound();

    var path = storage.GetFilePath(safe);
    if (path is null || !File.Exists(path)) return Results.NotFound();

    var contentType = MediaStorage.ContentType(path);
    if (contentType is null) return Results.NotFound();

    context.Response.Headers.CacheControl = "private, max-age=86400";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";

    var extension = Path.GetExtension(path).ToLowerInvariant();
    if (extension is ".doc" or ".docx")
        context.Response.Headers.ContentDisposition = $"attachment; filename=\"{safe}\"";

    return Results.File(path, contentType);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();