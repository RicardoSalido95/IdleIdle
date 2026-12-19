using IdleIdle.Core.Economy;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Economy
{
    public sealed class WalletTests
    {
        [Test]
        public void Add_IncreasesGoldAndRaisesEvent()
        {
            var events = new GameEvents();
            double reported = -1d;
            events.GoldChanged += gold => reported = gold;
            var wallet = new Wallet(events);

            wallet.Add(15d);

            Assert.That(wallet.Gold, Is.EqualTo(15d));
            Assert.That(reported, Is.EqualTo(15d));
        }

        [TestCase(0d)]
        [TestCase(-5d)]
        public void Add_NonPositive_IsIgnored(double amount)
        {
            var wallet = new Wallet(new GameEvents());
            wallet.Add(amount);
            Assert.That(wallet.Gold, Is.EqualTo(0d));
        }

        [Test]
        public void TrySpend_NotEnoughGold_FailsWithoutChange()
        {
            var wallet = new Wallet(new GameEvents());
            wallet.Add(5d);

            Assert.That(wallet.TrySpend(10d), Is.False);
            Assert.That(wallet.Gold, Is.EqualTo(5d));
        }

        [Test]
        public void TrySpend_EnoughGold_Subtracts()
        {
            var wallet = new Wallet(new GameEvents());
            wallet.Add(15d);

            Assert.That(wallet.TrySpend(10d), Is.True);
            Assert.That(wallet.Gold, Is.EqualTo(5d));
        }
    }
}
