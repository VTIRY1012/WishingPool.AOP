using JCat.AOP.Abstractions;
using Mono.Cecil;

namespace JCat.AOP.Cecil;

/// <summary>
/// An <see cref="IMetadataProvider"/> implementation backed by Mono.Cecil.
/// </summary>
/// <remarks>
/// Mono.Cecil loads the full object graph of a module into memory.  This makes it very
/// convenient for read/write scenarios but has higher allocation costs than the
/// <c>SrmMetadataProvider</c> alternative.  Prefer this provider when you
/// need rich metadata access or write-back support.
/// </remarks>
public sealed class CecilMetadataProvider : IMetadataProvider
{
    private readonly DefaultAssemblyResolver _assemblyResolver = new();

    /// <inheritdoc/>
    public IEnumerable<TypeMetadata> GetTypes(string assemblyPath)
    {
        ArgumentNullException.ThrowIfNull(assemblyPath);

        var readerParams = new ReaderParameters
        {
            AssemblyResolver = _assemblyResolver,
            ReadSymbols = false
        };

        using var module = ModuleDefinition.ReadModule(assemblyPath, readerParams);
        return module.Types
                     .Where(t => t.Name != "<Module>")
                     .Select(MapType)
                     .ToList();
    }

    /// <inheritdoc/>
    public IEnumerable<TypeMetadata> GetTypesByAttribute(string assemblyPath, string attributeTypeNameFilter)
    {
        ArgumentNullException.ThrowIfNull(assemblyPath);
        ArgumentNullException.ThrowIfNull(attributeTypeNameFilter);

        return GetTypes(assemblyPath)
            .Where(t => t.CustomAttributes.Any(a =>
                a.AttributeTypeName.Contains(attributeTypeNameFilter, StringComparison.Ordinal)));
    }

    /// <inheritdoc/>
    public IEnumerable<MethodMetadata> GetMethodsByAttribute(string assemblyPath, string attributeTypeNameFilter)
    {
        ArgumentNullException.ThrowIfNull(assemblyPath);
        ArgumentNullException.ThrowIfNull(attributeTypeNameFilter);

        return GetTypes(assemblyPath)
            .SelectMany(t => t.Methods)
            .Where(m => m.CustomAttributes.Any(a =>
                a.AttributeTypeName.Contains(attributeTypeNameFilter, StringComparison.Ordinal)));
    }

    /// <inheritdoc/>
    public void Dispose() => _assemblyResolver.Dispose();

    // ── private helpers ──────────────────────────────────────────────────────

    private static TypeMetadata MapType(TypeDefinition t) => new()
    {
        FullName       = t.FullName,
        Name           = t.Name,
        Namespace      = string.IsNullOrEmpty(t.Namespace) ? null : t.Namespace,
        IsInterface    = t.IsInterface,
        IsAbstract     = t.IsAbstract,
        IsValueType    = t.IsValueType,
        CustomAttributes = t.CustomAttributes.Select(MapAttribute).ToList(),
        Methods        = t.Methods.Select(MapMethod).ToList()
    };

    private static MethodMetadata MapMethod(MethodDefinition m) => new()
    {
        Name             = m.Name,
        IsStatic         = m.IsStatic,
        IsConstructor    = m.IsConstructor,
        IsAbstract       = m.IsAbstract,
        IsVirtual        = m.IsVirtual,
        IsGenericMethod  = m.HasGenericParameters,
        CustomAttributes = m.CustomAttributes.Select(MapAttribute).ToList()
    };

    private static AttributeMetadata MapAttribute(CustomAttribute a)
    {
        var named = new Dictionary<string, string?>();
        foreach (var arg in a.Properties)
        {
            named[arg.Name] = arg.Argument.Value?.ToString();
        }
        foreach (var arg in a.Fields)
        {
            named[arg.Name] = arg.Argument.Value?.ToString();
        }
        return new AttributeMetadata
        {
            AttributeTypeName = a.AttributeType.FullName,
            NamedArguments    = named
        };
    }
}
