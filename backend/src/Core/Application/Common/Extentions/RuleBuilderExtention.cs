using FluentValidation;

namespace Core.Application.Common.Extentions
{
    public static class RuleBuilderExtention
    {
        public static void Password<T>(this IRuleBuilder<T, string> ruleBuilder, int minimumLength = 10)
        {
            ruleBuilder
                .MinimumLength(minimumLength)
                .WithMessage($"Minimum length was not satisfied properly {minimumLength}")
                .Matches(expression: "[a-z]")
                .WithMessage("You need to have at least one lowercase letter")
                .Matches(expression: "[A-Z]")
                .WithMessage("You need to have at least one uppercase letter")
                .Matches(expression: "[0-9]")
                .WithMessage("You need to have at least one digit")
                .Matches(expression: "^[a-zA-Z0-9]")
                .WithMessage("You need to have at least one lowercase letter");
        }
    }
}
