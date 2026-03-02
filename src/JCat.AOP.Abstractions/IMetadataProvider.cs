namespace JCat.AOP.Abstractions;

/// <summary>
/// Defines the contract for an assembly metadata provider used during AOP scanning.
/// </summary>
/// <remarks>
/// Implementations must be safe for concurrent use on distinct assembly paths but are not
/// required to be thread-safe for the same assembly path simultaneously.
/// </remarks>
public interface IMetadataProvider : IDisposable
{
    /// <summary>
    /// Returns metadata for all types defined in the assembly at <paramref name="assemblyPath"/>.
    /// </summary>
    /// <param name="assemblyPath">The absolute path to the managed .NET assembly file.</param>
    /// <returns>A sequence of <see cref="TypeMetadata"/> objects, one per type definition.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="assemblyPath"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="System.IO.FileNotFoundException">
    ///     Thrown when the assembly file does not exist at the specified path.
    /// </exception>
    IEnumerable<TypeMetadata> GetTypes(string assemblyPath);

    /// <summary>
    /// Returns metadata for all types in the assembly at <paramref name="assemblyPath"/>
    /// that are decorated with a custom attribute whose type name contains
    /// <paramref name="attributeTypeNameFilter"/>.
    /// </summary>
    /// <param name="assemblyPath">The absolute path to the managed .NET assembly file.</param>
    /// <param name="attributeTypeNameFilter">
    ///     A substring of the attribute type's fully-qualified name used to filter types.
    ///     Comparison is ordinal and case-sensitive.
    /// </param>
    /// <returns>
    ///     A sequence of <see cref="TypeMetadata"/> objects for matching types.
    /// </returns>
    IEnumerable<TypeMetadata> GetTypesByAttribute(string assemblyPath, string attributeTypeNameFilter);

    /// <summary>
    /// Returns metadata for all methods on the types in the assembly at
    /// <paramref name="assemblyPath"/> that are decorated with a custom attribute whose type
    /// name contains <paramref name="attributeTypeNameFilter"/>.
    /// </summary>
    /// <param name="assemblyPath">The absolute path to the managed .NET assembly file.</param>
    /// <param name="attributeTypeNameFilter">
    ///     A substring of the attribute type's fully-qualified name used to filter methods.
    ///     Comparison is ordinal and case-sensitive.
    /// </param>
    /// <returns>
    ///     A sequence of <see cref="MethodMetadata"/> objects for matching methods.
    /// </returns>
    IEnumerable<MethodMetadata> GetMethodsByAttribute(string assemblyPath, string attributeTypeNameFilter);
}
