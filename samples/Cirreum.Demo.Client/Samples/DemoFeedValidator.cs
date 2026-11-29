namespace Cirreum.Demo.Client.Samples;

using FluentValidation;

/// <summary>
/// The one validator the demo form uses. Its rules reach into the nested object and each row;
/// there is no separate validator for either.
/// </summary>
public sealed class DemoFeedValidator : AbstractValidator<DemoFeed> {

	public DemoFeedValidator() {

		this.RuleFor(feed => feed.Name)
			.NotEmpty().WithMessage("Name is required.");

		this.RuleFor(feed => feed.Owner.Email)
			.NotEmpty().WithMessage("Owner email is required.")
			.EmailAddress().WithMessage("Owner email is not a valid address.");

		this.RuleForEach(feed => feed.Options).ChildRules(option =>
			option.RuleFor(o => o.Label)
				.NotEmpty().WithMessage("Label is required.")
				.MaximumLength(12).WithMessage("Label is at most 12 characters."));
	}

}
