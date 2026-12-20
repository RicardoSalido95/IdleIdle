using System.Text;
using IdleIdle.Core.Config;
using IdleIdle.UI.Formatting;
using NUnit.Framework;

namespace IdleIdle.Tests.UI
{
    public sealed class RulesTextTests
    {
        private static string Build(GameConfig config)
        {
            var builder = new StringBuilder();
            RulesText.Build(builder, config);
            return builder.ToString();
        }

        [Test]
        public void Build_HasEverySection()
        {
            string text = Build(TestConfigs.Game());

            foreach (string section in new[] { "Fases", "Ouro", "XP e nível", "Atributos", "Dano e crítico", "Ganho offline", "Números grandes" })
            {
                Assert.That(text, Does.Contain(section), section);
            }
        }

        [Test]
        public void Build_UsesNumbersFromTheBalance()
        {
            // TestConfigs: 3 abates por fase, monstros ×2 por fase, Força +50%, Vida +10%, Defesa +3,
            // velocidade +10% até 2/s, nível +10%, offline 1 hora a 50%.
            string text = Build(TestConfigs.Game());

            Assert.That(text, Does.Contain("3 monstros"));
            Assert.That(text, Does.Contain("+100% de vida"));
            Assert.That(text, Does.Contain("Força</b>: cada ponto dá +50%"));
            Assert.That(text, Does.Contain("Vida</b>: cada ponto dá +10%"));
            Assert.That(text, Does.Contain("Defesa</b>: +3 por ponto"));
            Assert.That(text, Does.Contain("até 2 por segundo"));
            Assert.That(text, Does.Contain("1 hora</b>"));
            Assert.That(text, Does.Contain("50% do que ganharia"));
        }

        [Test]
        public void Build_ChangesWhenTheBalanceChanges()
        {
            AttributeConfig attributes = TestConfigs.Attributes();
            attributes.AttackGrowthPerStrength = 0.075f;
            OfflineConfig offline = new OfflineConfig { MaxOfflineHours = 8f, Efficiency = 0.25f, MinGapSeconds = 5f };
            GameConfig config = TestConfigs.Game(attributes: attributes, offline: offline);

            string text = Build(config);

            Assert.That(text, Does.Contain("+7.5%"));
            Assert.That(text, Does.Contain("8 horas</b>"));
            Assert.That(text, Does.Contain("25% do que ganharia"));
        }

        [Test]
        public void Build_SkillsSection_UsesTheBalance_AndHidesWhenAllAreOff()
        {
            string withSkills = Build(TestConfigs.Game(skills: TestConfigs.Skills()));
            string withoutSkills = Build(TestConfigs.Game());

            Assert.That(withSkills, Does.Contain("Habilidades"));
            Assert.That(withSkills, Does.Contain("Chuva de flechas</b> (nível 1, recarga 10 s)"));
            Assert.That(withSkills, Does.Contain("50% mais lento por 2 s"));
            Assert.That(withoutSkills, Does.Not.Contain("Chuva de flechas"));
        }

        [Test]
        public void Build_MonstersSection_OnlyWithEnemyKinds()
        {
            var variety = new EnemyVarietyConfig
            {
                Kinds = new[]
                {
                    new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1 },
                    new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 3, HealthMultiplier = 2.5f, MoveSpeedMultiplier = 0.6f, RewardMultiplier = 2d },
                    new EnemyKindConfig { SpawnWeight = 0f, FirstStage = 1 },
                    new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 8, ProjectileSpeed = 9f, AttackRange = 4.5f },
                },
            };

            string withKinds = Build(TestConfigs.Game(enemyVariety: variety));
            string withoutKinds = Build(TestConfigs.Game());

            Assert.That(withKinds, Does.Contain("<b>Orc</b>: o monstro comum."));
            Assert.That(withKinds, Does.Contain("Ogro (tanque)</b> (a partir da fase 3): vida ×2.5, anda mais devagar, ouro e XP ×2."));
            Assert.That(withKinds, Does.Not.Contain("Goblin"), "tipo com peso zero não aparece");
            Assert.That(withKinds, Does.Contain("(a partir da fase 8): <b>ataca de longe</b>."));
            Assert.That(withoutKinds, Does.Not.Contain("Ogro"));
        }

        [Test]
        public void Build_PassivesSection_OnlyWithPassives()
        {
            string withPassives = Build(TestConfigs.Game(passives: TestConfigs.Passives()));
            string withoutPassives = Build(TestConfigs.Game());

            Assert.That(withPassives, Does.Contain("Passivas"));
            Assert.That(withPassives, Does.Contain("<b>Tiro múltiplo</b> (nível 2, +25% por ponto até 100%)"));
            Assert.That(withPassives, Does.Contain("70% do dano"));
            Assert.That(withPassives, Does.Contain("até 2 vezes"));
            Assert.That(withoutPassives, Does.Not.Contain("Passivas"));
        }

        [Test]
        public void Build_ClearsPreviousContent()
        {
            var builder = new StringBuilder("lixo antigo");

            RulesText.Build(builder, TestConfigs.Game());

            Assert.That(builder.ToString(), Does.Not.Contain("lixo antigo"));
        }
    }
}
