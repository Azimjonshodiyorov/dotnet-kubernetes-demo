using Xunit;
using Demo.Domain;
public class SchoolTests {
 [Fact] public void TrimsName()=>Assert.Equal("School",School.Create(" School ","Tashkent").Name);
 [Fact] public void RejectsEmpty()=>Assert.Throws<ArgumentException>(()=>School.Create("","Tashkent"));
}
