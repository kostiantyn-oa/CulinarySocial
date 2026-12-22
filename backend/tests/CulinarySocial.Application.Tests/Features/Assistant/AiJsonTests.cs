using CulinarySocial.Application.Features.Assistant.Common;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Assistant;

public sealed class AiJsonTests
{
    private sealed record Sample(string? Name, decimal? Amount);

    [Fact]
    public void Read_PlainJson() => AiJson.TryRead<Sample>("""{"name":"Тофу","amount":200}""")!.Amount.ShouldBe(200m);

    [Fact]
    public void Read_MarkdownFenceAndText()
        => AiJson.TryRead<Sample>("Ось відповідь:\n```json\n{\"name\":\"Тофу\",\"amount\":\"1.5\"}\n```")!.Amount.ShouldBe(1.5m);

    [Fact]
    public void Read_SkipsReasoning()
        => AiJson.TryRead<Sample>("<think>можливо {сир}?</think>{\"name\":\"Тофу\"}")!.Name.ShouldBe("Тофу");

    [Theory]
    [InlineData("")]
    [InlineData("Вибачте, не можу допомогти.")]
    [InlineData("{\"name\":")]
    [InlineData("{\"amount\":\"багато\"}")]
    public void Read_Garbage_IsNull(string content) => (AiJson.TryRead<Sample>(content) is null).ShouldBeTrue();

    [Fact]
    public void Write_KeepsCyrillic_AndSkipsNulls() => AiJson.Write(new Sample("Тофу", null)).ShouldBe("""{"name":"Тофу"}""");
}
