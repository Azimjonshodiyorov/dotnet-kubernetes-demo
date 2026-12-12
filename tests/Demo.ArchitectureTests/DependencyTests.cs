using Demo.Domain;
using Xunit;

namespace Demo.ArchitectureTests;

public sealed class DependencyTests
{
    [Fact]
    public void Domain_DoesNotDependOnOuterLayers()
    {
        var references = typeof(School).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(
            references,
            assembly => assembly.Name?.StartsWith("Demo.") == true);
    }
}
