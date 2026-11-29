namespace Cirreum.Components.Validation;

using FluentValidation;
using FluentValidation.Internal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

/// <summary>
/// Integrates FluentValidation with Blazor forms, supporting validation severity levels
/// and automatic validator resolution from DI.
/// </summary>
public class FluentValidationValidator : ComponentBase, IDisposable {

	[Inject]
	private IServiceProvider ServiceProvider { get; set; } = null!;

	[CascadingParameter]
	private EditContext? CurrentEditContext { get; set; }
	private EditContext? _originalEditContext;

	/// <summary>
	/// If true, validation will consider warnings as validation failures. Default: <see langword="true"/>
	/// </summary>
	[Parameter]
	public bool TreatWarningsAsErrors { get; set; } = true;

	/// <summary>
	/// Callback invoked when the validation state changes, providing information about warnings.
	/// </summary>
	[Parameter]
	public EventCallback<ValidationSeverityResult> OnValidationStateChanged { get; set; }

	private IValidator? _validator;
	private ValidationMessageStore _messageStore = null!;

	protected override void OnInitialized() {
		if (this.CurrentEditContext == null) {
			throw new InvalidOperationException(
				$"{nameof(FluentValidationValidator)} requires a cascading parameter of type {nameof(EditContext)}.");
		}
		this._originalEditContext = this.CurrentEditContext;

		// Auto-resolve the validator based on the model type
		var modelType = this._originalEditContext.Model.GetType();
		var validatorType = typeof(IValidator<>).MakeGenericType(modelType);
		this._validator = this.ServiceProvider.GetService(validatorType) as IValidator;

		if (this._validator == null) {
			return;
		}

		this._messageStore = new ValidationMessageStore(this._originalEditContext);

		this._originalEditContext.OnValidationRequested += this.ValidateModel;
		this._originalEditContext.OnFieldChanged += this.ValidateField;

	}

	/// <inheritdoc />
	protected override void OnParametersSet() {
		// Copied from https://github.com/dotnet/AspNetCore/blob/main/src/Components/Forms/src/DataAnnotationsValidator.cs
		if (this.CurrentEditContext != this._originalEditContext) {
			throw new InvalidOperationException($"{this.GetType()} does not support changing the " +
				$"{nameof(EditContext)} dynamically.");
		}
	}

	private void ValidateModel(object? sender, ValidationRequestedEventArgs args) {
		if (this._validator == null) {
			return;
		}
		if (this._originalEditContext == null) {
			return;
		}

		this._messageStore.Clear();
		var context = new ValidationContext<object>(this._originalEditContext.Model);
		var validationResult = this._validator.Validate(context);

		var hasErrors = false;
		var hasWarnings = false;

		foreach (var error in validationResult.Errors) {

			this._messageStore.Add(this.IdentifyField(error.PropertyName), error.ErrorMessage);

			if (error.Severity == Severity.Error) {
				hasErrors = true;
			} else if (error.Severity == Severity.Warning) {
				hasWarnings = true;
			}
		}

		this._originalEditContext.NotifyValidationStateChanged();

		// Notify the validation state including severity information
		this.OnValidationStateChanged.InvokeAsync(new ValidationSeverityResult(
			hasErrors,
			hasWarnings,
			hasErrors || (this.TreatWarningsAsErrors && hasWarnings)
		));

	}

	private void ValidateField(object? sender, FieldChangedEventArgs args) {
		if (this._validator == null) {
			return;
		}

		var fieldIdentifier = args.FieldIdentifier;

		// A field can belong to an object other than the form's model: one nested in it, a
		// row in a list it holds, or the input itself when it was given no ValueExpression.
		// The validator has rules for the form's model only, and throws if handed anything else.
		if (!this._validator.CanValidateInstancesOfType(fieldIdentifier.Model.GetType())) {
			this.ValidateFieldThroughModel(fieldIdentifier);
			return;
		}

		var propertyChain = new PropertyChain();
		var selector = new MemberNameValidatorSelector([fieldIdentifier.FieldName]);

		var context = new ValidationContext<object>(
			fieldIdentifier.Model,
			propertyChain,
			selector
		);

		this._messageStore.Clear(fieldIdentifier);
		var validationResult = this._validator.Validate(context);

		var hasErrors = false;
		var hasWarnings = false;

		foreach (var error in validationResult.Errors) {
			if (string.Equals(error.PropertyName, fieldIdentifier.FieldName, StringComparison.OrdinalIgnoreCase)) {
				this._messageStore.Add(fieldIdentifier, error.ErrorMessage);

				if (error.Severity == Severity.Error) {
					hasErrors = true;
				} else if (error.Severity == Severity.Warning) {
					hasWarnings = true;
				}
			}
		}

		this._originalEditContext?.NotifyValidationStateChanged();

		// Notify about the field validation state
		this.OnValidationStateChanged.InvokeAsync(new ValidationSeverityResult(
			hasErrors,
			hasWarnings,
			hasErrors || (this.TreatWarningsAsErrors && hasWarnings)
		));
	}

	/// <summary>
	/// Validates a field that belongs to an object other than the form's model, by validating
	/// the model and keeping what was found for that field.
	/// </summary>
	/// <remarks>
	/// The model's validator is where the rules for the objects inside it are — a child
	/// validator, a rule for each item of a list — and it is what a submit runs. Using it here
	/// means a field shows the same message while it is edited as when the form is submitted.
	/// A field the model's rules do not reach gets no message.
	/// </remarks>
	private void ValidateFieldThroughModel(FieldIdentifier fieldIdentifier) {
		if (this._validator == null || this._originalEditContext == null) {
			return;
		}

		this._messageStore.Clear(fieldIdentifier);
		var context = new ValidationContext<object>(this._originalEditContext.Model);
		var validationResult = this._validator.Validate(context);

		var hasErrors = false;
		var hasWarnings = false;

		foreach (var error in validationResult.Errors) {
			if (!this.IdentifyField(error.PropertyName).Equals(fieldIdentifier)) {
				continue;
			}
			this._messageStore.Add(fieldIdentifier, error.ErrorMessage);

			if (error.Severity == Severity.Error) {
				hasErrors = true;
			} else if (error.Severity == Severity.Warning) {
				hasWarnings = true;
			}
		}

		this._originalEditContext.NotifyValidationStateChanged();

		this.OnValidationStateChanged.InvokeAsync(new ValidationSeverityResult(
			hasErrors,
			hasWarnings,
			hasErrors || (this.TreatWarningsAsErrors && hasWarnings)
		));
	}

	/// <summary>
	/// Finds the field a failure's property path refers to: the one the model says it is, when
	/// the model keeps its own fields, and otherwise the one the path leads to.
	/// </summary>
	private FieldIdentifier IdentifyField(string propertyPath) {
		var model = this._originalEditContext!.Model;
		if (model is IFieldIdentifierProvider provider
			&& provider.GetFieldIdentifier(propertyPath) is { } identifier) {
			return identifier;
		}
		return ValidationFieldResolver.Resolve(model, propertyPath);
	}

	public void Dispose() {
		this._messageStore.Clear();
		if (this._originalEditContext != null) {
			this._originalEditContext.OnValidationRequested -= this.ValidateModel;
			this._originalEditContext.OnFieldChanged -= this.ValidateField;
			this._originalEditContext.NotifyValidationStateChanged();
		}
	}

}