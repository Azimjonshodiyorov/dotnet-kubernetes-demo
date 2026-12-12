using Demo.Application.Common;
using Xunit;

namespace Demo.UnitTests;

public sealed class ResultTests
{
    [Fact]
    public void Success_HasValue()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_HasErrorCode()
    {
        var result = Result<int>.Failure("validation", "Invalid");

        Assert.False(result.IsSuccess);
        Assert.Equal("validation", result.Error!.Code);
    }
}
