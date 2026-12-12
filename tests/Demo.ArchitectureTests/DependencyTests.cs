using Xunit;
using Demo.Domain;
public class DependencyTests {
 [Fact] public void DomainDoesNotDependOnOuterLayers()=>Assert.DoesNotContain(typeof(School).Assembly.GetReferencedAssemblies(),a=>a.Name!.StartsWith("Demo."));
}
