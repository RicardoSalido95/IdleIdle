using IdleIdle.Core.Attributes;
using IdleIdle.Core.Simulation;
using NUnit.Framework;

namespace IdleIdle.Tests.Stress
{
    /// <summary>
    /// Ritmo do balanceamento: um "bot" joga sozinho, comprando sempre o ponto de atributo mais barato,
    /// e o teste confere em que fase ele está depois de 1 hora e de 24 horas. Protege o ritmo
    /// combinado (lento: por volta da fase 15–25 na 1ª hora e 60 no 1º dia) contra mudanças sem querer
    /// no <c>GameBalance</c> ou nas fórmulas. Ver <c>docs/regras/progressao.md</c>.
    /// </summary>
    /// <remarks>
    /// As faixas são largas de propósito: o teste pega um balanceamento quebrado (herói travado ou
    /// disparando), não diferenças pequenas. Se o ritmo mudar de propósito, atualizar as faixas e a doc.
    /// </remarks>
    [Category("Stress")]
    public sealed class BalancePaceStressTests
    {
        // O bot confere a loja a cada 5 segundos de jogo, como um jogador atento.
        private const int SecondsBetweenPurchases = 5;

        [Test]
        public void Bot_FollowsTheAgreedPace()
        {
            const int FirstHourMinStage = 12;
            const int FirstHourMaxStage = 35;
            const int FirstDayMinStage = 45;
            const int FirstDayMaxStage = 90;

            GameSimulation simulation = StressConfigs.Simulation();
            int stageAfterFirstMinute = PlayWithBot(simulation, StressConfigs.TicksFor(1d / 60d));
            int levelAfterFirstMinute = simulation.World.Hero.Level;
            int stageAfterOneHour = PlayWithBot(simulation, StressConfigs.TicksFor(1d) - StressConfigs.TicksFor(1d / 60d));
            int levelAfterOneHour = simulation.World.Hero.Level;
            int stageAfterOneDay = PlayWithBot(simulation, StressConfigs.TicksFor(24d) - StressConfigs.TicksFor(1d));

            // Fica no resultado do teste (XML do Test Runner): é o número que vai para a documentação.
            TestContext.Out.WriteLine($"Ritmo: fase {stageAfterFirstMinute} em 1 min, {stageAfterOneHour} em 1 h, {stageAfterOneDay} em 24 h");
            TestContext.Out.WriteLine($"Nível do herói: {levelAfterFirstMinute} em 1 min, {levelAfterOneHour} em 1 h, {simulation.World.Hero.Level} em 24 h; passivas em 24 h: {simulation.World.Hero.Attributes.Get(HeroAttribute.MultiShot)}/{simulation.World.Hero.Attributes.Get(HeroAttribute.Piercing)}/{simulation.World.Hero.Attributes.Get(HeroAttribute.Ricochet)}");

            Assert.That(stageAfterFirstMinute, Is.GreaterThan(1), "o herói novo deveria passar da fase 1 no primeiro minuto");
            Assert.That(stageAfterOneHour, Is.InRange(FirstHourMinStage, FirstHourMaxStage), "fase depois de 1 hora");
            Assert.That(stageAfterOneDay, Is.InRange(FirstDayMinStage, FirstDayMaxStage), "fase depois de 24 horas");
        }

        // Joga os ticks pedidos comprando a cada intervalo; devolve a fase no fim.
        private static int PlayWithBot(GameSimulation simulation, long ticks)
        {
            long ticksBetweenPurchases = SecondsBetweenPurchases * StressConfigs.TicksPerSecond;
            for (long t = 1; t <= ticks; t++)
            {
                simulation.Tick(StressConfigs.TickSeconds);
                if (t % ticksBetweenPurchases == 0)
                {
                    BuyCheapestUntilBroke(simulation);
                }
            }

            return simulation.World.Stage.Number;
        }

        // Compra um ponto no atributo mais barato até o ouro acabar (pula a velocidade já no teto).
        private static void BuyCheapestUntilBroke(GameSimulation simulation)
        {
            float maxSpeed = simulation.Config.Attributes.MaxAttacksPerSecond;
            while (true)
            {
                int best = -1;
                double bestCost = double.MaxValue;
                for (int a = 0; a < HeroAttributes.Count; a++)
                {
                    var attribute = (HeroAttribute)a;
                    if (attribute == HeroAttribute.AttackSpeed && simulation.World.Hero.Stats.AttacksPerSecond >= maxSpeed)
                    {
                        continue;
                    }

                    double cost = simulation.HeroProgression.PurchaseCost(attribute, 1, out int count);
                    if (count > 0 && cost < bestCost)
                    {
                        bestCost = cost;
                        best = a;
                    }
                }

                if (best < 0)
                {
                    return;
                }

                simulation.TryBuyAttributePoints((HeroAttribute)best, 1);
            }
        }
    }
}
