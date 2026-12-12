using Xunit;
using Demo.Application.Common;
public class ResultTests {
 [Fact] public void SuccessHasValue(){var r=Result<int>.Success(42);Assert.True(r.IsSuccess);Assert.Equal(42,r.Value);}
 [Fact] public void FailureHasCode(){var r=Result<int>.Failure("validation","Invalid");Assert.False(r.IsSuccess);Assert.Equal("validation",r.Error!.Code);}
}
