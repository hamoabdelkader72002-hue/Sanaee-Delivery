using API.Hubs;
using API.Json;
using API.Middleware;
using API.OpenApi;
using API.Services;
using Api.Exceptions;
using Application.Common.Contracts;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Core.Application;
using Core.Application.Common.Contracts;
using Core.Domain.Common;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Seed;
using MediatR;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditContext, HttpAuditContext>();
builder.Services.AddScoped<ICurrentUserService, HttpCurrentUserService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHostedService<PendingPaymentExpiryService>();

// أخطاء Model Binding يجب أن تحمل نفس عقد ProblemDetails وكود VALIDATION_FAILED.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problem = new ValidationProblemDetails(context.ModelState)
        {
            Title = "بيانات الطلب غير صالحة.",
            Status = StatusCodes.Status400BadRequest
        };

        problem.Extensions["code"] = "VALIDATION_FAILED";
        return new BadRequestObjectResult(problem);
    };
});

// Controllers + JSON: Enums كنصوص، وكل DateTime يظهر UTC مع لاحقة Z.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new UtcNullableDateTimeJsonConverter());
    });

// Swagger/OpenAPI + API Versioning.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.ConfigureOptions<ConfigureSwaggerOptions>();

builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.ApiVersionReader = new QueryStringApiVersionReader();

        // الواجهات القديمة تستدعي /api/... بدون api-version، поэтому الإصدار الافتراضي مطلوب.
#pragma warning disable AV0016
        options.AssumeDefaultVersionWhenUnspecified = true;
#pragma warning restore AV0016

        options.ReportApiVersions = true;
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = false;
    });

// Health Checks: فحص الاتصال بقاعدة البيانات.
builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database", tags: new[] { "ready" });

// سياسة المنصة المالية: تُقرأ من الإعدادات بدل تثبيتها داخل الكود.
builder.Services
    .AddOptions<PlatformPolicyOptions>()
    .Bind(builder.Configuration.GetSection(PlatformPolicyOptions.SectionName))
    .Validate(
        options => options.CommissionRate >= 0m && options.CommissionRate < 1m,
        "PlatformPolicy:CommissionRate must be between 0 and 1.")
    .Validate(
        options => options.CashOtpLifetimeHours > 0,
        "PlatformPolicy:CashOtpLifetimeHours must be greater than zero.")
    .Validate(
        options => options.CashOtpMaxAttempts > 0,
        "PlatformPolicy:CashOtpMaxAttempts must be greater than zero.")
    .ValidateOnStart();

// Application + Persistence.
builder.Services.AddApplicationServices(typeof(Program).Assembly);
builder.Services.AddInfrastructureServices(builder.Configuration);

// تمرير HttpContext.RequestAborted تلقائيًا إلى MediatR.
builder.Services.AddScoped<ISender, RequestAbortedSender>();

// خدمة خلفية لإرسال الإشعارات (OTP وغيره) خارج دورة حفظ البيانات.
builder.Services.AddHostedService<NotificationBackgroundService>();

// معالج أحداث الـ Outbox: ينفّذ الأحداث بعد نجاح حفظها في قاعدة البيانات.
builder.Services.AddHostedService<OutboxProcessor>();


// SignalR.
builder.Services.AddSignalR();
builder.Services.AddScoped<IChatBroadcaster, SignalRChatBroadcaster>();

var app = builder.Build();

// تطبيق سياسة المنصة على الطبقة الأساسية قبل استقبال أي طلب.
PlatformPolicy.Configure(
    app.Services.GetRequiredService<IOptions<PlatformPolicyOptions>>().Value);

// CorrelationId أولًا حتى يشمل نطاق التسجيل كل الطلبات، بما فيها الأخطاء.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();

// 404/405/415 لا تمر عبر ExceptionHandler؛ نوحّدها هنا مع code ثابت.
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;

    if (response.StatusCode is StatusCodes.Status404NotFound
        or StatusCodes.Status405MethodNotAllowed
        or StatusCodes.Status415UnsupportedMediaType)
    {
        var code = response.StatusCode switch
        {
            StatusCodes.Status404NotFound => "NOT_FOUND",
            StatusCodes.Status405MethodNotAllowed => "METHOD_NOT_ALLOWED",
            _ => "UNSUPPORTED_MEDIA_TYPE"
        };

        response.ContentType = "application/problem+json";

        await response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = response.StatusCode,
            Title = "تعذّر تنفيذ الطلب.",
            Extensions = { ["code"] = code }
        });
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();

        foreach (var description in provider.ApiVersionDescriptions)
        {
            options.SwaggerEndpoint(
                $"/swagger/{description.GroupName}/swagger.json",
                $"Sanaee Delivery API {description.GroupName.ToUpperInvariant()}");
        }
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapHub<ChatHub>("/hubs/chat");
app.MapControllers();

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// الترحيلات/الـ Seeders تعمل فقط عند تفعيل الإعدادات صراحةً داخل DbInitializer.
// استدعاؤها في كل البيئات يسمح بتطبيق الترحيلات في الإنتاج عند تعيين
// Database:ApplyMigrationsOnStartup=true.
await DbInitializer.InitializeAsync(app.Services, app.Configuration, app.Logger);

app.Run();

/// <summary>
/// نقطة دخول قابلة للاستخدام من اختبارات العقد عبر WebApplicationFactory.
/// </summary>
public partial class Program
{
}
