using JCat.AOP.Abstractions;
using JCat.AOP.Cecil;

namespace JCat.AOP.Tests;

/// <summary>Runs the shared test suite against <see cref="CecilMetadataProvider"/>.</summary>
public sealed class CecilMetadataProviderTests : MetadataProviderTests
{
    protected override IMetadataProvider CreateProvider() => new CecilMetadataProvider();
}
