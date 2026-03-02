using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using JCat.AOP.Abstractions;

namespace JCat.AOP.SRM;

/// <summary>
/// An <see cref="IMetadataProvider"/> implementation backed by
/// <see cref="System.Reflection.Metadata"/> (SRM).
/// </summary>
/// <remarks>
/// SRM reads metadata directly from the binary image using a memory-mapped, zero-allocation
/// approach.  It does <em>not</em> load the assembly into the runtime, which makes it
/// significantly faster and lighter than both <c>Assembly.LoadFile</c> and Mono.Cecil for
/// pure read-only scanning scenarios.
/// </remarks>
public sealed class SrmMetadataProvider : IMetadataProvider
{
    /// <inheritdoc/>
    public IEnumerable<TypeMetadata> GetTypes(string assemblyPath)
    {
        ArgumentNullException.ThrowIfNull(assemblyPath);

        using var stream = new FileStream(assemblyPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var peReader = new PEReader(stream);
        var reader = peReader.GetMetadataReader();

        return EnumerateTypes(reader).ToList();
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
    public void Dispose() { /* SRM resources are managed per-call via using statements */ }

    // ── private helpers ──────────────────────────────────────────────────────

    private static IEnumerable<TypeMetadata> EnumerateTypes(MetadataReader reader)
    {
        foreach (var typeHandle in reader.TypeDefinitions)
        {
            var typeDef = reader.GetTypeDefinition(typeHandle);
            var name = reader.GetString(typeDef.Name);

            // Skip the synthetic <Module> type that the CLI spec requires every module to have.
            if (name == "<Module>")
                continue;

            yield return MapType(reader, typeDef);
        }
    }

    private static TypeMetadata MapType(MetadataReader reader, TypeDefinition typeDef)
    {
        var name      = reader.GetString(typeDef.Name);
        var ns        = reader.GetString(typeDef.Namespace);
        var fullName  = string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
        var attrs     = typeDef.Attributes;

        return new TypeMetadata
        {
            FullName         = fullName,
            Name             = name,
            Namespace        = string.IsNullOrEmpty(ns) ? null : ns,
            IsInterface      = (attrs & TypeAttributes.Interface) != 0,
            IsAbstract       = (attrs & TypeAttributes.Abstract) != 0,
            IsValueType      = IsValueTypeDef(reader, typeDef),
            CustomAttributes = ReadCustomAttributes(reader, typeDef.GetCustomAttributes()),
            Methods          = ReadMethods(reader, typeDef)
        };
    }

    private static bool IsValueTypeDef(MetadataReader reader, TypeDefinition typeDef)
    {
        // A type is a value type when its base type is System.ValueType or System.Enum.
        var baseHandle = typeDef.BaseType;
        if (baseHandle.IsNil)
            return false;

        string? baseFullName = ResolveTypeRefFullName(reader, baseHandle);
        return baseFullName is "System.ValueType" or "System.Enum";
    }

    private static string? ResolveTypeRefFullName(MetadataReader reader, EntityHandle handle)
    {
        if (handle.Kind == HandleKind.TypeReference)
        {
            var typeRef   = reader.GetTypeReference((TypeReferenceHandle)handle);
            var refName   = reader.GetString(typeRef.Name);
            var refNs     = reader.GetString(typeRef.Namespace);
            return string.IsNullOrEmpty(refNs) ? refName : $"{refNs}.{refName}";
        }
        if (handle.Kind == HandleKind.TypeDefinition)
        {
            var typeDef = reader.GetTypeDefinition((TypeDefinitionHandle)handle);
            var defName = reader.GetString(typeDef.Name);
            var defNs   = reader.GetString(typeDef.Namespace);
            return string.IsNullOrEmpty(defNs) ? defName : $"{defNs}.{defName}";
        }
        return null;
    }

    private static IReadOnlyList<MethodMetadata> ReadMethods(MetadataReader reader, TypeDefinition typeDef)
    {
        var methods = new List<MethodMetadata>();
        foreach (var methodHandle in typeDef.GetMethods())
        {
            var method = reader.GetMethodDefinition(methodHandle);
            var name   = reader.GetString(method.Name);
            var mattrs = method.Attributes;

            methods.Add(new MethodMetadata
            {
                Name             = name,
                IsStatic         = (mattrs & MethodAttributes.Static)   != 0,
                IsConstructor    = name is ".ctor" or ".cctor",
                IsAbstract       = (mattrs & MethodAttributes.Abstract)  != 0,
                IsVirtual        = (mattrs & MethodAttributes.Virtual)   != 0,
                IsGenericMethod  = method.GetGenericParameters().Count > 0,
                CustomAttributes = ReadCustomAttributes(reader, method.GetCustomAttributes())
            });
        }
        return methods;
    }

    private static IReadOnlyList<AttributeMetadata> ReadCustomAttributes(
        MetadataReader reader,
        CustomAttributeHandleCollection handles)
    {
        var result = new List<AttributeMetadata>();
        foreach (var attrHandle in handles)
        {
            var attr          = reader.GetCustomAttribute(attrHandle);
            var attrTypeName  = ResolveAttributeTypeName(reader, attr.Constructor);
            if (attrTypeName is null)
                continue;

            result.Add(new AttributeMetadata
            {
                AttributeTypeName = attrTypeName,
                NamedArguments    = DecodeNamedArguments(reader, attr)
            });
        }
        return result;
    }

    private static string? ResolveAttributeTypeName(MetadataReader reader, EntityHandle constructorHandle)
    {
        if (constructorHandle.Kind == HandleKind.MethodDefinition)
        {
            var methodDef    = reader.GetMethodDefinition((MethodDefinitionHandle)constructorHandle);
            var declaringType = reader.GetTypeDefinition(methodDef.GetDeclaringType());
            var name          = reader.GetString(declaringType.Name);
            var ns            = reader.GetString(declaringType.Namespace);
            return string.IsNullOrEmpty(ns) ? name : $"{ns}.{name}";
        }
        if (constructorHandle.Kind == HandleKind.MemberReference)
        {
            var memberRef = reader.GetMemberReference((MemberReferenceHandle)constructorHandle);
            return ResolveTypeRefFullName(reader, memberRef.Parent);
        }
        return null;
    }

    private static IReadOnlyDictionary<string, string?> DecodeNamedArguments(
        MetadataReader reader,
        CustomAttribute attr)
    {
        // Attempt to decode the attribute blob value using the primitive decoder.
        // We handle exceptions gracefully because attribute blobs can contain complex
        // types (type handles, arrays) that require a full ISignatureTypeProvider
        // implementation.
        try
        {
            var value = attr.DecodeValue(PrimitiveAttributeTypeProvider.Instance);
            if (value.NamedArguments.Length == 0)
                return new Dictionary<string, string?>();

            var dict = new Dictionary<string, string?>(value.NamedArguments.Length);
            foreach (var arg in value.NamedArguments)
            {
                if (arg.Name is not null)
                    dict[arg.Name] = arg.Value?.ToString();
            }
            return dict;
        }
        catch
        {
            // Return empty dict for attribute blobs we cannot fully decode.
            return new Dictionary<string, string?>();
        }
    }

    /// <summary>
    /// A minimal <see cref="ICustomAttributeTypeProvider{TType}"/> that maps SRM primitive
    /// type codes to their corresponding <see cref="Type"/> instances.  This is sufficient
    /// for decoding named arguments of the types most commonly used in AOP attributes
    /// (strings, booleans, integers, enums backed by primitive types).
    /// </summary>
    private sealed class PrimitiveAttributeTypeProvider
        : ICustomAttributeTypeProvider<Type>
    {
        public static readonly PrimitiveAttributeTypeProvider Instance = new();

        public Type GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
        {
            PrimitiveTypeCode.Boolean => typeof(bool),
            PrimitiveTypeCode.Byte    => typeof(byte),
            PrimitiveTypeCode.SByte   => typeof(sbyte),
            PrimitiveTypeCode.Char    => typeof(char),
            PrimitiveTypeCode.Int16   => typeof(short),
            PrimitiveTypeCode.UInt16  => typeof(ushort),
            PrimitiveTypeCode.Int32   => typeof(int),
            PrimitiveTypeCode.UInt32  => typeof(uint),
            PrimitiveTypeCode.Int64   => typeof(long),
            PrimitiveTypeCode.UInt64  => typeof(ulong),
            PrimitiveTypeCode.Single  => typeof(float),
            PrimitiveTypeCode.Double  => typeof(double),
            PrimitiveTypeCode.String  => typeof(string),
            PrimitiveTypeCode.Object  => typeof(object),
            _                         => typeof(object)
        };

        public Type GetSystemType()                                      => typeof(Type);
        public Type GetSZArrayType(Type elementType)                     => elementType.MakeArrayType();
        public Type GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
            => typeof(object);
        public Type GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
            => typeof(object);
        public Type GetTypeFromSerializedName(string name)               => typeof(object);
        public PrimitiveTypeCode GetUnderlyingEnumType(Type type)        => PrimitiveTypeCode.Int32;
        public bool IsSystemType(Type type)                              => type == typeof(Type);
    }
}
