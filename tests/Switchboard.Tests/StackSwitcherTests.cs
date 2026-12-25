namespace Macaron.Switchboard.Tests;

public sealed class StackSwitcherTests
{
    [Test]
    public void EnsureOnTopMovesOnlyTheSpecifiedInstanceAndPreservesTheRest()
    {
        var first = new string('a', 1);
        var second = new string('a', 1);
        var third = new string('c', 1);
        var log = new List<(string Item, bool IsOn)>();
        var stack = new StackSwitcher<string>(
            setOn: (item, isOn) => log.Add((item, isOn)),
            capacity: 1
        );

        stack.Push(first);
        stack.Push(second);
        stack.EnsureOnTop(third);
        log.Clear();

        stack.EnsureOnTop(first);
        stack.EnsureOnTop(first);

        Assert.That(stack.Count, Is.EqualTo(3));
        Assert.That(stack.Selected, Is.SameAs(first));
        Assert.That(stack.IsSelected(first), Is.True);
        Assert.That(stack.IsSelected(second), Is.False);

        Assert.That(log, Has.Count.EqualTo(2));
        Assert.That(log[0].Item, Is.SameAs(third));
        Assert.That(log[0].IsOn, Is.False);
        Assert.That(log[1].Item, Is.SameAs(first));
        Assert.That(log[1].IsOn, Is.True);

        var top = stack.Pop();
        var middle = stack.Pop();
        var bottom = stack.Pop();

        Assert.That(top, Is.SameAs(first));
        Assert.That(middle, Is.SameAs(third));
        Assert.That(bottom, Is.SameAs(second));
    }

    [Test]
    public void EqualUnregisteredInstanceDoesNotMatchTheStackUntilAdded()
    {
        var first = new string('a', 1);
        var second = new string('a', 1);
        var stack = new StackSwitcher<string>(setOn: static (_, _) => { });

        stack.EnsureOnTop(first);

        Assert.That(stack.Contains(second), Is.False);
        Assert.That(stack.IsSelected(second), Is.False);

        var removedBeforeAdding = stack.Remove(second);

        Assert.That(removedBeforeAdding, Is.False);

        stack.EnsureOnTop(second);

        Assert.That(stack.Count, Is.EqualTo(2));
        Assert.That(stack.Selected, Is.SameAs(second));

        var removedFirst = stack.Remove(first);

        Assert.That(removedFirst, Is.True);
        Assert.That(stack.Contains(first), Is.False);
        Assert.That(stack.Selected, Is.SameAs(second));
    }

    [Test]
    public void RemovingTheMiddleItemKeepsTheTopSelectedUntilItIsRemoved()
    {
        var bottom = new string('a', 1);
        var middle = new string('b', 1);
        var top = new string('c', 1);
        var log = new List<(string Item, bool IsOn)>();
        var stack = new StackSwitcher<string>(setOn: (item, isOn) => log.Add((item, isOn)));

        stack.Push(bottom);
        stack.Push(middle);
        stack.Push(top);
        log.Clear();

        var removedMiddle = stack.Remove(middle);

        Assert.That(removedMiddle, Is.True);
        Assert.That(stack.Contains(middle), Is.False);

        var removedAgain = stack.Remove(middle);

        Assert.That(removedAgain, Is.False);
        Assert.That(stack.Selected, Is.SameAs(top));
        Assert.That(log, Is.Empty);

        var removedTop = stack.Remove(top);

        Assert.That(removedTop, Is.True);
        Assert.That(stack.Selected, Is.SameAs(bottom));
    }

    [Test]
    public void ClearOnlyTurnsOffTheTopAndDoesNothingWhenEmpty()
    {
        var log = new List<(string Item, bool IsOn)>();
        var stack = new StackSwitcher<string>(setOn: (item, isOn) => log.Add((item, isOn)));

        stack.Push("bottom");
        stack.Push("top");
        log.Clear();

        stack.Clear();
        stack.Clear();

        Assert.That(stack.Count, Is.Zero);
        Assert.That(log, Is.EqualTo([("top", false)]));
    }

    [Test]
    public void NegativeCapacityIsRejected()
    {
        var setOn = Switchable.SetOn;

        Assert.Throws<ArgumentOutOfRangeException>(() => new StackSwitcher<Switch>(setOn, capacity: -1));
    }

    [Test]
    public void EmptyPopAndTryPopLeaveTheStackUsable()
    {
        var stack = new StackSwitcher<Switch>(setOn: Switchable.SetOn);
        var item = new Switch();

        Assert.Throws<InvalidOperationException>(() => stack.Pop());

        var popped = stack.TryPop(out var missing);

        Assert.That(popped, Is.False);
        Assert.That(missing, Is.Null);

        stack.Push(item);

        Assert.That(stack.Selected, Is.SameAs(item));
    }

    [Test]
    public void DuplicatePushLeavesTheOriginalItemAvailableToTryPop()
    {
        var stack = new StackSwitcher<Switch>(setOn: Switchable.SetOn);
        var item = new Switch();

        stack.Push(item);

        Assert.Throws<InvalidOperationException>(() => stack.Push(item));

        var popped = stack.TryPop(out var removed);

        Assert.That(popped, Is.True);
        Assert.That(removed, Is.SameAs(item));
        Assert.That(item.IsOn, Is.False);
    }

    [Test]
    public void LastPopExposesAnEmptyStackButRejectsAnotherTryPop()
    {
        var stack = new StackSwitcher<Switch>(setOn: Switchable.SetOn);
        var item = new Switch();
        var observed = false;

        stack.Push(item);
        item.Changed += isOn =>
        {
            observed = true;

            Assert.That(isOn, Is.False);
            Assert.That(stack.Selected, Is.Null);
            Assert.That(stack.Count, Is.Zero);
            Assert.That(stack.Contains(item), Is.False);
            Assert.Throws<InvalidOperationException>(() => stack.TryPop(out _));
        };

        stack.Pop();

        Assert.That(observed, Is.True);
    }

    [Test]
    public void StackOperationsSkipUserDefinedEquality()
    {
        var first = new ItemWithThrowingEquality();
        var second = new ItemWithThrowingEquality();
        var stack = new StackSwitcher<ItemWithThrowingEquality>(setOn: static (_, _) => { });

        stack.Push(first);
        stack.Push(second);
        stack.EnsureOnTop(first);

        Assert.That(stack.Contains(second), Is.True);
        Assert.That(stack.IsSelected(first), Is.True);

        var removed = stack.Remove(second);

        Assert.That(removed, Is.True);
        Assert.That(stack.Count, Is.EqualTo(1));
    }

    [Test]
    public void FailedOffPreventsEnablingTheNextItem()
    {
        var stack = new StackSwitcher<Switch>(setOn: Switchable.SetOn);
        var first = new Switch();
        var second = new Switch();

        stack.Push(first);
        first.Changed += _ => throw new ApplicationException();

        Assert.Throws<ApplicationException>(() => stack.Push(second));
        Assert.That(second.IsOn, Is.False);
        Assert.Throws<InvalidOperationException>(() => _ = stack.Selected);
    }
}
