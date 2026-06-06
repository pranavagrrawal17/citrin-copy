using Xunit;
using Citrine.Shared.Utils;
using System;

namespace Citrine.Tests;

public class TimeHelperTests
{
    [Fact]
    public void GetIstTime_ShouldBeCloseToUtcPlusFiveAndHalfHours()
    {
        // Arrange
        var utcNowBefore = DateTime.UtcNow;

        // Act
        var istTime = TimeHelper.GetIstTime();

        var utcNowAfter = DateTime.UtcNow;

        // Assert
        var expectedIstMin = utcNowBefore.AddHours(5).AddMinutes(30);
        var expectedIstMax = utcNowAfter.AddHours(5).AddMinutes(30);

        Assert.True(istTime >= expectedIstMin.AddSeconds(-2), $"IST Time {istTime} should be >= expected minimum {expectedIstMin.AddSeconds(-2)}");
        Assert.True(istTime <= expectedIstMax.AddSeconds(2), $"IST Time {istTime} should be <= expected maximum {expectedIstMax.AddSeconds(2)}");
    }
}
