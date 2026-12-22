using FluentValidation;

namespace CyberPortal.Application.Core;

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(150);
        RuleFor(x => x.Major).MaximumLength(150).When(x => x.Major is not null);
        RuleFor(x => x.PreferredLang).Must(l => l is "en" or "ar");
    }
}

public sealed class CreateChecklistItemRequestValidator : AbstractValidator<CreateChecklistItemRequest>
{
    public CreateChecklistItemRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Matches(@"^[a-z0-9_]{3,50}$");
        RuleFor(x => x.TitleEn).NotEmpty().MaximumLength(250);
        RuleFor(x => x.TitleAr).NotEmpty().MaximumLength(250);
        RuleFor(x => x.DescEn).NotEmpty().MaximumLength(600);
        RuleFor(x => x.DescAr).NotEmpty().MaximumLength(600);
        RuleFor(x => x.SeverityWeight).InclusiveBetween(1, 3);
    }
}

public sealed class UpdateChecklistItemRequestValidator : AbstractValidator<UpdateChecklistItemRequest>
{
    public UpdateChecklistItemRequestValidator()
    {
        RuleFor(x => x.TitleEn).NotEmpty().MaximumLength(250);
        RuleFor(x => x.TitleAr).NotEmpty().MaximumLength(250);
        RuleFor(x => x.DescEn).NotEmpty().MaximumLength(600);
        RuleFor(x => x.DescAr).NotEmpty().MaximumLength(600);
        RuleFor(x => x.SeverityWeight).InclusiveBetween(1, 3);
    }
}

public sealed class SaveScamArticleRequestValidator : AbstractValidator<SaveScamArticleRequest>
{
    public SaveScamArticleRequestValidator()
    {
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.TagEn).NotEmpty().MaximumLength(80);
        RuleFor(x => x.TagAr).NotEmpty().MaximumLength(80);
        RuleFor(x => x.TitleEn).NotEmpty().MaximumLength(250);
        RuleFor(x => x.TitleAr).NotEmpty().MaximumLength(250);
        RuleFor(x => x.DescEn).NotEmpty().MaximumLength(1200);
        RuleFor(x => x.DescAr).NotEmpty().MaximumLength(1200);
        RuleFor(x => x.TipEn).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.TipAr).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.Severity).IsInEnum();
    }
}

public sealed class SubmitQuizRequestValidator : AbstractValidator<SubmitQuizRequest>
{
    public SubmitQuizRequestValidator()
    {
        RuleFor(x => x.LangUsed).Must(l => l is "en" or "ar");
        RuleFor(x => x.Answers).NotNull();
    }
}

public sealed class SaveQuizQuestionRequestValidator : AbstractValidator<SaveQuizQuestionRequest>
{
    public SaveQuizQuestionRequestValidator()
    {
        RuleFor(x => x.QuestionEn).NotEmpty().MaximumLength(600);
        RuleFor(x => x.QuestionAr).NotEmpty().MaximumLength(600);
        RuleFor(x => x.ExplanationEn).NotEmpty().MaximumLength(600);
        RuleFor(x => x.ExplanationAr).NotEmpty().MaximumLength(600);
        RuleFor(x => x.Options).NotNull().Must(o => o.Count >= 2 && o.Count <= 6)
            .WithMessage("Each question must have between 2 and 6 options.");
        RuleFor(x => x.Options).Must(o => o.Count(opt => opt.IsCorrect) == 1)
            .WithMessage("Each question must have exactly one correct option.");
    }
}

public sealed class RecordPasswordStatRequestValidator : AbstractValidator<RecordPasswordStatRequest>
{
    public RecordPasswordStatRequestValidator()
    {
        RuleFor(x => x.Length).InclusiveBetween(0, 1024);
        RuleFor(x => x.EntropyBits).InclusiveBetween(0, 10000);
        RuleFor(x => x.StrengthLevel).IsInEnum();
    }
}
