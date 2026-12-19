using System;
using System.Diagnostics;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Movement;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Stress
{
    /// <summary>
    /// Estresse de sessão longa: muitas horas de jogo simuladas seguidas, com o balanceamento real.
    /// Procura o que só aparece com o tempo: alocação a cada tick (que vira coleta de lixo e travadas),
    /// tick que fica mais lento, números que viram infinito/NaN e posições que se perdem no float.
    /// </summary>
    /// <remarks>
    /// Categoria "Stress": demoram alguns segundos. No Test Runner dá para filtrar por categoria e
    /// rodar só os rápidos no dia a dia. Resultados medidos em <c>docs/regras/numeros-grandes.md</c>.
    /// </remarks>
    [Category("Stress")]
    public sealed class LongSessionStressTests
    {
        // Ticks de aquecimento antes de medir: deixa o JIT compilar tudo e os buffers chegarem ao tamanho final.
        private const int WarmupTicks = 5000;

        // Pontos de um herói forte o bastante para avançar várias fases sozinho (Força, Vida, Defesa, Velocidade).
        private static readonly int[] StrongHeroPoints = { 400, 400, 100, 30 };

        [Test]
        public void OneHourOfPlay_DoesNotAllocatePerTick()
        {
            const double Hours = 1d;
            GameSimulation simulation = StressConfigs.Simulation(points: StrongHeroPoints);
            StressConfigs.Run(simulation, WarmupTicks);

            long before = GC.GetAllocatedBytesForCurrentThread();
            StressConfigs.Run(simulation, StressConfigs.TicksFor(Hours));
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            // Zero de verdade: qualquer byte por tick vira coleta de lixo (e engasgo) depois de horas aberto.
            Assert.That(allocated, Is.EqualTo(0L), "o tick alocou memória");
        }

        [Test]
        public void TwelveHoursOfPlay_TickCostDoesNotGrow()
        {
            const double Hours = 12d;
            const int Blocks = 12;
            // Folga grande de propósito: mede tendência (tick ficando mais lento com o tempo), não
            // velocidade absoluta, e precisa passar em máquina lenta ou ocupada.
            const double MaxSlowdown = 3d;

            GameSimulation simulation = StressConfigs.Simulation(points: StrongHeroPoints);
            StressConfigs.Run(simulation, WarmupTicks);

            long ticksPerBlock = StressConfigs.TicksFor(Hours) / Blocks;
            var blockSeconds = new double[Blocks];
            var stopwatch = new Stopwatch();
            for (int b = 0; b < Blocks; b++)
            {
                stopwatch.Restart();
                StressConfigs.Run(simulation, ticksPerBlock);
                blockSeconds[b] = stopwatch.Elapsed.TotalSeconds;
            }

            // Menor bloco do começo contra o menor do fim: o mínimo ignora picos do sistema operacional.
            double early = Math.Min(blockSeconds[0], blockSeconds[1]);
            double late = Math.Min(blockSeconds[Blocks - 2], blockSeconds[Blocks - 1]);
            Assert.That(late, Is.LessThanOrEqualTo(early * MaxSlowdown),
                $"tick ficou mais lento: começo {early:0.000}s, fim {late:0.000}s por bloco");
        }

        [Test]
        public void TwelveHoursOfPlay_StateStaysValid()
        {
            const double Hours = 12d;
            const int Checks = 120;

            GameSimulation simulation = StressConfigs.Simulation(points: StrongHeroPoints);
            GameWorld world = simulation.World;
            long ticksPerCheck = StressConfigs.TicksFor(Hours) / Checks;
            double previousGold = world.Wallet.Gold;

            for (int c = 0; c < Checks; c++)
            {
                StressConfigs.Run(simulation, ticksPerCheck);
                AssertWorldIsValid(simulation);

                // Sem compras neste teste: o ouro só pode subir.
                Assert.That(world.Wallet.Gold, Is.GreaterThanOrEqualTo(previousGold), "ouro diminuiu sem compra");
                previousGold = world.Wallet.Gold;
            }

            Assert.That(world.Stage.Number, Is.GreaterThan(1), "o herói forte deveria ter avançado de fase");
        }

        [Test]
        public void TwelveHoursOfPlay_BuyingEveryMinute_StaysValid()
        {
            // Jogador que aperta "Máx" em todos os atributos a cada minuto: estressa compra + recálculo.
            const double Hours = 12d;
            const int MinutesPerHour = 60;
            int purchases = (int)(Hours * MinutesPerHour);
            long ticksPerMinute = StressConfigs.TicksFor(1d / MinutesPerHour);

            GameSimulation simulation = StressConfigs.Simulation();
            for (int m = 0; m < purchases; m++)
            {
                StressConfigs.Run(simulation, ticksPerMinute);
                for (int a = 0; a < HeroAttributes.Count; a++)
                {
                    simulation.TryBuyAttributePoints((HeroAttribute)a, AttributeSpendAmounts.All);
                }
            }

            AssertWorldIsValid(simulation);
            Assert.That(simulation.World.Hero.Attributes.TotalSpent, Is.GreaterThan(0));
        }

        // Tudo o que nunca pode acontecer, em qualquer momento da partida.
        private static void AssertWorldIsValid(GameSimulation simulation)
        {
            GameWorld world = simulation.World;
            Assert.That(double.IsFinite(world.Wallet.Gold) && world.Wallet.Gold >= 0d, $"ouro inválido: {world.Wallet.Gold}");
            Assert.That(double.IsFinite(world.Hero.Experience) && world.Hero.Experience >= 0d, $"XP inválido: {world.Hero.Experience}");
            Assert.That(float.IsFinite(world.Hero.Health), $"vida do herói inválida: {world.Hero.Health}");
            Assert.That(world.Hero.Health, Is.LessThanOrEqualTo(world.Hero.Stats.MaxHealth));

            // O recentro do mundo mantém tudo perto da origem, onde o float é preciso.
            Assert.That(Math.Abs(world.Hero.Position.X), Is.LessThanOrEqualTo(WorldRecenterSystem.RecenterDistance * 2f),
                "o herói se afastou da origem: o recentro parou de funcionar");

            Assert.That(world.Enemies.Count, Is.LessThanOrEqualTo(simulation.Config.Stage.MaxAliveEnemies));
            for (int i = 0; i < world.Enemies.Count; i++)
            {
                Assert.That(float.IsNaN(world.Enemies[i].Health), Is.False, "vida de monstro NaN");
                Assert.That(world.Enemies[i].IncomingDamage, Is.GreaterThanOrEqualTo(0f), "dano a caminho negativo ou NaN");
            }
        }
    }
}
