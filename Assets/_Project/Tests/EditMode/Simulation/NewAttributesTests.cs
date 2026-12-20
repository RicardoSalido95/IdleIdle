using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Simulation
{
    /// <summary>
    /// Testes de ponta a ponta dos atributos Roubo de vida e Ganância: a flecha cura o herói e o ouro
    /// dos monstros sobe com a Ganância.
    /// </summary>
    public sealed class NewAttributesTests
    {
        private const float Tick = 0.05f;
        private const int Seed = 777;
        private const float MaxSeconds = 60f;

        private static GameSimulation Create(int[] attributePoints)
        {
            var simulation = new GameSimulation(TestConfigs.Game(), Seed);
            simulation.Restore(new GameSnapshot(1, 1, 0d, attributePoints));
            return simulation;
        }

        [Test]
        public void LifeSteal_ArrowHitHealsTheHero_AndRaisesHeroHealed()
        {
            var simulation = Create(new[] { 0, 0, 0, 0, 0, 0, 3 }); // 30% de roubo de vida
            var hero = simulation.World.Hero;
            hero.Health = hero.Stats.MaxHealth * 0.5f; // espaço para curar, sem morrer no primeiro golpe
            float healed = 0f;
            simulation.Events.HeroHealed += amount => healed += amount;

            for (float t = 0f; t < MaxSeconds && healed <= 0f; t += Tick)
            {
                simulation.Tick(Tick);
            }

            Assert.That(healed, Is.GreaterThan(0f), "alguma flecha acertou e curou");
            Assert.That(hero.Health, Is.LessThanOrEqualTo(hero.Stats.MaxHealth));
        }

        [Test]
        public void WithoutLifeSteal_ArrowsDoNotHeal()
        {
            var simulation = Create(null);
            simulation.World.Hero.Health = simulation.World.Hero.Stats.MaxHealth * 0.5f;
            bool healed = false;
            simulation.Events.HeroHealed += amount => healed = true;

            for (float t = 0f; t < 10f; t += Tick)
            {
                simulation.Tick(Tick);
            }

            Assert.That(healed, Is.False);
        }

        [Test]
        public void Greed_MultipliesTheGoldOfEachMonster()
        {
            double plainGold = FirstKillGold(Create(null));
            double greedyGold = FirstKillGold(Create(new[] { 0, 0, 0, 0, 0, 0, 0, 2 })); // +100%

            Assert.That(plainGold, Is.GreaterThan(0d));
            Assert.That(greedyGold, Is.EqualTo(plainGold * 2d).Within(plainGold * 1e-9));
        }

        // Ouro do primeiro monstro morto (mesma semente: o mesmo monstro nas duas simulações).
        private static double FirstKillGold(GameSimulation simulation)
        {
            double gold = 0d;
            simulation.Events.EnemyDied += data =>
            {
                if (gold <= 0d)
                {
                    gold = data.GoldReward;
                }
            };

            for (float t = 0f; t < MaxSeconds && gold <= 0d; t += Tick)
            {
                simulation.Tick(Tick);
            }

            return gold;
        }
    }
}
