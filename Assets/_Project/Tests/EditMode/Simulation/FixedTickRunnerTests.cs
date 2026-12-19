using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Simulation
{
    public sealed class FixedTickRunnerTests
    {
        private const float Step = 0.1f;
        private const float Tolerance = 0.0001f;

        [Test]
        public void Advance_LessThanOneStep_RunsNoTick()
        {
            var runner = new FixedTickRunner(Step, 10);
            Assert.That(runner.Advance(0.05f), Is.EqualTo(0));
            Assert.That(runner.Alpha, Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void Advance_AccumulatesAcrossFrames()
        {
            var runner = new FixedTickRunner(Step, 10);
            runner.Advance(0.06f);
            Assert.That(runner.Advance(0.06f), Is.EqualTo(1));
            Assert.That(runner.Alpha, Is.EqualTo(0.2f).Within(Tolerance));
        }

        [Test]
        public void Advance_LongFrame_IsCappedAndBacklogDropped()
        {
            var runner = new FixedTickRunner(Step, 3);
            Assert.That(runner.Advance(10f), Is.EqualTo(3));
            Assert.That(runner.Alpha, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(runner.Advance(0.05f), Is.EqualTo(0));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void Advance_NonPositiveDelta_RunsNoTick(float delta)
        {
            var runner = new FixedTickRunner(Step, 10);
            Assert.That(runner.Advance(delta), Is.EqualTo(0));
        }
    }
}
