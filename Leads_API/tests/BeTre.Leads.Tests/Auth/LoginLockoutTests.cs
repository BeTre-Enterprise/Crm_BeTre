using BeTre.Leads.Domain.Auth;

namespace BeTre.Leads.Tests.Auth;

public sealed class LoginLockoutTests
{
    [Fact]
    public void Five_failures_lock_and_repeated_cycles_increase_duration()
    {
        var start = new DateTime(2026, 6, 19, 12, 0, 0, DateTimeKind.Utc);
        var lockout = new LoginLockout(new string('A', 64), start);

        TimeSpan firstDuration = TimeSpan.Zero;
        for (var attempt = 0; attempt < 5; attempt++)
            firstDuration = lockout.RegisterFailure(start.AddMinutes(attempt), "127.0.0.1");

        Assert.Equal(TimeSpan.FromMinutes(15), firstDuration);
        Assert.True(lockout.IsLocked(start.AddMinutes(10)));

        var secondCycle = start.AddMinutes(20);
        TimeSpan secondDuration = TimeSpan.Zero;
        for (var attempt = 0; attempt < 5; attempt++)
            secondDuration = lockout.RegisterFailure(secondCycle.AddMinutes(attempt), "127.0.0.2");

        Assert.Equal(TimeSpan.FromMinutes(30), secondDuration);
        Assert.Equal(2, lockout.LockoutLevel);
    }
}
