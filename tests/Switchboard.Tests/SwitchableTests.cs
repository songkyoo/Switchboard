using System.Collections.Immutable;

namespace Macaron.Switchboard.Tests;

public sealed class SwitchableTests
{
    [Test]
    public void AdaptersForwardEveryInputIncludingRepeats()
    {
        var log = new List<bool>();
        var adapters = new[]
        {
            Switchable.Of(setOn: log.Add),
            Switchable.Of(on: () => log.Add(true), off: () => log.Add(false)),
            Switchable.Of(target: log, setOn: static (list, isOn) => list.Add(isOn)),
            Switchable.Of(
                target: (log, on: true, off: false),
                on: static data => data.log.Add(data.on),
                off: static data => data.log.Add(data.off)
            )
        };

        foreach (var adapter in adapters)
        {
            Assert.That(log, Is.Empty);

            var inverted = adapter.Invert();

            inverted.SetOn(isOn: false);
            inverted.SetOn(isOn: false);
            inverted.SetOn(isOn: true);

            Assert.That(log, Is.EqualTo([true, true, false]));

            log.Clear();
        }
    }

    [Test]
    public void DistinctUsesItsOwnInitialInputAndRejectsReentryBeforeFiltering()
    {
        var log = new List<bool>();
        ISwitchable? input = null;
        var target = Switchable.Of(
            setOn: isOn =>
            {
                log.Add(isOn);
                Assert.Throws<InvalidOperationException>(() => input!.SetOn(isOn: !isOn));
            }
        );

        input = target.Invert().Distinct(initialState: false);

        input.SetOn(isOn: false);
        input.SetOn(isOn: true);
        input.SetOn(isOn: true);
        input.SetOn(isOn: false);

        Assert.That(log, Is.EqualTo([false, true]));
    }

    [Test]
    public void EveryFixedCombineOverloadPreservesMultiplicity()
    {
        for (var count = 2; count <= FixedArity.MaxCount; count++)
        {
            var outputs = Enumerable.Range(start: 0, count)
                .Select(_ => new List<bool>())
                .ToArray();

            outputs[^1] = outputs[0];

            var targets = outputs.Select(log => Switchable.Of(setOn: log.Add)).ToArray();
            var direct = FixedArity.Combine(items: targets);
            var custom = FixedArity.Combine(items: outputs, setOn: static (log, isOn) => log.Add(isOn));

            direct.SetOn(isOn: true);
            custom.SetOn(isOn: false);

            Assert.That(outputs[0], Is.EqualTo([true, true, false, false]));

            for (var index = 1; index < count - 1; index++)
            {
                Assert.That(outputs[index], Is.EqualTo([true, false]));
            }
        }
    }

    [Test]
    public void DynamicCombineAllowsEmptySingletonAndRepeatedTargets()
    {
        var log = new List<bool>();
        var target = Switchable.Of(setOn: log.Add);
        var empty = Switchable.Combine(targets: ImmutableArray<Switch>.Empty);
        var singleton = Switchable.Combine(targets: ImmutableArray.Create(target));
        var repeated = Switchable.Combine(
            targets: ImmutableArray.Create(log, log),
            setOn: static (list, isOn) => list.Add(isOn)
        );

        empty.SetOn(isOn: true);
        singleton.SetOn(isOn: false);
        repeated.SetOn(isOn: true);

        Assert.That(log, Is.EqualTo([false, true, true]));
    }

    [Test]
    public void DynamicCombineRejectsUninitializedTargets()
    {
        ImmutableArray<Switch> targets = default;

        Assert.Throws<ArgumentException>(() => Switchable.Combine(targets));
    }

    [Test]
    public void FixedCombineAcceptsDifferentImplementationsAndDoesNotApplyAtCreation()
    {
        var first = new Switch(initialState: true);
        var second = new Switch();
        var group = Switchable.Combine(first, second.Invert());

        Assert.That(first.IsOn, Is.True);
        Assert.That(second.IsOn, Is.False);

        group.SetOn(isOn: false);

        Assert.That(first.IsOn, Is.False);
        Assert.That(second.IsOn, Is.True);
    }

    [Test]
    public void CaughtReentryThroughTwoInversionsFaultsBothWrappersButNotTheTarget()
    {
        var target = new Switch();
        var inverted = target.Invert();
        var originalDirection = inverted.Invert();

        target.Changed += isOn =>
        {
            if (isOn)
            {
                Assert.Throws<InvalidOperationException>(() => originalDirection.SetOn(isOn));
            }
        };

        target.SetOn(isOn: true);
        target.SetOn(isOn: false);

        Assert.That(target.IsOn, Is.False);
        Assert.Throws<InvalidOperationException>(() => inverted.SetOn(isOn: true));
        Assert.Throws<InvalidOperationException>(() => originalDirection.SetOn(isOn: false));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void AFailedGroupStopsAtTheFirstExceptionAndRejectsFurtherCalls(bool fixedArity)
    {
        var calls = 0;

        Action<bool> fail = _ =>
        {
            calls++;

            throw new ApplicationException();
        };

        var first = Switchable.Of(setOn: fail);
        var second = Switchable.Of(setOn: fail);
        var group = fixedArity
            ? Switchable.Combine(first, second)
            : Switchable.Combine<ISwitchable>(targets: [first, second]);

        Assert.Throws<ApplicationException>(() => group.SetOn(isOn: true));

        Assert.That(calls, Is.EqualTo(1));
        Assert.Throws<InvalidOperationException>(() => group.SetOn(isOn: false));
    }
}
