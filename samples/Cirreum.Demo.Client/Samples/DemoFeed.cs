namespace Cirreum.Demo.Client.Samples;

/// <summary>
/// The model behind the validation demo: a property of its own, a nested object, and a list
/// of rows.
/// </summary>
public sealed class DemoFeed {

	public string Name { get; set; } = "";

	public DemoContact Owner { get; } = new();

	public List<DemoFeedOption> Options { get; } = [new(), new(), new()];

}
