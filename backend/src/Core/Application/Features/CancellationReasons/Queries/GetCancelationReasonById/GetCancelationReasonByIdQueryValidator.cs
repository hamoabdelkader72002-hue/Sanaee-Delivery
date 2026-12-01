

using FluentValidation;

namespace Core.Application.Features.CancellationReasons.Queries.GetCancelationReasonById
{
    public class GetCancelationReasonByIdQueryValidator : AbstractValidator<GetCancelationReasonByIdQuery>
    {
        public GetCancelationReasonByIdQueryValidator()
        {
            RuleFor(cr => cr.ReasonId)
                .NotEmpty().WithMessage("معرّف السبب مطلوب.");
        }
    }
}
