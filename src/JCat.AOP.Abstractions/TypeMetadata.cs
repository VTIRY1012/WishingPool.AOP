namespace JCat.AOP.Abstractions;

/// <summary>
/// Represents metadata for a type discovered during assembly scanning.
/// </summary>
public sealed class TypeMetadata
{
    /// <summary>Gets the fully-qualified name of the type (e.g. "MyNamespace.MyClass").</summary>
    public required string FullName { get; init; }

    /// <summary>Gets the simple name of the type (e.g. "MyClass").</summary>
    public required string Name { get; init; }

    /// <summary>Gets the namespace of the type, or <see langword="null"/> for types in the global namespace.</summary>
    public string? Namespace { get; init; }

    /// <summary>Gets a value indicating whether the type is an interface.</summary>
    public bool IsInterface { get; init; }

    /// <summary>Gets a value indicating whether the type is abstract.</summary>
    public bool IsAbstract { get; init; }

    /// <summary>Gets a value indicating whether the type is a value type (struct or enum).</summary>
    public bool IsValueType { get; init; }

    /// <summary>Gets the collection of custom attributes applied to this type.</summary>
    public IReadOnlyList<AttributeMetadata> CustomAttributes { get; init; } = [];

    /// <summary>Gets the collection of methods defined on this type.</summary>
    public IReadOnlyList<MethodMetadata> Methods { get; init; } = [];

    /// <inheritdoc/>
    public override string ToString() => FullName;
}
