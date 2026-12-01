using MudBlazor.Services;
using SanaeeCustomer.Components;
using SanaeeCustomer.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMudServices();

var apiBaseUrl = builder.Configuration["SanaeeApi:BaseUrl"] ?? "http://localhost:5270/";
if (!apiBaseUrl.EndsWith('/')) apiBaseUrl += "/";

builder.Services.AddHttpClient<CustomerApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddScoped<CustomerSession>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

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

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();