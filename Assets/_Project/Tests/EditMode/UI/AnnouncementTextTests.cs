using System.Text;
using IdleIdle.Core.Config;
using IdleIdle.UI.Formatting;
using NUnit.Framework;

namespace IdleIdle.Tests.UI
{
    /// <summary>Textos dos anúncios no meio da tela: fase nova, monstro novo, cenário novo e chefe.</summary>
    public sealed class AnnouncementTextTests
    {
        private readonly StringBuilder _title = new StringBuilder();
        private readonly StringBuilder _subtitle = new StringBuilder();

        // Orc desde a fase 1, Ogro a partir da 5, Goblin desligado (peso 0) a partir da 7.
        private static GameConfig ConfigWithKinds()
        {
            var variety = new EnemyVarietyConfig
            {
                Kinds = new[]
                {
                    new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 1 },
                    new EnemyKindConfig { SpawnWeight = 1f, FirstStage = 5 },
                    new EnemyKindConfig { SpawnWeight = 0f, FirstStage = 7 },
                },
            };
            return TestConfigs.Game(enemyVariety: variety);
        }

        [Test]
        public void BuildStage_WritesTheStageNumber()
        {
            AnnouncementText.BuildStage(_title, _subtitle, 4, ConfigWithKinds());

            Assert.That(_title.ToString(), Is.EqualTo("Fase 4"));
            Assert.That(_subtitle.ToString(), Is.Empty, "fase sem novidade não tem subtítulo");
        }

        [Test]
        public void BuildStage_AnnouncesTheMonsterThatStartsThere()
        {
            AnnouncementText.BuildStage(_title, _subtitle, 5, ConfigWithKinds());

            Assert.That(_subtitle.ToString(), Is.EqualTo("Novo monstro: Ogro (tanque)"));
        }

        [Test]
        public void BuildStage_IgnoresKindsWithoutWeight()
        {
            AnnouncementText.BuildStage(_title, _subtitle, 7, ConfigWithKinds());

            Assert.That(_subtitle.ToString(), Does.Not.Contain("Goblin"));
        }

        [Test]
        public void BuildStage_AnnouncesNewBiome()
        {
            // TestConfigs: 2 fases por bioma → o cenário troca nas fases 3, 5, 7...
            AnnouncementText.BuildStage(_title, _subtitle, 3, TestConfigs.Game());

            Assert.That(_subtitle.ToString(), Is.EqualTo("Novo cenário"));
        }

        [Test]
        public void BuildStage_NewMonsterWinsOverNewBiome()
        {
            // Fase 5 troca o cenário (2 por bioma) e também traz o Ogro: o monstro é a notícia maior.
            AnnouncementText.BuildStage(_title, _subtitle, 5, ConfigWithKinds());

            Assert.That(_subtitle.ToString(), Does.StartWith("Novo monstro"));
        }

        [Test]
        public void BuildBoss_ShowsTheTimeLimit()
        {
            AnnouncementText.BuildBoss(_title, _subtitle, 29.2f);

            Assert.That(_title.ToString(), Is.EqualTo("CHEFE!"));
            Assert.That(_subtitle.ToString(), Is.EqualTo("Derrote em 30 s"));
        }

        [Test]
        public void BuildBoss_WithoutLimit_HasNoSubtitle()
        {
            AnnouncementText.BuildBoss(_title, _subtitle, 0f);

            Assert.That(_subtitle.ToString(), Is.Empty);
        }

        [TestCase(1, 3, false)]
        [TestCase(4, 3, true)]
        [TestCase(5, 3, false)]
        [TestCase(7, 3, true)]
        [TestCase(2, 0, false)]
        public void StartsNewBiome_FollowsStagesPerBiome(int stage, int perBiome, bool expected)
        {
            Assert.That(AnnouncementText.StartsNewBiome(stage, perBiome), Is.EqualTo(expected));
        }
    }
}
