using JCat.AOP.Abstractions;
using JCat.AOP.SRM;

namespace JCat.AOP.Tests;

/// <summary>Runs the shared test suite against <see cref="SrmMetadataProvider"/>.</summary>
public sealed class SrmMetadataProviderTests : MetadataProviderTests
{
    protected override IMetadataProvider CreateProvider() => new SrmMetadataProvider();
}
