using System.Collections.Immutable;

namespace Macaron.Switchboard.Tests;

public sealed class GateTests
{
    [Test]
    public void FactoryIsLazyAndEachUseHasIndependentPorts()
    {
        var log = new List<bool>();
        var target = Switchable.Of(setOn: log.Add);
        var factory = Gate.All(target);
        var copy = factory;

        Assert.That(log, Is.Empty);

        var (first, second) = factory;
        var (otherFirst, otherSecond) = copy;

        first.SetOn(isOn: true);
        otherSecond.SetOn(isOn: true);

        Assert.That(log, Is.EqualTo([false, false]));

        second.SetOn(isOn: true);
        otherFirst.SetOn(isOn: true);

        Assert.That(log, Is.EqualTo([false, false, true, true]));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void EachInitialValueBelongsToTheCorrespondingPort(bool fixedArity)
    {
        var minimumPortCount = fixedArity ? 2 : 1;

        for (var portCount = minimumPortCount; portCount <= FixedArity.MaxCount; portCount++)
        {
            for (var activeIndex = 0; activeIndex < portCount; activeIndex++)
            {
                var log = new List<bool>();
                var target = Switchable.Of(setOn: log.Add);
                var factory = Gate.Exactly(target, count: 1);
                var initialStates = new bool[portCount];
                initialStates[activeIndex] = true;

                IReadOnlyList<ISwitchable> ports = fixedArity
                    ? FixedArity.WithInitialStates(factory, initialStates)
                    : factory.WithInitialStates(initialStates: [.. initialStates]);

                Assert.That(ports.Count, Is.EqualTo(portCount));

                ports[activeIndex].SetOn(isOn: true);
                ports[activeIndex].SetOn(isOn: false);

                Assert.That(log, Is.EqualTo([true, false]));
            }
        }
    }

    [Test]
    public void BothFactoryTagsDeconstructIntoIndependentInputsOfEveryArity()
    {
        for (var portCount = 2; portCount <= FixedArity.MaxCount; portCount++)
        {
            var log = new List<bool>();
            var target = Switchable.Of(setOn: log.Add);
            var initiallyOff = FixedArity.Deconstruct(factory: Gate.All(target), portCount);
            var initiallyOn = FixedArity.Deconstruct(factory: Gate.Any(target, initialState: true), portCount);

            foreach (var port in initiallyOff)
            {
                port.SetOn(isOn: true);
            }

            foreach (var port in initiallyOn)
            {
                port.SetOn(isOn: false);
            }

            Assert.That(log, Is.EqualTo([false, true, true, false]));
        }
    }

    [Test]
    public void LargestDeconstructionUsesEveryPort()
    {
        var target = new Switch();
        var ports = FixedArity.Deconstruct(factory: Gate.All(target), portCount: FixedArity.MaxCount);

        foreach (var port in ports)
        {
            port.SetOn(isOn: true);
        }

        Assert.That(target.IsOn, Is.True);
    }

    [Test]
    public void ZeroPortsStillApplyOneOutputForEachOperation()
    {
        var log = new List<bool>();
        var target = Switchable.Of(setOn: log.Add);

        var empty = Gate.All(target).CreatePorts(portCount: 0);
        Gate.Any(target).CreatePorts(portCount: 0);
        Gate.None(target).CreatePorts(portCount: 0);
        Gate.Exactly(target, count: 1).CreatePorts(portCount: 0);
        Gate.AtLeast(target, minimum: 0).CreatePorts(portCount: 0);
        Gate.AtMost(target, maximum: 3).CreatePorts(portCount: 0);
        Gate.Between(target, minimum: 1, maximum: 2).WithInitialStates(initialStates: ImmutableArray<bool>.Empty);

        Assert.That(empty.IsEmpty, Is.True);
        Assert.That(log, Is.EqualTo([true, false, true, false, true, true, false]));
    }

    [Test]
    public void NoneWithOneInitiallyOnPortTurnsOnWhenThePortTurnsOff()
    {
        var log = new List<bool>();
        var target = Switchable.Of(setOn: log.Add);
        var ports = Gate.None(target, initialState: true).CreatePorts(portCount: 1);

        ports[0].SetOn(isOn: false);

        Assert.That(log, Is.EqualTo([false, true]));
    }

    [Test]
    public void AtLeastStaysOffWhenTheMinimumExceedsThePortCount()
    {
        var log = new List<bool>();
        var target = Switchable.Of(setOn: log.Add);
        var (first, second) = Gate.AtLeast(target, minimum: 3, initialState: true);

        first.SetOn(isOn: false);
        second.SetOn(isOn: false);

        Assert.That(log, Is.EqualTo([false]));
    }

    [Test]
    public void AtMostStaysOnWhenTheMaximumExceedsThePortCount()
    {
        var log = new List<bool>();
        var target = Switchable.Of(setOn: log.Add);
        var (first, second) = Gate.AtMost(target, maximum: 3, initialState: false);

        first.SetOn(isOn: true);
        second.SetOn(isOn: true);

        Assert.That(log, Is.EqualTo([true]));
    }

    [Test]
    public void BetweenOnlyEmitsWhenCrossingEitherInclusiveBoundary()
    {
        var log = new List<bool>();
        var target = Switchable.Of(setOn: log.Add);
        var factory = Gate.Between(target, minimum: 1, maximum: 2, initialState: true);
        var ports = factory.CreatePorts(portCount: 3);

        foreach (var port in ports)
        {
            port.SetOn(isOn: false);
            port.SetOn(isOn: false);
        }

        foreach (var port in ports)
        {
            port.SetOn(isOn: true);
        }

        Assert.That(log, Is.EqualTo([false, true, false, true, false]));
    }

    [Test]
    public void NegativeBoundsAreRejectedBeforeApplication()
    {
        var target = Switchable.Of(setOn: _ => Assert.Fail());

        Assert.Throws<ArgumentOutOfRangeException>(() => Gate.Exactly(target, count: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Gate.AtLeast(target, minimum: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Gate.AtMost(target, maximum: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Gate.Between(target, minimum: -1, maximum: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Gate.Between(target, minimum: 0, maximum: -1));
    }

    [Test]
    public void BetweenRejectsReversedBoundsBeforeApplication()
    {
        var target = Switchable.Of(setOn: _ => Assert.Fail());

        Assert.Throws<ArgumentException>(() => Gate.Between(target, minimum: 2, maximum: 1));
    }

    [Test]
    public void InvalidPortInputsAreRejectedBeforeApplication()
    {
        var target = Switchable.Of(setOn: _ => Assert.Fail());
        var factory = Gate.Any(target);

        Assert.Throws<ArgumentOutOfRangeException>(() => factory.CreatePorts(portCount: -1));
        Assert.Throws<ArgumentException>(() => factory.WithInitialStates(initialStates: default));
    }

    [Test]
    public void UninitializedFactoryRejectsEveryPortCreationPath()
    {
        GateFactory<Gate.Unspecified> invalid = default;

        Assert.Throws<InvalidOperationException>(() => invalid.CreatePorts(portCount: 0));
        Assert.Throws<InvalidOperationException>(() => invalid.Deconstruct(out _, out _));
        Assert.Throws<InvalidOperationException>(() => invalid.WithInitialStates(true, false));
    }

    [Test]
    public void InitialApplicationFailureDoesNotReplaceExistingOutParameters()
    {
        var failure = new ApplicationException();
        var target = Switchable.Of(setOn: _ => throw failure);
        var factory = Gate.All(target);
        ISwitchable port1 = new Switch();
        ISwitchable port2 = new Switch();
        var originalFirst = port1;
        var originalSecond = port2;

        var thrown = Assert.Throws<ApplicationException>(() => factory.Deconstruct(out port1, out port2));

        Assert.That(thrown, Is.SameAs(failure));
        Assert.That(port1, Is.SameAs(originalFirst));
        Assert.That(port2, Is.SameAs(originalSecond));
    }

    [Test]
    public void SiblingReentryIsRejectedEvenWhenTheValueWouldNotChange()
    {
        ISwitchable? sibling = null;
        var target = Switchable.Of(
            setOn: isOn =>
            {
                if (isOn)
                {
                    Assert.Throws<InvalidOperationException>(() => sibling!.SetOn(isOn: false));
                }
            }
        );

        var (first, second) = Gate.Any(target);
        sibling = second;

        first.SetOn(isOn: true);
        first.SetOn(isOn: false);
        second.SetOn(isOn: true);
    }

    [Test]
    public void OutputFailureFaultsEveryPort()
    {
        var target = Switchable.Of(on: () => throw new ApplicationException(), off: () => { });
        var (first, second) = Gate.Any(target);

        Assert.Throws<ApplicationException>(() => first.SetOn(isOn: true));
        Assert.Throws<InvalidOperationException>(() => second.SetOn(isOn: false));
        Assert.Throws<InvalidOperationException>(() => first.SetOn(isOn: true));
    }
}
