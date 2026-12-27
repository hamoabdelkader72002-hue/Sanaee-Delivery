using Core.Application.Common.Behaviors;
using Core.Application.Common.Context;
using Core.Application.Common.Contracts;
using Core.Application.Common.Services;
using Core.Application.Features.Addresses.Profiles;
using FluentValidation;
using MediatR;
using MediatR.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Core.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(
            this IServiceCollection services,
            params Assembly[] additionalHandlerAssemblies)
        {
            var assembly = Assembly.GetExecutingAssembly();

            services.AddValidatorsFromAssembly(assembly);

            services.AddMediatR(cfg =>
            {
                // مهم: MediatR 12+ لا يسجّل RequestPreProcessorBehavior تلقائيًا.
                // AutoRegisterRequestProcessors يكتشف الـ IRequestPreProcessor (مثل LoggingBehavior)
                // لكن يجب تسجيل الـ Behavior الذي يستدعيها صراحةً، وإلا فلن تُنفَّذ أبدًا.
                cfg.AutoRegisterRequestProcessors = true;

                cfg.RegisterServicesFromAssembly(assembly);

                // معالجات الإشعارات الخاصة بالـ API مثل SignalR موجودة في تجميعة
                // العرض، لذلك يجب تسجيلها صراحةً إلى جانب معالجات التطبيق.
                foreach (var additionalAssembly in additionalHandlerAssemblies.Distinct())
                    cfg.RegisterServicesFromAssembly(additionalAssembly);

                cfg.AddOpenBehavior(typeof(RequestPreProcessorBehavior<,>));
            });

            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

            services.AddSingleton(TimeProvider.System);
            services.AddScoped<CorrelationContext>();
            services.AddScoped<ICorrelationContext>(provider => provider.GetRequiredService<CorrelationContext>());

            services.AddScoped<OrderSettlementService>();
            services.AddScoped<OrderRefundService>();
            services.AddScoped<IOtpService, OtpService>();
            services.AddScoped<ProviderApplicationWorkflowService>();
            services.AddScoped<MessageParticipantService>();
            services.AddScoped<IReviewWorkflowService, ReviewWorkflowService>();

            // يقدم مسح شامل لكافة الـ Profiles الموجودة في الـ Application Layer
            services.AddAutoMapper(cfg => cfg.AddMaps(typeof(AddressMappingProfile).Assembly));

            return services;
        }
    }
}
