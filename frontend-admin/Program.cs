using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using SanaeeAdmin.Components;
using SanaeeAdmin.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// مخطط Cookie يستخدم فقط لتوجيه الطلبات الكاملة غير المصادَق عليها إلى /login.
// لا تُصدر أي كوكي: جلسة المصادقة الحقيقية محفوظة في Circuit عبر AuthSession + JWT.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
    });
builder.Services.AddAuthorization();

builder.Services.AddMudServices();

builder.Services.AddScoped<PhotoResolver>();

// عميل الـAPI (يُستدعى من الخادم فقط، لذا لا حاجة إلى CORS على الواجهة).
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5270/";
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
builder.Services.AddScoped<AdminApiClient>(sp =>
{
    var handler = sp.GetRequiredService<AuthMessageHandler>();
    handler.InnerHandler = new HttpClientHandler();

    var http = new HttpClient(handler)
    {
        BaseAddress = new Uri(apiBaseUrl),
        Timeout = TimeSpan.FromSeconds(30)
    };

    return new AdminApiClient(http);
});

var app = builder.Build();

// ترويسات أمان موحّدة لكل الاستجابات (صفحات، ملفات ثابتة، أخطاء).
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

// Configure the HTTP request pipeline.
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
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// تقديم أيقونات التصنيفات المحلية من الخادم (مثل E:\icons\plumbing.png).
// الخدمة لا تحتاج توكن لأن endpoint التصنيفات عام (AllowAnonymous).
app.MapGet("/category-icon/{id:int}", async (int id, HttpContext context, AdminApiClient api) =>
{
    var category = await api.GetAdminCategoryAsync(id);
    var icon = category?.IconUrl?.Trim();

    if (string.IsNullOrWhiteSpace(icon)) return Results.NotFound();

    if (CategoryIconResolver.IsWebUrl(icon)) return Results.Redirect(icon);

    if (!CategoryIconResolver.LocalFileIsUsable(icon)) return Results.NotFound();

    var contentType = CategoryIconResolver.GetContentType(icon);
    if (contentType is null) return Results.NotFound();

    var bytes = await File.ReadAllBytesAsync(icon);
    context.Response.Headers.CacheControl = "no-cache";
    return Results.File(bytes, contentType);
});

app.Run();