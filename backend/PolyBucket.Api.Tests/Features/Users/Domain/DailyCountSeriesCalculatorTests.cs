using System;
using System.Linq;
using PolyBucket.Api.Features.Users.Domain;
using Shouldly;
using Xunit;

namespace PolyBucket.Api.Tests.Features.Users.Domain;

public class DailyCountSeriesCalculatorTests
{
    [Theory(DisplayName = "When the day window is checked, only 7, 30, and 90 are allowed.")]
    [InlineData(7, true)]
    [InlineData(30, true)]
    [InlineData(90, true)]
    [InlineData(0, false)]
    [InlineData(14, false)]
    public void IsAllowedDayWindow_ReturnsExpected(int days, bool expected)
    {
        // Arrange
        var input = days;

        // Act
        var allowed = DailyCountSeriesCalculator.IsAllowedDayWindow(input);

        // Assert
        allowed.ShouldBe(expected);
    }

    [Fact(DisplayName = "When a window is built, it ends after today and covers the requested number of days.")]
    public void GetWindow_ReturnsInclusiveDayRange()
    {
        // Arrange
        var now = new DateTime(2026, 11, 30, 18, 45, 0, DateTimeKind.Utc);

        // Act
        var (start, endExclusive) = DailyCountSeriesCalculator.GetWindow(now, 7);

        // Assert
        start.ShouldBe(new DateTime(2026, 11, 24, 0, 0, 0, DateTimeKind.Utc));
        endExclusive.ShouldBe(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    [Fact(DisplayName = "When spans start and end inside the window, each day counts only the active spans.")]
    public void Build_SpansInsideWindow_CountsActiveSpansPerDay()
    {
        // Arrange
        var day = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        var spans = new[]
        {
            (day.AddHours(6), (DateTime?)null),
            (day.AddDays(1).AddHours(6), (DateTime?)day.AddDays(2).AddHours(1))
        };

        // Act
        var series = DailyCountSeriesCalculator.Build(spans, day, day.AddDays(3));

        // Assert
        series.Select(p => p.Count).ShouldBe([1, 2, 1]);
    }
}
