using Api.Exceptions;
using API.Authorization;
using API.Hubs;
using API.Json;
using API.Middleware;
using API.OpenApi;
using API.Services;
using Application.Common.Contracts;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Core.Application;
using Core.Application.Common.Contracts;
using Core.Domain.Common;
using Core.Domain.Enums;
using Core.Domain.Time;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Security;
using Infrastructure.Persistence.Seed;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Persistence;
using System.Net;
using System.Threading.RateLimiting;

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


builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // سياسة عامة للمصادقة: 20 طلبًا/دقيقة لكل IP
    options.AddPolicy("auth-ip", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }
        )
    );


    // سياسة أشد لإرسال OTP: 5/دقيقة لكل IP
    options.AddPolicy("otp-ip", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }
        )
    );


    options.OnRejected = async (context, ct) =>
    {
        var retryAfter = TimeSpan.FromSeconds(60);
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var ra))
            retryAfter = ra;

        context.HttpContext.Response.Headers.RetryAfter =
            ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

        context.HttpContext.Response.StatusCode = 429;
        context.HttpContext.Response.ContentType = "application/problem+json";

        await context.HttpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = 429,
                Title = "طلبات كثيرة جدًا",
                Detail = "تم تجاوز الحد المسموح. حاول مرة أخرى بعد قليل.",
                Extensions =
                {
                    ["code"] = Core.Application.Common.Errors.ErrorCodes.RateLimited,
                    ["correlationId"] = context.HttpContext.TraceIdentifier
                }
            },
            options: null,
            contentType: "application/problem+json",
            cancellationToken: ct);
    };
});


var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException("Jwt settings are missing.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // لا تُحوّل أسماء الـClaims القياسية (sub / role / email تبقى كما هي)
        options.MapInboundClaims = false;

        // يدعم الإعداد الجديد (Keys متعددة لدعم التدوير) والقديم (SigningKey واحد).
        var allKeys = jwtSettings.GetSigningKeys();

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKeyResolver = (token, securityToken, kid, parameters) =>
            {
                var matched = allKeys.Where(k => string.IsNullOrEmpty(kid) || k.Kid == kid)
                                     .Select(k => (SecurityKey)new SymmetricSecurityKey(Convert.FromBase64String(k.Key)))
                                     .ToList();
                return matched;
            },

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30), // صغير: لا تقبل توكنًا منتهيًا 5 دقائق

            NameClaimType = "name",
            RoleClaimType = "role"                // مهم لـ [Authorize(Roles=...)]
        };

        // SignalR من المتصفح يرسل التوكن في query string
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if(!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },

            // إبطال فوري للـ Access Token: يجب أن يكون المستخدم نشطًا وغير مقفل،
            // وأن تطابق stamp القيمة الحالية لـ SecurityStamp، وأن تكون جلسة الـ Refresh Token (sid)
            // ما زالت نشطة. بذلك يُرفض التوكن فورًا بعد تغيير كلمة المرور/القفل/التعطيل/الخروج/إعادة الاستخدام.
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var userIdValue = principal?.FindFirst("sub")?.Value;
                var role = principal?.FindFirst("role")?.Value;
                var stamp = principal?.FindFirst("stamp")?.Value;
                var sidValue = principal?.FindFirst("sid")?.Value;

                if (!int.TryParse(userIdValue, out var userId) ||
                    string.IsNullOrWhiteSpace(role) ||
                    string.IsNullOrWhiteSpace(stamp) ||
                    !Guid.TryParse(sidValue, out var sessionId))
                {
                    context.Fail("Invalid token claims.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var now = SystemClock.UtcNow;

                // نجلب النوع أيضًا لضمان أن الدور في التوكن ما زال مطابقًا لدور المستخدم الحالي.
                var currentUser = await db.Users
                    .AsNoTracking()
                    .Where(u => u.UserId == userId &&
                                u.IsActive &&
                                u.SecurityStamp == stamp &&
                                (u.LockoutEnd == null || u.LockoutEnd <= now) &&
                                u.RefreshTokens.Any(rt =>
                                    rt.RefreshTokenId == sessionId &&
                                    rt.RevokedAt == null &&
                                    rt.ExpiredAt > now))
                    .Select(u => new { u.Type })
                    .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                if (currentUser is null ||
                    !string.Equals(currentUser.Type.ToString(), role, StringComparison.Ordinal))
                {
                    context.Fail("Session is no longer valid.");
                }
            }
        };
    });


builder.Services.AddAuthorization(options =>
{
    // كل Endpoint محمي افتراضيًا ما لم يكن [AllowAnonymous]
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .Build();

    options.AddPolicy(AuthPolicies.AdminOnly,
        p => p.RequireRole(nameof(UserType.Admin)));

    options.AddPolicy(AuthPolicies.CustomerOnly,
        p => p.RequireRole(nameof(UserType.Customer)));

    options.AddPolicy(AuthPolicies.ProviderOnly,
        p => p.RequireRole(nameof(UserType.Provider)));

    options.AddPolicy(AuthPolicies.ProviderOrAdmin,
        p => p.RequireRole(nameof(UserType.Provider), nameof(UserType.Admin)));

});


builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
    //options.Preload = true; // بعد التأكد من كل النطاقات الفرعية
});


builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;

    // عناوين الوكلاء الموثوقين تُضبط من الإعدادات (ReverseProxy:KnownProxies) وليس في الكود.
    // مهم: إذا تُركت القائمتان فارغتين فإن ASP.NET يعتبر أن كل الوكلاء موثوقون،
    // فيصبح بإمكان أي عميل تزوير X-Forwarded-For/Proto. لذلك لا نمسح القيم الافتراضية
    // (loopback) إلا عند وجود وكلاء مضبوطين فعليًا.
    var configuredProxies = builder.Configuration
        .GetSection("ReverseProxy:KnownProxies")
        .Get<string[]>() ?? [];

    var knownProxies = configuredProxies
        .Select(value => IPAddress.TryParse(value, out var address) ? address : null)
        .Where(address => address is not null)
        .Cast<IPAddress>()
        .ToArray();

    // لا تمسح القيم الافتراضية (loopback) إلا عند وجود وكلاء مضبوطين؛
    // القائمتان الفارغتان تعنيان في ASP.NET الثقة بأي وكيل.
    if (knownProxies.Length > 0)
    {
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();

        foreach (var proxy in knownProxies)
            options.KnownProxies.Add(proxy);
    }
});


var app = builder.Build();

// تطبيق سياسة المنصة على الطبقة الأساسية قبل استقبال أي طلب.
PlatformPolicy.Configure(
    app.Services.GetRequiredService<IOptions<PlatformPolicyOptions>>().Value);

// يجب أن يعمل ForwardedHeaders قبل أي Middleware يقرأ Scheme/IP:
// قبله HSTS لا يرى https القادمة من الـ Reverse Proxy، وبعده Rate Limiting
// و Audit يقرآن RemoteIpAddress الصحيح. الوكلاء غير الموثوقين لا يُقبل ترويساتهم.
app.UseForwardedHeaders();

// ترويسات أمان موحّدة لكل الاستجابات (بما فيها الأخطاء) عبر OnStarting.
app.Use((context, next) =>
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";

        // API لا يعرض مستندات؛ CSP صارمة في غير التطوير (Swagger يحتاج استثناءً).
        if (!app.Environment.IsDevelopment())
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";

        return Task.CompletedTask;
    });

    return next();
});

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

        await response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = response.StatusCode,
                Title = "تعذّر تنفيذ الطلب.",
                Extensions = { ["code"] = code }
            },
            options: null,
            contentType: "application/problem+json");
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


if (!app.Environment.IsDevelopment())
{
    app.UseHsts();          // HSTS لا يُفعّل في التطوير (localhost)
}
app.UseHttpsRedirection();

// CorrelationId أولًا حتى يشمل نطاق التسجيل كل الطلبات، بما فيها الأخطاء.
app.UseMiddleware<CorrelationIdMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapHub<ChatHub>("/hubs/chat").RequireAuthorization();
app.MapControllers();

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
}).AllowAnonymous();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();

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
