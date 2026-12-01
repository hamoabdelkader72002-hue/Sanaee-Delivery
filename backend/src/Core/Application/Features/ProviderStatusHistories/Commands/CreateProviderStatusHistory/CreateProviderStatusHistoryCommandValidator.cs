

using FluentValidation;
using System.ComponentModel.DataAnnotations;

namespace Core.Application.Features.ProviderStatusHistories.Commands.CreateProviderStatusHistory
{
    public class CreateProviderStatusHistoryCommandValidator : AbstractValidator<CreateProviderStatusHistoryCommand>
    {
        public CreateProviderStatusHistoryCommandValidator()
        {
            RuleFor(psh => psh.dto.Status)
                .IsInEnum().WithMessage("الحالة غير صالحة.");

            RuleFor(psh => psh.dto.Notes).MaximumLength(500);

            RuleFor(psh => psh.dto.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");

            RuleFor(psh => psh.AdminId)
                .NotEmpty().WithMessage("معرّف المسؤول مطلوب.");
        }
    }
}
