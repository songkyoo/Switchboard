using System.Collections.Immutable;

namespace Macaron.Switchboard.Tests;

public sealed class SwitcherTests
{
    [Test]
    public void InvalidInitialIndexIsRejectedBeforeAnyOutput()
    {
        var items = ImmutableArray.Create("a", "b", "c");
        var log = new List<(string Item, bool IsOn)>();
        Action<string, bool> setOn = (item, isOn) => log.Add((item, isOn));

        Assert.Throws<ArgumentOutOfRangeException>(() => new Switcher<string>(items, setOn, initialIndex: 3));
        Assert.That(log, Is.Empty);
    }

    [Test]
    public void InitialSelectionTurnsOnTheSelectedItemLast()
    {
        var items = ImmutableArray.Create("a", "b", "c");
        var log = new List<(string Item, bool IsOn)>();
        Action<string, bool> setOn = (item, isOn) => log.Add((item, isOn));

        _ = new Switcher<string>(items, setOn, initialIndex: 1);

        Assert.That(log[^1], Is.EqualTo(("b", true)));
        Assert.That(log, Is.EquivalentTo([("a", false), ("c", false), ("b", true)]));
    }

    [Test]
    public void ReselectingAndClearingTwiceOnlyTurnsOffTheSelectionOnce()
    {
        var items = ImmutableArray.Create("a", "b", "c");
        var log = new List<(string Item, bool IsOn)>();
        Action<string, bool> setOn = (item, isOn) => log.Add((item, isOn));
        var switcher = new Switcher<string>(items, setOn, initialIndex: 1);
        log.Clear();

        switcher.Select(item: items[1]);
        switcher.Select(index: 1);
        switcher.ClearSelection();
        switcher.ClearSelection();

        Assert.That(log, Is.EqualTo([("b", false)]));
        Assert.That(switcher.Selected, Is.Null);
        Assert.That(switcher.SelectedIndex, Is.Null);
    }

    [Test]
    public void OldOutputSeesNewSelectionBeforeTheNewOutputIsOn()
    {
        var first = new Switch();
        var second = new Switch();
        var items = ImmutableArray.Create(first, second);
        var switcher = new Switcher<Switch>(items, setOn: Switchable.SetOn, initialIndex: 0);
        var observed = false;

        first.Changed += _ =>
        {
            observed = true;

            Assert.That(first.IsOn, Is.False);
            Assert.That(second.IsOn, Is.False);
            Assert.That(switcher.Selected, Is.SameAs(second));
            Assert.That(switcher.IsSelected(index: 1), Is.True);
            Assert.Throws<InvalidOperationException>(() => switcher.Select(index: -1));
            Assert.Throws<InvalidOperationException>(() => switcher.ClearSelection());
        };

        switcher.Select(second);

        Assert.That(observed, Is.True);
        Assert.That(second.IsOn, Is.True);
    }

    [Test]
    public void SelectingAnEqualButDistinctInstanceSwitchesOutputs()
    {
        var first = new string('a', 1);
        var second = new string('a', 1);
        var items = ImmutableArray.Create(first, second);
        var log = new List<(string Item, bool IsOn)>();
        Action<string, bool> setOn = (item, isOn) => log.Add((item, isOn));
        var switcher = new Switcher<string>(items, setOn, initialIndex: 0);
        log.Clear();

        switcher.Select(second);

        Assert.That(switcher.Selected, Is.SameAs(second));
        Assert.That(switcher.SelectedIndex, Is.EqualTo(1));
        Assert.That(switcher.IsSelected(first), Is.False);
        Assert.That(switcher.IsSelected(second), Is.True);

        Assert.That(log, Has.Count.EqualTo(2));
        Assert.That(log[0].Item, Is.SameAs(first));
        Assert.That(log[0].IsOn, Is.False);
        Assert.That(log[1].Item, Is.SameAs(second));
        Assert.That(log[1].IsOn, Is.True);
    }

    [Test]
    public void EqualUnregisteredInstanceCannotSelectTheRegisteredItem()
    {
        var registered = new string('a', 1);
        var unregistered = new string('a', 1);
        var items = ImmutableArray.Create(registered);
        var switcher = new Switcher<string>(items, setOn: static (_, _) => { });

        Assert.Throws<ArgumentException>(() => switcher.Select(unregistered));
        Assert.That(switcher.Selected, Is.Null);

        switcher.Select(registered);

        Assert.That(switcher.IsSelected(unregistered), Is.False);
        Assert.That(switcher.Selected, Is.SameAs(registered));
    }

    [Test]
    public void SelectingAndQueryingItemsSkipUserDefinedEquality()
    {
        var first = new ItemWithThrowingEquality();
        var second = new ItemWithThrowingEquality();
        var items = ImmutableArray.Create(first, second);
        var switcher = new Switcher<ItemWithThrowingEquality>(items, setOn: static (_, _) => { });

        switcher.Select(second);

        Assert.That(switcher.IsSelected(first), Is.False);
        Assert.That(switcher.IsSelected(second), Is.True);
    }

    [Test]
    public void UninitializedItemsAreRejected()
    {
        var setOn = Switchable.SetOn;

        Assert.Throws<ArgumentException>(() => new Switcher<Switch>(items: default, setOn));
    }

    [Test]
    public void EmptyItemsAllowClearingButRejectSelection()
    {
        var items = ImmutableArray<Switch>.Empty;
        var empty = new Switcher<Switch>(items, setOn: Switchable.SetOn);
        var item = new Switch();

        Assert.That(empty.IsSelected(item), Is.False);
        Assert.Throws<ArgumentException>(() => empty.Select(item));
        Assert.Throws<ArgumentOutOfRangeException>(() => empty.IsSelected(index: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => empty.Select(index: -1));

        empty.ClearSelection();

        Assert.That(empty.Selected, Is.Null);
    }

    [Test]
    public void FailedOffLeavesTheNextItemOffAndFaultsTheSwitcher()
    {
        var first = new Switch();
        var second = new Switch();
        var items = ImmutableArray.Create(first, second);
        var switcher = new Switcher<Switch>(items, setOn: Switchable.SetOn, initialIndex: 0);
        first.Changed += _ => throw new ApplicationException();

        Assert.Throws<ApplicationException>(() => switcher.Select(second));

        Assert.That(second.IsOn, Is.False);
        Assert.Throws<InvalidOperationException>(() => _ = switcher.Items);
        Assert.Throws<InvalidOperationException>(() => _ = switcher.Selected);
        Assert.Throws<InvalidOperationException>(() => switcher.Select(index: -1));
    }

    [Test]
    public void FailedOnLeavesThePreviousItemOffAndFaultsTheSwitcher()
    {
        var first = new Switch();
        var second = new Switch();
        var items = ImmutableArray.Create(first, second);
        var switcher = new Switcher<Switch>(items, setOn: Switchable.SetOn, initialIndex: 0);
        second.Changed += _ => throw new ApplicationException();

        Assert.Throws<ApplicationException>(() => switcher.Select(second));

        Assert.That(first.IsOn, Is.False);
        Assert.Throws<InvalidOperationException>(() => _ = switcher.Items);
        Assert.Throws<InvalidOperationException>(() => _ = switcher.Selected);
        Assert.Throws<InvalidOperationException>(() => switcher.Select(index: -1));
    }
}
