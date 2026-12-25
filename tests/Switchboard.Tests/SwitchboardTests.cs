using System.Collections.Immutable;

namespace Macaron.Switchboard.Tests;

public sealed class SwitchboardTests
{
    [Test]
    public void ShopPreemptsHomeUntilBlockedAndReturnsAfterTheLastRelease()
    {
        var shop = new Switch();
        var home = new Switch();
        var items = ImmutableArray.Create(shop, home);
        var screens = new PrioritySwitcher<Switch>(items, setOn: Switchable.SetOn);

        screens.Request(home);

        var shopRequest = screens.CreatePort(shop);
        var (permitted, unblocked) = Gate.All(target: shopRequest);
        var blockers = new Latch(target: unblocked.Invert());

        Assert.That(screens.Selected, Is.SameAs(home));

        permitted.SetOn(isOn: true);

        Assert.That(screens.Selected, Is.SameAs(shop));
        Assert.That(home.IsOn, Is.False);

        using (blockers.Acquire())
        {
            using (blockers.Acquire())
            {
                Assert.That(screens.Selected, Is.SameAs(home));
                Assert.That(screens.IsRequested(shop), Is.False);
            }

            Assert.That(home.IsOn, Is.True);
        }

        Assert.That(screens.Selected, Is.SameAs(shop));
        Assert.That(screens.IsRequested(home), Is.True);
        Assert.That(shop.IsOn, Is.True);
    }

    [Test]
    public void EscapingFailureFaultsTheDelegationChainAndLeavesOtherTargetsUsable()
    {
        var failure = new ApplicationException();
        var broken = new Switch();
        var other = new Switch();

        broken.Changed += _ => throw failure;

        var combined = Switchable.Combine(broken, other);
        var input = combined.Distinct(initialState: false);

        var thrown = Assert.Throws<ApplicationException>(() => input.SetOn(isOn: true));

        Assert.That(thrown, Is.SameAs(failure));
        Assert.Throws<InvalidOperationException>(() => _ = broken.IsOn);
        Assert.Throws<InvalidOperationException>(() => combined.SetOn(isOn: false));
        Assert.Throws<InvalidOperationException>(() => input.SetOn(isOn: true));

        other.SetOn(isOn: true);

        Assert.That(other.IsOn, Is.True);
    }
}
