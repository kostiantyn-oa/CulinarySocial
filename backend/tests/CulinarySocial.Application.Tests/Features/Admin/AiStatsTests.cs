using CulinarySocial.Application.Features.Admin;
using CulinarySocial.Application.Features.Studio.Stats;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Admin;

public sealed class AiStatsTests
{
    private static readonly StatsPeriod Week = StatsPeriod.Last(7, new DateOnly(2026, 12, 25));
    private static readonly Guid Olena = Guid.NewGuid();
    private static readonly Guid Ivan = Guid.NewGuid();

    private static AiLogRow Row(
        AiRequestType type, string at, AiRequestStatus status = AiRequestStatus.Success, bool cache = false, bool mock = false,
        int tokens = 0, int ms = 0, Guid? user = null)
        => new(Guid.NewGuid(), user ?? Olena, type, status, cache, mock, tokens, ms, DateTimeOffset.Parse(at));

    [Fact]
    public void Build_SeparatesAnswersCacheAndFailures()
    {
        var good = Row(AiRequestType.Ask, "2026-12-24T10:00:00Z", tokens: 100, ms: 3000);
        var mock = Row(AiRequestType.Ask, "2026-12-24T11:00:00Z", mock: true, ms: 700, user: Ivan);
        var cached = Row(AiRequestType.Substitute, "2026-12-24T12:00:00Z", cache: true);
        var failed = Row(AiRequestType.Ask, "2026-12-24T13:00:00Z", AiRequestStatus.InvalidResponse, tokens: 50, ms: 9000);
        var feedback = new Dictionary<Guid, bool> { [good.Id] = true, [cached.Id] = false };

        var stats = GetAiStatsQueryHandler.Build(Week, [good, mock, cached, failed], feedback, 12, 45);

        stats.Answers.ShouldBe(2);
        stats.Mock.ShouldBe(1);
        stats.FromCache.ShouldBe(1);
        stats.Failed.ShouldBe(1);
        stats.Tokens.ShouldBe(150);
        stats.AverageMs.ShouldBe(3000); // лише справжні відповіді: без тестової, кешу й помилок
        stats.Positive.ShouldBe(1);
        stats.Negative.ShouldBe(1);
        stats.Users.ShouldBe(2);
        stats.CallsToday.ShouldBe(12);
        stats.ByType[0].ShouldBe(new AiTypeStatsDto(AiRequestType.Ask, 2, 0, 1, 1, 0));
        stats.ByType[1].ShouldBe(new AiTypeStatsDto(AiRequestType.Substitute, 0, 1, 0, 0, 1));
    }

    [Fact]
    public void Build_UsesKyivDay_AndFillsEmptyDays()
    {
        var lateEvening = Row(AiRequestType.Ask, "2026-12-23T22:30:00Z"); // за Києвом уже 24 грудня

        var stats = GetAiStatsQueryHandler.Build(Week, [lateEvening], new Dictionary<Guid, bool>(), 0, 45);

        stats.Daily.Count.ShouldBe(7);
        stats.Daily.Sum(d => d.Answers).ShouldBe(1);
        stats.Daily.Single(d => d.Answers == 1).Date.ShouldBe(new DateOnly(2026, 12, 24));
    }

    [Fact]
    public void Build_WithoutRealAnswers_HasNoAverage()
        => GetAiStatsQueryHandler.Build(Week, [], new Dictionary<Guid, bool>(), 0, 45).AverageMs.ShouldBeNull();

    [Fact]
    public void DescribeRoles_IsReadableInLog()
        => AdminUsersHandler.Describe([Role.Chef, Role.Moderator], [Role.Admin]).ShouldBe("Надано: кухар, модератор. Знято: адміністратор");
}
