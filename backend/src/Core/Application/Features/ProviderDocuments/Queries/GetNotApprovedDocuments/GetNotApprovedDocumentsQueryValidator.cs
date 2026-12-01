using FluentValidation;

namespace Core.Application.Features.ProviderDocuments.Queries.GetNotApprovedDocuments
{
    public class GetNotApprovedDocumentsQueryValidator : AbstractValidator<GetNotApprovedDocumentsQuery>
    {
        public GetNotApprovedDocumentsQueryValidator()
        {
            RuleFor(pd => pd.ProviderId)
                .NotEmpty().WithMessage("معرّف المزوّد مطلوب.");
        }
    }
}
