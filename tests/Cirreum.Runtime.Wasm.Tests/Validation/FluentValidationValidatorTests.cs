namespace Cirreum.Runtime.Wasm.Tests.Validation;

using System.Reflection;
using Cirreum.Components.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// <see cref="FluentValidationValidator"/> validates with the validator for the form's model.
/// A field can belong to an object inside that model — a nested object, a row in a list — and
/// is then validated by the model's rules for it, shown on the field the input identifies.
/// </summary>
public sealed class FluentValidationValidatorTests {

	private sealed class Feed {
		public string Name { get; set; } = "";
		public Contact Owner { get; } = new();
		public List<FeedOption> Options { get; } = [];
		public List<string> Tags { get; } = [];
	}

	private sealed class Contact {
		public string Email { get; set; } = "";
	}

	private sealed class FeedOption {
		public string Label { get; set; } = "";
		public bool On { get; set; }
	}

	private sealed class FeedValidator : AbstractValidator<Feed> {
		public FeedValidator() {
			this.RuleFor(feed => feed.Name).NotEmpty().WithMessage("Name is required.");
			this.RuleFor(feed => feed.Owner.Email).NotEmpty().WithMessage("Email is required.");
			this.RuleForEach(feed => feed.Options).ChildRules(option =>
				option.RuleFor(o => o.Label).NotEmpty().WithMessage("Label is required."));
			this.RuleForEach(feed => feed.Tags).NotEmpty().WithMessage("Tag is required.");
		}
	}

	/// <summary>
	/// The validator attached to a form over <paramref name="model"/>, as the renderer would
	/// attach it: services injected, the edit context cascaded, then initialized.
	/// </summary>
	private static EditContext FormOver(Feed model) {
		var services = new ServiceCollection()
			.AddSingleton<IValidator<Feed>, FeedValidator>()
			.BuildServiceProvider();
		var editContext = new EditContext(model);
		var validator = new FluentValidationValidator();

		SetProperty(validator, "ServiceProvider", services);
		SetProperty(validator, "CurrentEditContext", editContext);
		typeof(FluentValidationValidator)
			.GetMethod("OnInitialized", BindingFlags.Instance | BindingFlags.NonPublic)!
			.Invoke(validator, null);

		return editContext;
	}

	private static void SetProperty(object target, string name, object value) =>
		target.GetType()
			.GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic)!
			.SetValue(target, value);

	private static Feed FeedWithTwoOptions() {
		var model = new Feed { Name = "Results" };
		model.Owner.Email = "owner@example.com";
		model.Options.Add(new FeedOption());
		model.Options.Add(new FeedOption());
		return model;
	}

	// -------------------------------------------------------------------------
	// Fields of the form's model
	// -------------------------------------------------------------------------

	[Fact]
	public void Field_of_the_forms_model_is_validated_when_it_changes() {
		var model = new Feed();
		var form = FormOver(model);
		var name = new FieldIdentifier(model, nameof(Feed.Name));

		form.NotifyFieldChanged(name);

		form.GetValidationMessages(name).Should().Equal("Name is required.");
	}

	[Fact]
	public void Field_of_the_forms_model_is_cleared_once_it_is_valid() {
		var model = new Feed();
		var form = FormOver(model);
		var name = new FieldIdentifier(model, nameof(Feed.Name));
		form.NotifyFieldChanged(name);

		model.Name = "Results";
		form.NotifyFieldChanged(name);

		form.GetValidationMessages(name).Should().BeEmpty();
	}

	// -------------------------------------------------------------------------
	// Fields of objects inside the model
	// -------------------------------------------------------------------------

	[Fact]
	public void Field_of_a_nested_object_is_validated_by_the_models_rules_for_it() {
		var model = new Feed { Name = "Results" };
		var form = FormOver(model);
		var email = new FieldIdentifier(model.Owner, nameof(Contact.Email));

		form.NotifyFieldChanged(email);

		form.GetValidationMessages(email).Should().Equal("Email is required.");
	}

	[Fact]
	public void Field_of_a_nested_object_is_cleared_once_it_is_valid() {
		var model = new Feed { Name = "Results" };
		var form = FormOver(model);
		var email = new FieldIdentifier(model.Owner, nameof(Contact.Email));
		form.NotifyFieldChanged(email);

		model.Owner.Email = "owner@example.com";
		form.NotifyFieldChanged(email);

		form.GetValidationMessages(email).Should().BeEmpty();
	}

	[Fact]
	public void Field_of_a_row_in_a_list_is_validated_and_only_that_row() {
		var model = FeedWithTwoOptions();
		var form = FormOver(model);
		var firstLabel = new FieldIdentifier(model.Options[0], nameof(FeedOption.Label));
		var secondLabel = new FieldIdentifier(model.Options[1], nameof(FeedOption.Label));

		form.NotifyFieldChanged(secondLabel);

		form.GetValidationMessages(secondLabel).Should().Equal("Label is required.");
		form.GetValidationMessages(firstLabel).Should().BeEmpty("the user has not touched the first row, though it is invalid too");
	}

	[Fact]
	public void Changing_a_nested_field_shows_nothing_for_the_models_other_fields() {
		var model = new Feed();
		model.Options.Add(new FeedOption());
		var form = FormOver(model);

		form.NotifyFieldChanged(new FieldIdentifier(model.Options[0], nameof(FeedOption.Label)));

		form.GetValidationMessages(new FieldIdentifier(model, nameof(Feed.Name))).Should().BeEmpty();
		form.GetValidationMessages(new FieldIdentifier(model.Owner, nameof(Contact.Email))).Should().BeEmpty();
	}

	[Fact]
	public void Field_the_models_rules_do_not_reach_gets_no_message_and_does_not_throw() {
		var model = FeedWithTwoOptions();
		var form = FormOver(model);
		var on = new FieldIdentifier(model.Options[0], nameof(FeedOption.On));

		// What a checkbox bound to a row in a list reports when it is clicked.
		var change = () => form.NotifyFieldChanged(on);

		change.Should().NotThrow();
		form.GetValidationMessages(on).Should().BeEmpty();
	}

	[Fact]
	public void Field_of_an_unrelated_object_gets_no_message_and_does_not_throw() {
		var form = FormOver(new Feed());

		// What an input given a Value and ValueChanged but no ValueExpression reports: a field
		// on the input component itself.
		var change = () => form.NotifyFieldChanged(new FieldIdentifier(new object(), "CurrentValue"));

		change.Should().NotThrow();
		form.GetValidationMessages().Should().BeEmpty();
	}

	[Fact]
	public void Field_of_another_object_leaves_the_forms_own_messages_in_place() {
		var model = new Feed();
		model.Options.Add(new FeedOption { Label = "Live" });
		var form = FormOver(model);
		var name = new FieldIdentifier(model, nameof(Feed.Name));
		form.NotifyFieldChanged(name);

		form.NotifyFieldChanged(new FieldIdentifier(model.Options[0], nameof(FeedOption.On)));

		form.GetValidationMessages(name).Should().Equal("Name is required.");
	}

	// -------------------------------------------------------------------------
	// Validating the whole form
	// -------------------------------------------------------------------------

	[Fact]
	public void Submitting_files_each_failure_on_the_field_its_input_identifies() {
		var model = new Feed();
		model.Options.Add(new FeedOption { Label = "Live" });
		model.Options.Add(new FeedOption());
		var form = FormOver(model);

		form.Validate().Should().BeFalse();

		form.GetValidationMessages(new FieldIdentifier(model, nameof(Feed.Name))).Should().Equal("Name is required.");
		form.GetValidationMessages(new FieldIdentifier(model.Owner, nameof(Contact.Email))).Should().Equal("Email is required.");
		form.GetValidationMessages(new FieldIdentifier(model.Options[1], nameof(FeedOption.Label))).Should().Equal("Label is required.");
		form.GetValidationMessages(new FieldIdentifier(model.Options[0], nameof(FeedOption.Label))).Should().BeEmpty();
	}

	[Fact]
	public void Nested_field_shows_the_same_message_when_edited_as_when_submitted() {
		var edited = FeedWithTwoOptions();
		var editedForm = FormOver(edited);
		var editedField = new FieldIdentifier(edited.Options[1], nameof(FeedOption.Label));
		editedForm.NotifyFieldChanged(editedField);

		var submitted = FeedWithTwoOptions();
		var submittedForm = FormOver(submitted);
		var submittedField = new FieldIdentifier(submitted.Options[1], nameof(FeedOption.Label));
		submittedForm.Validate();

		editedForm.GetValidationMessages(editedField)
			.Should().Equal(submittedForm.GetValidationMessages(submittedField));
	}

	[Fact]
	public void Failure_on_an_element_of_a_list_stays_on_the_model_under_its_path() {
		var model = FeedWithTwoOptions();
		model.Options[0].Label = model.Options[1].Label = "Live";
		model.Tags.Add("");
		var form = FormOver(model);

		form.Validate().Should().BeFalse();

		// An element is not a property an input binds, so there is no field of its own to file it on.
		form.GetValidationMessages(new FieldIdentifier(model, "Tags[0]")).Should().Equal("Tag is required.");
	}

	[Fact]
	public void Valid_form_passes() {
		var model = FeedWithTwoOptions();
		model.Options[0].Label = model.Options[1].Label = "Live";
		var form = FormOver(model);

		form.Validate().Should().BeTrue();
		form.GetValidationMessages().Should().BeEmpty();
	}

}
