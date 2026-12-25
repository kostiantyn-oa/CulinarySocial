using CulinarySocial.Application.Features.Admin;
using CulinarySocial.Domain.Dictionaries;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Admin;

public sealed class AdminValidatorsTests
{
    private readonly UpdateAiSettingsCommandValidator _settings = new();
    private readonly SaveDictionaryItemCommandValidator _items = new();

    [Theory]
    [InlineData("nvidia/nemotron-3.5-super-vl:free", true)]
    [InlineData("google/gemma-4-31b-it:free", true)]
    [InlineData("nemotron", false)]
    [InlineData("nvidia / nemotron", false)]
    [InlineData("https://openrouter.ai/nvidia/nemotron", false)]
    [InlineData("", false)]
    public void Model_MustLookLikeOpenRouterId(string model, bool valid)
        => _settings.Validate(new UpdateAiSettingsCommand(true, false, model, 10, 45)).IsValid.ShouldBe(valid);

    [Theory]
    [InlineData(0, 45)]
    [InlineData(10, 0)]
    [InlineData(1001, 45)]
    public void Limits_MustBeReasonable(int userLimit, int globalLimit)
        => _settings.Validate(new UpdateAiSettingsCommand(true, true, "a/b:free", userLimit, globalLimit)).IsValid.ShouldBeFalse();

    [Fact]
    public void Unit_NeedsAbbreviationGroupAndFactor()
    {
        _items.Validate(new SaveDictionaryItemCommand("units", null, new DictionaryItemInput("склянка"))).IsValid.ShouldBeFalse();
        _items.Validate(new SaveDictionaryItemCommand("units", null, new DictionaryItemInput("склянка", null, "скл.", UnitGroup.Volume, 0m)))
            .IsValid.ShouldBeFalse();
        _items.Validate(new SaveDictionaryItemCommand("units", null, new DictionaryItemInput("склянка", null, "скл.", UnitGroup.Volume, 250m)))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void Tag_NeedsOnlyName()
    {
        _items.Validate(new SaveDictionaryItemCommand("tags", null, new DictionaryItemInput("Пікнік"))).IsValid.ShouldBeTrue();
        _items.Validate(new SaveDictionaryItemCommand("tags", null, new DictionaryItemInput("  "))).IsValid.ShouldBeFalse();
    }
}
