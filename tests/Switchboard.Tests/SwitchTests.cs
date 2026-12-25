namespace Macaron.Switchboard.Tests;

public sealed class SwitchTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void OnlyChangesNotifyAndExposeTheNewValue(bool initialState)
    {
        var target = new Switch(initialState);
        var changes = new List<bool>();

        target.Changed += isOn =>
        {
            Assert.That(target.IsOn, Is.EqualTo(isOn));
            changes.Add(isOn);
        };

        target.SetOn(isOn: initialState);
        target.SetOn(isOn: !initialState);
        target.SetOn(isOn: !initialState);

        Assert.That(changes, Is.EqualTo([!initialState]));
    }

    [Test]
    public void SubscriptionChangesTakeEffectOnTheNextNotification()
    {
        var target = new Switch();
        var log = new List<string>();
        Action<bool> original = _ => log.Add("original");
        Action<bool> replacement = _ => log.Add("replacement");

        target.Changed += _ =>
        {
            target.Changed -= original;
            target.Changed += replacement;
        };
        target.Changed += original;

        target.SetOn(isOn: true);
        target.SetOn(isOn: false);

        Assert.That(log, Is.EqualTo(["original", "replacement"]));
    }

    [Test]
    public void CatchingEvenANoOpReentryKeepsTheOuterSwitchUsable()
    {
        var target = new Switch();

        target.Changed += isOn =>
        {
            Assert.Throws<InvalidOperationException>(() => target.SetOn(isOn));
        };

        target.SetOn(isOn: true);
        target.SetOn(isOn: false);

        Assert.That(target.IsOn, Is.False);
    }

    [Test]
    public void UnhandledSubscriberFailureStopsNotificationButAllowsUnsubscription()
    {
        var target = new Switch();
        var failure = new ApplicationException();
        Action<bool> subscriber = _ => throw failure;
        var notified = false;

        target.Changed += subscriber;
        target.Changed += _ => notified = true;

        var thrown = Assert.Throws<ApplicationException>(() => target.SetOn(isOn: true));

        Assert.That(thrown, Is.SameAs(failure));
        Assert.That(notified, Is.False);
        Assert.Throws<InvalidOperationException>(() => _ = target.IsOn);
        Assert.Throws<InvalidOperationException>(() => target.Changed += subscriber);
        Assert.Throws<InvalidOperationException>(() => target.SetOn(isOn: false));

        target.Changed -= subscriber;
    }
}
