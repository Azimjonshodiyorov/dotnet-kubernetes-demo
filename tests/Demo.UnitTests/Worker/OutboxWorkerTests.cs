using System.Text;
using System.Text.Json;
using Demo.Domain;
using Demo.Worker.Services;
using Xunit;

namespace Demo.UnitTests.Worker;

public sealed class OutboxWorkerTests
{
    [Fact]
    public void ReadEvent_AcceptsSerializedSchool()
    {
        var school = School.Create("128-maktab", "Toshkent");
        var payload = JsonSerializer.SerializeToUtf8Bytes(school);

        var result = OutboxWorker.ReadEvent(payload);

        Assert.NotNull(result);
        Assert.Equal(school.Id, result.Id);
        Assert.Equal(school.Name, result.Name);
        Assert.Equal(school.Region, result.Region);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"Id":"broken","Name":"School","Region":"Region"}""")]
    [InlineData("""{"Id":"00000000-0000-0000-0000-000000000000","Name":"School","Region":"Region"}""")]
    [InlineData("""{"Id":"b280d808-0036-45d5-8124-a8dd62b6a237","Name":" ","Region":"Region"}""")]
    [InlineData("""{"Id":"b280d808-0036-45d5-8124-a8dd62b6a237","Name":"School"}""")]
    [InlineData("""{"Id":"b280d808-0036-45d5-8124-a8dd62b6a237","Name":"School","Region":"R\u0000"}""")]
    public void ReadEvent_RejectsInvalidPayloads(string payload)
    {
        Assert.Null(OutboxWorker.ReadEvent(Encoding.UTF8.GetBytes(payload)));
    }
}
