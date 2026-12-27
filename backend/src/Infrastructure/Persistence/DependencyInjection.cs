using Core.Application.Common.Contracts.Security;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Payments;
using Core.Application.Common.Settings;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Interceptors;
using Infrastructure.Persistence.Payments;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Persistence.Security;
using Infrastructure.Persistence.Seed;
using Infrastructure.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stripe.Tax;

namespace Persistence
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // 1. تسجيل الـ Interceptors في الـ DI Container
            services.AddScoped<SoftDeleteInterceptor>();
            services.AddScoped<OutboxInterceptor>();

            // 2. تسجيل الـ DbContext مرة واحدة مع كل الـ Interceptors.
            // دمج التسجيل يضمن أن كلا الـ Interceptors يعملان معًا، ولا يعتمد
            // نجاح أحدهما على ترتيب تسجيل DbContext المتكرر.
            services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            {
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
                    .AddInterceptors(
                        serviceProvider.GetRequiredService<SoftDeleteInterceptor>(),
                        serviceProvider.GetRequiredService<OutboxInterceptor>());
            });

            services.AddScoped<IAppDbContext>(provider =>
                provider.GetRequiredService<AppDbContext>());



            services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IDataSeeder, LookupDataSeeder>();


            services.AddScoped<IProviderPenaltyService, ProviderPenaltyService>();

            // الإشعارات: تُحفظ في Outbox قاعدة البيانات، وخدمة خلفية تتولى الإرسال
            // وإعادة المحاولة حتى لا تُفقد الرسائل عند إعادة تشغيل التطبيق.
            services.AddScoped<NotificationDeliveryService>();
            services.AddScoped<INotificationService, NotificationService>();

            // إرسال SMS متزامن لرموز OTP حتى نعرف نتيجة الإرسال قبل الرد على المستخدم.
            services.AddSingleton<ISmsSender, SmsSender>();

            // تهشير ال passowrd حتي لايمكن الوصول اليه
            services.AddScoped<IPasswordHasher, PasswordHasher>();

            services.AddScoped<IPaymentService, PaymentService>();

            // بوابة الدفع الخارجية: التنفيذ هنا، والواجهة في طبقة التطبيق.
            // نقرأ الإعدادات يدويًا حتى لا نضيف حزمة Options.ConfigurationExtensions.
            var stripeSection = configuration.GetSection(StripeOptions.SectionName);
            var stripeOptions = new StripeOptions
            {
                SecretKey = stripeSection["SecretKey"] ?? string.Empty,
                PublishableKey = stripeSection["PublishableKey"] ?? string.Empty,
                WebhookSecret = stripeSection["WebhookSecret"] ?? string.Empty,
                Currency = stripeSection["Currency"] ?? "egp",
                AmountMultiplier = int.TryParse(
                    stripeSection["AmountMultiplier"],
                    out var amountMultiplier)
                    ? amountMultiplier
                    : 100
            };

            services.AddSingleton(stripeOptions);
            services.AddSingleton<IExternalPaymentGateway, StripePaymentGateway>();

            services.AddOptions<JwtSettings>()
                .Bind(configuration.GetSection(JwtSettings.SectionName))
                .Validate(s => !string.IsNullOrEmpty(s.Issuer), "Jwt:Issuer is required.")
                .Validate(s => !string.IsNullOrEmpty(s.Audience), "Jwt:Audience is required.")
                .Validate(s => s.GetSigningKeys().Count > 0, "Jwt:SigningKey or Jwt:Keys must be configured.")
                .Validate(s => s.GetSigningKeys().All(k => IsValidSigningKey(k.Key)), "Jwt signing keys must be valid Base64 and at least 32 bytes.")
                .Validate(s => s.GetSigningKeys().All(k => !string.IsNullOrEmpty(k.Kid)), "Jwt key ids (Kid) are required.")
                .Validate(s => s.GetSigningKeys().Any(k => k.Kid == s.GetActiveKeyId()), "Jwt:ActiveKeyId must match one of the configured signing keys.")
                .Validate(s => s.AccessTokenMinutes is > 0 and <= 120, "Jwt:AccessTokenMinutes must be (1..120).")
                .Validate(s => s.RefreshTokenDays is > 0 and <= 90, "Jwt:RefreshTokenDays must be (1..90)")
                .ValidateOnStart();

            // ربط الإعدادات والتحقق منها فور تشغيل التطبيق (Fail-Fast)
            services.AddOptions<EncryptionSettings>()
                .Bind(configuration.GetSection(EncryptionSettings.SectionName))
                .Validate(settings => !string.IsNullOrWhiteSpace(settings.MasterKey), "Encryption:MasterKey is required.")
                .Validate(settings => !string.IsNullOrWhiteSpace(settings.LookupKey), "Encryption:LookupKey is required.")
                .ValidateOnStart();

            // تسجيل ال AuthLockoutSettings في ال DI
            services.AddOptions<AuthLockoutSettings>()
                .Bind(configuration.GetSection(AuthLockoutSettings.SectionName))
                .Validate(settings => settings.MaxFailedAttempts is > 0 and <= 20, "Auth:Lockout:MaxFailedAttempts must be (1..20).")
                .Validate(settings => settings.LockoutMinutes is > 0 and <= 90, "Auth:Lockout:LockoutMinutes must be (1..90).")
                .ValidateOnStart();

            // تسجيل خدمة التشفير في الـ DI
            services.AddSingleton<IEncryptionService, AesGcmEncryptionService>();

            // تسجيل خدمة Blind Index في الـ DI
            services.AddSingleton<IBlindIndexService, HmacBlindIndexService>();

            // تسجيل خدمة ال Jwt في الـ DI
            services.AddSingleton<ITokenService, JwtTokenService>();

            return services;
        }


        private static bool IsValidSigningKey(string? signingKey)
        {
            if (string.IsNullOrWhiteSpace(signingKey))
                return false;

            try
            {
                // التحقق من أن المفتاح بصيغة Base64 صحيحة وطوله لا يقل عن 32 بايت (256-bit)
                var keyBytes = Convert.FromBase64String(signingKey);
                return keyBytes.Length >= 32;
            }
            catch(FormatException)
            {
                // إذا كان المفتاح نصاً عادياً وليس Base64، نتحقق أن طوله 32 حرفاً على الأقل
                return false;
            }
        }

    }
}