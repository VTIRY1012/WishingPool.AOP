namespace JCat.AOP.Abstractions;

/// <summary>
/// Represents metadata for a method discovered during assembly scanning.
/// </summary>
public sealed class MethodMetadata
{
    /// <summary>Gets the name of the method.</summary>
    public required string Name { get; init; }

    /// <summary>Gets a value indicating whether the method is static.</summary>
    public bool IsStatic { get; init; }

    /// <summary>Gets a value indicating whether the method is a constructor.</summary>
    public bool IsConstructor { get; init; }

    /// <summary>Gets a value indicating whether the method is abstract.</summary>
    public bool IsAbstract { get; init; }

    /// <summary>Gets a value indicating whether the method is virtual.</summary>
    public bool IsVirtual { get; init; }

    /// <summary>Gets a value indicating whether the method is generic.</summary>
    public bool IsGenericMethod { get; init; }

    /// <summary>Gets the collection of custom attributes applied to this method.</summary>
    public IReadOnlyList<AttributeMetadata> CustomAttributes { get; init; } = [];

    /// <inheritdoc/>
    public override string ToString() => Name;
}
