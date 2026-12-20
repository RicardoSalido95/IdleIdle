using System;
using IdleIdle.Core.Simulation;
using IdleIdle.Save;
using NUnit.Framework;

namespace IdleIdle.Tests.Simulation
{
    /// <summary>Testes da velocidade do jogo (1x, 2x, 3x): limites, ciclo do botão, evento e save.</summary>
    public sealed class GameSpeedTests
    {
        [TestCase(-5, 1)]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(9, 3)]
        public void Clamp_KeepsBetweenNormalAndMax(int speed, int expected)
        {
            Assert.That(GameSpeed.Clamp(speed), Is.EqualTo(expected));
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        [TestCase(3, 1)]
        [TestCase(0, 2)]
        public void Next_CyclesOneTwoThree(int speed, int expected)
        {
            Assert.That(GameSpeed.Next(speed), Is.EqualTo(expected));
        }

        [Test]
        public void NewGame_StartsAtNormalSpeed()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), 1);

            Assert.That(simulation.World.GameSpeed, Is.EqualTo(GameSpeed.Normal));
        }

        [Test]
        public void CycleGameSpeed_RaisesTheEvent_OnlyWhenItChanges()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), 1);
            int lastSpeed = 0;
            int changes = 0;
            simulation.Events.GameSpeedChanged += speed => { lastSpeed = speed; changes++; };

            simulation.CycleGameSpeed();
            simulation.SetGameSpeed(2);
            simulation.SetGameSpeed(99);

            Assert.That(lastSpeed, Is.EqualTo(3));
            Assert.That(changes, Is.EqualTo(2), "2x repetido não avisa de novo");
        }

        [Test]
        public void Speed_GoesThroughTheSave_AndOldSavesLoadAtNormal()
        {
            var simulation = new GameSimulation(TestConfigs.Game(), 1);
            simulation.SetGameSpeed(3);
            SaveData data = SaveMapper.ToSaveData(simulation.CreateSnapshot(), DateTime.UtcNow);

            var loaded = new GameSimulation(TestConfigs.Game(), 1);
            loaded.Restore(SaveMapper.ToSnapshot(data));
            var old = new GameSimulation(TestConfigs.Game(), 1);
            old.Restore(SaveMapper.ToSnapshot(new SaveData { Version = 4, HeroLevel = 1, Stage = 1 }));

            Assert.That(data.GameSpeed, Is.EqualTo(3));
            Assert.That(loaded.World.GameSpeed, Is.EqualTo(3));
            Assert.That(old.World.GameSpeed, Is.EqualTo(GameSpeed.Normal));
        }
    }
}
