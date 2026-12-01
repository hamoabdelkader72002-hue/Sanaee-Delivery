using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Payments;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Interceptors;
using Infrastructure.Persistence.Payments;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Persistence.Seed;
using Infrastructure.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

            return services;
        }
    }
}