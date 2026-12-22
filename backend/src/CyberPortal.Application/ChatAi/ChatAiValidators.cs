using FluentValidation;

namespace CyberPortal.Application.ChatAi;

public sealed class StartConversationRequestValidator : AbstractValidator<StartConversationRequest>
{
    public StartConversationRequestValidator()
    {
        RuleFor(x => x.TargetUsername)
            .NotEmpty()
            .Matches(@"^@?[a-zA-Z0-9._-]{3,32}$")
            .WithMessage("Please enter a valid @username.");
    }
}

public sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Message cannot be empty.")
            .MaximumLength(4000);
    }
}

public sealed class CreateOwnerContactRequestValidator : AbstractValidator<CreateOwnerContactRequest>
{
    public CreateOwnerContactRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Please write a short reason for contacting the Site Owner.")
            .MinimumLength(5).WithMessage("Reason must be at least 5 characters.")
            .MaximumLength(500);
    }
}

public sealed class AiChatRequestValidator : AbstractValidator<AiChatRequest>
{
    public AiChatRequestValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("Question cannot be empty.")
            .MaximumLength(2000);
        RuleFor(x => x.Lang)
            .Must(l => l is "en" or "ar");
    }
}

public sealed class SaveAiKnowledgeRequestValidator : AbstractValidator<SaveAiKnowledgeRequest>
{
    public SaveAiKnowledgeRequestValidator()
    {
        RuleFor(x => x.IntentKey).NotEmpty().Matches(@"^[a-z0-9_]{3,80}$");
        RuleFor(x => x.KeywordsEn).NotEmpty().MaximumLength(600);
        RuleFor(x => x.KeywordsAr).NotEmpty().MaximumLength(600);
        RuleFor(x => x.AnswerEn).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.AnswerAr).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.RelatedPage).MaximumLength(60).When(x => x.RelatedPage is not null);
        RuleFor(x => x.Priority).InclusiveBetween(1, 1000);
    }
}
