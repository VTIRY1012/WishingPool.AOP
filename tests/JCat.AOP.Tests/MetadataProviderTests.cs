using JCat.AOP.Abstractions;

namespace JCat.AOP.Tests;

/// <summary>
/// Abstract base class providing a shared suite of correctness tests for every
/// <see cref="IMetadataProvider"/> implementation.
/// </summary>
public abstract class MetadataProviderTests : IDisposable
{
    // Path to the JCat.AOP.TestFixtures assembly compiled alongside the tests.
    private static readonly string FixtureAssemblyPath =
        typeof(TestFixtures.PlainService).Assembly.Location;

    protected abstract IMetadataProvider CreateProvider();

    private IMetadataProvider? _provider;
    protected IMetadataProvider Provider => _provider ??= CreateProvider();

    public void Dispose() => Provider.Dispose();

    // ── GetTypes ─────────────────────────────────────────────────────────────

    [Fact]
    public void GetTypes_ReturnsExpectedTypes()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();

        Assert.Contains(types, t => t.FullName == "JCat.AOP.TestFixtures.PlainService");
        Assert.Contains(types, t => t.FullName == "JCat.AOP.TestFixtures.LoggingAspect");
        Assert.Contains(types, t => t.FullName == "JCat.AOP.TestFixtures.IMyService");
        Assert.Contains(types, t => t.FullName == "JCat.AOP.TestFixtures.PointStruct");
    }

    [Fact]
    public void GetTypes_ExcludesModuleType()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        Assert.DoesNotContain(types, t => t.Name == "<Module>");
    }

    [Fact]
    public void GetTypes_InterfaceFlagIsCorrect()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var iface = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.IMyService");
        Assert.True(iface.IsInterface);
    }

    [Fact]
    public void GetTypes_AbstractFlagIsCorrect()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var abstractType = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.AbstractAspect");
        Assert.True(abstractType.IsAbstract);
    }

    [Fact]
    public void GetTypes_ValueTypeFlagIsCorrect()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var structType = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.PointStruct");
        Assert.True(structType.IsValueType);

        var classType = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.PlainService");
        Assert.False(classType.IsValueType);
    }

    [Fact]
    public void GetTypes_ThrowsOnNullPath()
    {
        Assert.Throws<ArgumentNullException>(() => Provider.GetTypes(null!).ToList());
    }

    // ── Custom attributes on types ────────────────────────────────────────────

    [Fact]
    public void GetTypes_TypeCustomAttributesAreReported()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var loggingAspect = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.LoggingAspect");

        Assert.Contains(loggingAspect.CustomAttributes,
            a => a.AttributeTypeName.Contains("AspectAttribute", StringComparison.Ordinal));
    }

    [Fact]
    public void GetTypes_PlainClassHasNoAspectAttribute()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var plain = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.PlainService");

        Assert.DoesNotContain(plain.CustomAttributes,
            a => a.AttributeTypeName.Contains("AspectAttribute", StringComparison.Ordinal));
    }

    // ── Methods ───────────────────────────────────────────────────────────────

    [Fact]
    public void GetTypes_MethodsAreReported()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var plain = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.PlainService");

        Assert.Contains(plain.Methods, m => m.Name == "DoWork");
        Assert.Contains(plain.Methods, m => m.Name == "StaticHelper");
    }

    [Fact]
    public void GetTypes_StaticMethodFlagIsCorrect()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var plain = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.PlainService");

        var staticMethod = Assert.Single(plain.Methods, m => m.Name == "StaticHelper");
        Assert.True(staticMethod.IsStatic);

        var instanceMethod = Assert.Single(plain.Methods, m => m.Name == "DoWork");
        Assert.False(instanceMethod.IsStatic);
    }

    [Fact]
    public void GetTypes_AbstractMethodFlagIsCorrect()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var abstractType = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.AbstractAspect");

        var abstractMethod = Assert.Single(abstractType.Methods, m => m.Name == "Execute");
        Assert.True(abstractMethod.IsAbstract);
    }

    [Fact]
    public void GetTypes_VirtualMethodFlagIsCorrect()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var loggingAspect = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.LoggingAspect");

        var virtualMethod = Assert.Single(loggingAspect.Methods, m => m.Name == "After");
        Assert.True(virtualMethod.IsVirtual);
    }

    [Fact]
    public void GetTypes_GenericMethodFlagIsCorrect()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        // GenericAspect<T> name in metadata is "GenericAspect`1"
        var genericAspect = Assert.Single(types, t => t.Name.StartsWith("GenericAspect", StringComparison.Ordinal));

        var genericMethod = Assert.Single(genericAspect.Methods, m => m.Name == "Handle");
        Assert.True(genericMethod.IsGenericMethod);
    }

    [Fact]
    public void GetTypes_ConstructorIsReported()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var plain = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.PlainService");

        Assert.Contains(plain.Methods, m => m.IsConstructor);
    }

    [Fact]
    public void GetTypes_MethodCustomAttributesAreReported()
    {
        var types = Provider.GetTypes(FixtureAssemblyPath).ToList();
        var loggingAspect = Assert.Single(types, t => t.FullName == "JCat.AOP.TestFixtures.LoggingAspect");

        var beforeMethod = Assert.Single(loggingAspect.Methods, m => m.Name == "Before");
        Assert.Contains(beforeMethod.CustomAttributes,
            a => a.AttributeTypeName.Contains("InterceptAttribute", StringComparison.Ordinal));
    }

    // ── GetTypesByAttribute ───────────────────────────────────────────────────

    [Fact]
    public void GetTypesByAttribute_ReturnsOnlyMatchingTypes()
    {
        var types = Provider.GetTypesByAttribute(FixtureAssemblyPath, "AspectAttribute").ToList();

        Assert.Contains(types, t => t.FullName == "JCat.AOP.TestFixtures.LoggingAspect");
        Assert.Contains(types, t => t.FullName == "JCat.AOP.TestFixtures.AbstractAspect");
        Assert.DoesNotContain(types, t => t.FullName == "JCat.AOP.TestFixtures.PlainService");
    }

    [Fact]
    public void GetTypesByAttribute_ThrowsOnNullPath()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Provider.GetTypesByAttribute(null!, "AspectAttribute").ToList());
    }

    [Fact]
    public void GetTypesByAttribute_ThrowsOnNullFilter()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Provider.GetTypesByAttribute(FixtureAssemblyPath, null!).ToList());
    }

    // ── GetMethodsByAttribute ─────────────────────────────────────────────────

    [Fact]
    public void GetMethodsByAttribute_ReturnsOnlyMatchingMethods()
    {
        var methods = Provider.GetMethodsByAttribute(FixtureAssemblyPath, "InterceptAttribute").ToList();

        Assert.Contains(methods, m => m.Name == "Before");
        Assert.Contains(methods, m => m.Name == "After");
        Assert.Contains(methods, m => m.Name == "Execute");
        Assert.DoesNotContain(methods, m => m.Name == "NotIntercepted");
    }

    [Fact]
    public void GetMethodsByAttribute_ThrowsOnNullPath()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Provider.GetMethodsByAttribute(null!, "InterceptAttribute").ToList());
    }

    [Fact]
    public void GetMethodsByAttribute_ThrowsOnNullFilter()
    {
        Assert.Throws<ArgumentNullException>(() =>
            Provider.GetMethodsByAttribute(FixtureAssemblyPath, null!).ToList());
    }
}
