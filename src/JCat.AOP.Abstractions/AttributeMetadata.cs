namespace JCat.AOP.Abstractions;

/// <summary>
/// Represents metadata for a custom attribute discovered during assembly scanning.
/// </summary>
public sealed class AttributeMetadata
{
    /// <summary>Gets the fully-qualified name of the attribute type (e.g. "System.ObsoleteAttribute").</summary>
    public required string AttributeTypeName { get; init; }

    /// <summary>
    /// Gets the named constructor/property arguments of the attribute.
    /// Values are represented as strings; <see langword="null"/> entries indicate null arguments.
    /// </summary>
    public IReadOnlyDictionary<string, string?> NamedArguments { get; init; } =
        new Dictionary<string, string?>();

    /// <inheritdoc/>
    public override string ToString() => AttributeTypeName;
}
