namespace Macaron.Switchboard.Tests;

public sealed class LatchTests
{
    [Test]
    public void MultipleAcquisitionsOnlyApplyAndNotifyAtTheBoundaries()
    {
        var log = new List<string>();
        Latch? latch = null;
        var target = Switchable.Of(
            setOn: isOn => log.Add(latch == null ? $"initial {isOn}" : $"apply {isOn} {latch.Count}")
        );

        latch = new Latch(target);
        latch.Changed += isOn =>
        {
            Assert.That(latch.IsOn, Is.EqualTo(isOn));
            log.Add($"notify {isOn} {latch.Count}");
        };

        var first = latch.Acquire();
        var second = latch.Acquire();

        Assert.That(latch.Count, Is.EqualTo(2));

        first.Dispose();
        first.Dispose();

        Assert.That(latch.IsOn, Is.True);
        Assert.That(latch.Count, Is.EqualTo(1));

        second.Dispose();

        var expected = new[]
        {
            "initial False",
            "apply True 1",
            "notify True 1",
            "apply False 0",
            "notify False 0"
        };

        Assert.That(latch.Count, Is.Zero);
        Assert.That(log, Is.EqualTo(expected));
    }

    [Test]
    public void HandleIsConsumedBeforeReleaseAndReentryIsCheckedBeforeAcquisition()
    {
        var latch = new Latch(target: Switchable.Empty);
        var handle = latch.Acquire();

        latch.Changed += _ =>
        {
            handle.Dispose();
            Assert.Throws<InvalidOperationException>(() => latch.Acquire());
        };

        handle.Dispose();

        Assert.That(latch.Count, Is.Zero);
    }

    [Test]
    public void FailedReleaseConsumesTheHandleAndSkipsNotification()
    {
        var fail = false;
        var target = Switchable.Of(
            setOn: _ =>
            {
                if (fail)
                {
                    throw new ApplicationException();
                }
            }
        );

        var latch = new Latch(target);
        var handle = latch.Acquire();
        var notified = false;
        Action<bool> subscriber = _ => notified = true;

        latch.Changed += subscriber;
        fail = true;

        Assert.Throws<ApplicationException>(handle.Dispose);
        handle.Dispose();

        Assert.That(notified, Is.False);
        Assert.Throws<InvalidOperationException>(() => _ = latch.Count);
        Assert.Throws<InvalidOperationException>(() => latch.Acquire());
        Assert.Throws<InvalidOperationException>(() => latch.Changed += subscriber);

        latch.Changed -= subscriber;
    }

    [Test]
    public void FailedNotificationLeavesTheAppliedOutputAlone()
    {
        var target = new Switch(initialState: true);
        var latch = new Latch(target);

        Assert.That(target.IsOn, Is.False);

        latch.Changed += _ => throw new ApplicationException();

        Assert.Throws<ApplicationException>(() => latch.Acquire());
        Assert.That(target.IsOn, Is.True);
        Assert.Throws<InvalidOperationException>(() => _ = latch.IsOn);
    }
}
