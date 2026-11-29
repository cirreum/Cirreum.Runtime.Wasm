namespace Cirreum.Components.Validation;

using Microsoft.AspNetCore.Components.Forms;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

/// <summary>
/// Finds the field a validator's property path refers to.
/// </summary>
/// <remarks>
/// A validator names a failure by its path from the validated object:
/// <c>HomeAddress.City</c>, <c>Options[2].Label</c>. An input identifies its field by the object
/// that owns the property and the property's name. The two meet only when the path is followed
/// to the object the last property belongs to.
/// </remarks>
internal static class ValidationFieldResolver {

	/// <summary>
	/// Resolves <paramref name="propertyPath"/>, starting at <paramref name="root"/>, to the
	/// field it refers to.
	/// </summary>
	/// <returns>
	/// The field on the object that owns the last property in the path; or a field on
	/// <paramref name="root"/> named by the whole path when the path cannot be followed.
	/// </returns>
	internal static FieldIdentifier Resolve(object root, string propertyPath) {

		var segments = propertyPath.Split('.');
		var last = segments[^1];

		// A path that ends in an index refers to an element, not to a property an input binds.
		if (last.Contains('[')) {
			return new FieldIdentifier(root, propertyPath);
		}

		var owner = root;
		for (var i = 0; i < segments.Length - 1; i++) {
			var next = Step(owner, segments[i]);
			if (next is null) {
				return new FieldIdentifier(root, propertyPath);
			}
			owner = next;
		}

		return new FieldIdentifier(owner, last);
	}

	/// <summary>
	/// Follows one segment of a path: a property, and any indexes after it.
	/// </summary>
	[UnconditionalSuppressMessage(
		"Trimming",
		"IL2075",
		Justification = "The properties are those of a form's model, which the form's inputs and its validator already reference.")]
	private static object? Step(object owner, string segment) {

		var bracket = segment.IndexOf('[');
		var name = bracket < 0 ? segment : segment[..bracket];

		var value = owner.GetType()
			.GetProperty(name, BindingFlags.Instance | BindingFlags.Public)?
			.GetValue(owner);

		while (value is not null && bracket >= 0) {
			var close = segment.IndexOf(']', bracket);
			if (close < 0
				|| !int.TryParse(segment.AsSpan(bracket + 1, close - bracket - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var index)) {
				return null;
			}
			value = ElementAt(value, index);
			bracket = segment.IndexOf('[', close);
		}

		return value;
	}

	private static object? ElementAt(object collection, int index) {
		if (collection is IList list) {
			return index < list.Count ? list[index] : null;
		}
		if (collection is IEnumerable sequence) {
			foreach (var item in sequence) {
				if (index-- == 0) {
					return item;
				}
			}
		}
		return null;
	}

}
