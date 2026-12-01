using MudBlazor.Services;
using SanaeeAdmin.Components;
using SanaeeAdmin.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();

builder.Services.AddScoped<PhotoResolver>();

// عميل الـ API (يعمل من جهة الخادم، لذا لا حاجة إلى CORS على الواجهة الخلفية).
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5270/";
builder.Services.AddHttpClient<AdminApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// أيقونة فئة مخزّنة كمسار ملف على قرص الخادم (مثل E:\icons\plumbing.png).
// تُقرأ الأيقونة من بيانات الفئة نفسها وليس من الرابط، حتى لا يمكن طلب أي ملف من الجهاز.
app.MapGet("/category-icon/{id:int}", async (int id, HttpContext context, AdminApiClient api) =>
{
    var category = await api.GetAdminCategoryAsync(id);
    var icon = category?.IconUrl?.Trim();

    if (string.IsNullOrWhiteSpace(icon)) return Results.NotFound();

    // روابط الويب تُحمَّل في المتصفح مباشرة، وهذه الحالة احتياطية فقط.
    if (CategoryIconResolver.IsWebUrl(icon)) return Results.Redirect(icon);

    if (!CategoryIconResolver.LocalFileIsUsable(icon)) return Results.NotFound();

    var contentType = CategoryIconResolver.GetContentType(icon);
    if (contentType is null) return Results.NotFound();

    var bytes = await File.ReadAllBytesAsync(icon);
    context.Response.Headers.CacheControl = "no-cache";
    return Results.File(bytes, contentType);
});

app.Run();
