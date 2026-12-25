using System.Collections.Immutable;

namespace Macaron.Switchboard.Tests;

public sealed class PrioritySwitcherTests
{
    #region Types
    private sealed class ItemConvertibleToInt
    {
        public static implicit operator int(ItemConvertibleToInt item)
        {
            return 1;
        }
    }
    #endregion

    #region Methods
    [Test]
    public void IsRequestedPrefersTheItemOverItsImplicitConversionToAnIndex()
    {
        var first = new ItemConvertibleToInt();
        var second = new ItemConvertibleToInt();
        var items = ImmutableArray.Create(first, second);
        var switcher = new PrioritySwitcher<ItemConvertibleToInt>(items, setOn: static (_, _) => { });

        switcher.Request(first);

        Assert.That(switcher.IsRequested(index: 1), Is.False);
        Assert.That(switcher.IsRequested(item: first), Is.True);
        Assert.That(switcher.IsRequested(first), Is.True);
    }

    [TestCase(1)]
    [TestCase(63)]
    [TestCase(64)]
    [TestCase(65)]
    [TestCase(128)]
    [TestCase(193)]
    public void PendingRequestsSurviveWordBoundariesAndClearTogether(int count)
    {
        var items = Enumerable.Range(start: 0, count)
            .Select(_ => new Switch())
            .ToImmutableArray();
        var switcher = new PrioritySwitcher<Switch>(items, setOn: Switchable.SetOn);

        var candidates = new[] { 0, 1, 63, 64, 65, 192, count - 1 };
        var indices = candidates
            .Where(index => index < count)
            .Distinct()
            .OrderBy(index => index)
            .ToArray();

        foreach (var index in indices.Reverse())
        {
            switcher.Request(index);
            switcher.Request(index);

            Assert.That(switcher.IsSelected(index), Is.True);
        }

        foreach (var index in indices)
        {
            Assert.That(switcher.SelectedIndex, Is.EqualTo(index));
            Assert.That(items[index].IsOn, Is.True);

            switcher.Withdraw(index);

            Assert.That(items[index].IsOn, Is.False);
        }

        Assert.That(switcher.SelectedIndex, Is.Null);

        foreach (var index in indices)
        {
            switcher.Request(index);
        }

        switcher.ClearRequests();

        Assert.That(switcher.Selected, Is.Null);

        foreach (var index in indices)
        {
            Assert.That(switcher.IsRequested(index), Is.False);
        }
    }

    [Test]
    public void EqualInstancesKeepIndependentRequestsAndPorts()
    {
        var high = new string('a', 1);
        var low = new string('a', 1);
        var items = ImmutableArray.Create(high, low);
        var switcher = new PrioritySwitcher<string>(items, setOn: static (_, _) => { });
        var lowPort = switcher.CreatePort(low);

        lowPort.SetOn(isOn: true);

        Assert.That(switcher.Selected, Is.SameAs(low));
        Assert.That(switcher.IsRequested(low), Is.True);
        Assert.That(switcher.IsRequested(high), Is.False);
        Assert.That(switcher.IsSelected(high), Is.False);

        switcher.Request(high);

        Assert.That(switcher.Selected, Is.SameAs(high));
        Assert.That(switcher.IsRequested(low), Is.True);
        Assert.That(switcher.IsSelected(low), Is.False);

        switcher.Withdraw(low);

        Assert.That(switcher.IsRequested(low), Is.False);
        Assert.That(switcher.Selected, Is.SameAs(high));

        switcher.Withdraw(high);

        Assert.That(switcher.Selected, Is.Null);
    }

    [Test]
    public void EqualUnregisteredInstanceCannotReadOrChangeTheRegisteredRequest()
    {
        var registered = new string('a', 1);
        var unregistered = new string('a', 1);
        var items = ImmutableArray.Create(registered);
        var switcher = new PrioritySwitcher<string>(items, setOn: static (_, _) => { });

        switcher.Request(registered);

        Assert.That(switcher.IsSelected(unregistered), Is.False);
        Assert.That(switcher.IsRequested(unregistered), Is.False);
        Assert.Throws<ArgumentException>(() => switcher.Request(unregistered));
        Assert.Throws<ArgumentException>(() => switcher.Withdraw(unregistered));
        Assert.Throws<ArgumentException>(() => switcher.CreatePort(unregistered));
        Assert.That(switcher.Selected, Is.SameAs(registered));
    }

    [Test]
    public void RequestsAndPortsSkipUserDefinedEquality()
    {
        var first = new ItemWithThrowingEquality();
        var second = new ItemWithThrowingEquality();
        var items = ImmutableArray.Create(first, second);
        var switcher = new PrioritySwitcher<ItemWithThrowingEquality>(items, setOn: static (_, _) => { });
        var port = switcher.CreatePort(second);

        switcher.Request(second);

        Assert.That(switcher.IsRequested(second), Is.True);
        Assert.That(switcher.IsSelected(first), Is.False);

        port.SetOn(isOn: false);

        Assert.That(switcher.IsRequested(second), Is.False);
    }

    [Test]
    public void DirectRequestsAndMultiplePortsUseOneFlag()
    {
        var high = new Switch(initialState: true);
        var low = new Switch(initialState: true);
        var items = ImmutableArray.Create(high, low);
        var switcher = new PrioritySwitcher<Switch>(items, setOn: Switchable.SetOn);
        var first = switcher.CreatePort(low);
        var second = switcher.CreatePort(index: 1);

        Assert.That(switcher.Selected, Is.Null);
        Assert.That(high.IsOn, Is.False);
        Assert.That(low.IsOn, Is.False);

        first.SetOn(isOn: true);
        switcher.Request(high);

        Assert.That(switcher.IsRequested(low), Is.True);
        Assert.That(switcher.IsSelected(low), Is.False);

        second.SetOn(isOn: false);
        switcher.Withdraw(high);

        Assert.That(switcher.Selected, Is.Null);

        switcher.Request(low);
        first.SetOn(isOn: false);

        Assert.That(switcher.IsRequested(low), Is.False);
    }

    [Test]
    public void RejectedNestedPortFaultsOnlyThatAdapterWhenCaught()
    {
        var item = new Switch();
        var items = ImmutableArray.Create(item);
        var switcher = new PrioritySwitcher<Switch>(items, setOn: Switchable.SetOn);
        ISwitchable? nested = null;

        item.Changed += isOn =>
        {
            if (!isOn)
            {
                return;
            }

            Assert.That(switcher.IsRequested(item), Is.True);

            nested = switcher.CreatePort(item);

            Assert.Throws<InvalidOperationException>(() => nested.SetOn(isOn));
        };

        switcher.Request(item);
        switcher.Withdraw(item);

        Assert.That(switcher.Selected, Is.Null);
        Assert.Throws<InvalidOperationException>(() => nested!.SetOn(isOn: false));
    }

    [Test]
    public void UninitializedItemsAreRejected()
    {
        var setOn = Switchable.SetOn;

        Assert.Throws<ArgumentException>(() => new PrioritySwitcher<Switch>(items: default, setOn));
    }

    [Test]
    public void EmptyItemsRejectRequestsAndPortsForUnregisteredItems()
    {
        var item = new Switch();
        var items = ImmutableArray<Switch>.Empty;
        var switcher = new PrioritySwitcher<Switch>(items, setOn: Switchable.SetOn);

        Assert.That(switcher.IsRequested(item), Is.False);
        Assert.That(switcher.IsSelected(item), Is.False);
        Assert.Throws<ArgumentException>(() => switcher.Request(item));
        Assert.Throws<ArgumentException>(() => switcher.CreatePort(item));

        switcher.ClearRequests();

        Assert.That(switcher.Selected, Is.Null);
    }

    [Test]
    public void EmptyItemsRejectIndexOperationsButAllowClearing()
    {
        var items = ImmutableArray<Switch>.Empty;
        var switcher = new PrioritySwitcher<Switch>(items, setOn: Switchable.SetOn);

        Assert.Throws<ArgumentOutOfRangeException>(() => switcher.CreatePort(index: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => switcher.IsSelected(index: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => switcher.IsRequested(index: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => switcher.Withdraw(index: 0));

        switcher.ClearRequests();

        Assert.That(switcher.Selected, Is.Null);
    }

    [Test]
    public void FailedApplicationRejectsEvenPortCreationAndPreviouslyValidReads()
    {
        var item = new Switch();
        var items = ImmutableArray.Create(item);
        var switcher = new PrioritySwitcher<Switch>(items, setOn: Switchable.SetOn);
        item.Changed += _ => throw new ApplicationException();

        Assert.Throws<ApplicationException>(() => switcher.Request(item));
        Assert.Throws<InvalidOperationException>(() => switcher.CreatePort(item));
        Assert.Throws<InvalidOperationException>(() => switcher.IsRequested(item));
        Assert.Throws<InvalidOperationException>(() => switcher.IsRequested(index: 0));
        Assert.Throws<InvalidOperationException>(() => switcher.ClearRequests());
    }
    #endregion
}
