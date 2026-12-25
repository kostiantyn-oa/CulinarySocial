using CulinarySocial.Application.Common.Options;
using CulinarySocial.Domain.Settings;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Admin;

public sealed class AssistantOverridesTests
{
    [Fact]
    public void WithoutSavedSettings_AppsettingsStay()
    {
        var options = new AssistantOptions { UserDailyLimit = 7, Model = "a/b:free" };

        AssistantOverrides.Parse([]).ApplyTo(options);

        options.UserDailyLimit.ShouldBe(7);
        options.Model.ShouldBe("a/b:free");
        options.Enabled.ShouldBeTrue();
    }

    [Fact]
    public void SavedSettings_SurviveRoundTrip()
    {
        var saved = new AssistantOverrides(false, AssistantProvider.OpenRouter, "x/y:free", 5, 40);

        var restored = AssistantOverrides.Parse(saved.ToSettings().Select(s => new SystemSetting(s.Key, s.Value)));

        restored.ShouldBe(saved);
    }

    [Fact]
    public void BrokenValues_AreIgnored()
    {
        var overrides = AssistantOverrides.Parse(
        [
            new SystemSetting("Assistant:Enabled", "так"),
            new SystemSetting("Assistant:Provider", "99"),
            new SystemSetting("Assistant:Model", " "),
            new SystemSetting("Assistant:UserDailyLimit", "-3"),
            new SystemSetting("Assistant:GlobalDailyLimit", "багато"),
            new SystemSetting("Other:Key", "1"),
        ]);

        overrides.ShouldBe(new AssistantOverrides());
    }

    [Fact]
    public void Store_AppliesLatestValues()
    {
        var store = new AssistantOverridesStore();
        store.Set(new AssistantOverrides(UserDailyLimit: 3));
        store.Set(new AssistantOverrides(UserDailyLimit: 4));
        var options = new AssistantOptions();

        store.PostConfigure(null, options);

        options.UserDailyLimit.ShouldBe(4);
        options.GlobalDailyLimit.ShouldBe(45);
    }
}
