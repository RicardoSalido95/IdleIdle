using IdleIdle.Core.Progression;
using NUnit.Framework;

namespace IdleIdle.Tests.Progression
{
    /// <summary>Testes da fase: meta de abates, chefe, modo treino e derrota.</summary>
    public sealed class StageProgressTests
    {
        private const int Kills = 3;

        private static StageProgress ReadyForBoss()
        {
            var stage = new StageProgress();
            for (int i = 0; i < Kills; i++)
            {
                stage.RegisterKill(Kills);
            }

            return stage;
        }

        [Test]
        public void RegisterKill_StopsAtGoal_AndCallsTheBoss()
        {
            StageProgress stage = ReadyForBoss();

            Assert.That(stage.RegisterKill(Kills), Is.False, "o contador para na meta");
            Assert.That(stage.KillsInStage, Is.EqualTo(Kills));
            Assert.That(stage.Number, Is.EqualTo(1), "só o chefe avança a fase");
            Assert.That(stage.IsBossReady(Kills), Is.True);
        }

        [Test]
        public void CompleteBoss_AdvancesAndTracksHighestStage()
        {
            StageProgress stage = ReadyForBoss();
            stage.StartBoss(10f);

            Assert.That(stage.IsBossReady(Kills), Is.False, "com o chefe em campo não chama outro");
            Assert.That(stage.CompleteBoss(), Is.True);
            Assert.That(stage.Number, Is.EqualTo(2));
            Assert.That(stage.HighestStage, Is.EqualTo(2));
            Assert.That(stage.KillsInStage, Is.EqualTo(0));
            Assert.That(stage.IsBossFight, Is.False);
        }

        [Test]
        public void BossTimer_RunsOut_ThenFailEntersFarming()
        {
            StageProgress stage = ReadyForBoss();
            stage.StartBoss(1f);

            Assert.That(stage.TickBossTimer(0.6f), Is.False);
            Assert.That(stage.TickBossTimer(0.6f), Is.True);
            stage.FailBoss();

            Assert.That(stage.IsFarming, Is.True);
            Assert.That(stage.IsBossReady(Kills), Is.False, "em treino o chefe não volta sozinho");
            Assert.That(stage.Number, Is.EqualTo(1));
        }

        [Test]
        public void SetFarmingOff_CallsTheBossAgain()
        {
            StageProgress stage = ReadyForBoss();
            stage.StartBoss(1f);
            stage.FailBoss();

            Assert.That(stage.SetFarming(false), Is.True);
            Assert.That(stage.IsBossReady(Kills), Is.True);
            Assert.That(stage.SetFarming(false), Is.False, "sem mudança, sem aviso");
        }

        [Test]
        public void ResetKills_OutsideFarming_StartsTheStageOver()
        {
            var stage = new StageProgress();
            stage.Restore(4, 4, false, Kills);
            stage.RegisterKill(Kills);

            stage.ResetKills();

            Assert.That(stage.Number, Is.EqualTo(4), "a fase continua a mesma");
            Assert.That(stage.KillsInStage, Is.EqualTo(0));
            Assert.That(stage.IsFarming, Is.False);
        }

        [Test]
        public void ResetKills_WhileFarming_KeepsTheGoalDone()
        {
            StageProgress stage = ReadyForBoss();
            stage.StartBoss(1f);
            stage.FailBoss();

            stage.ResetKills();

            Assert.That(stage.KillsInStage, Is.EqualTo(Kills), "fase já limpa: só falta o chefe");
            Assert.That(stage.IsFarming, Is.True);
        }

        [Test]
        public void Restore_FixesInvalidValues()
        {
            var stage = new StageProgress();
            stage.Restore(-5, 0, true, Kills);

            Assert.That(stage.Number, Is.EqualTo(1));
            Assert.That(stage.HighestStage, Is.EqualTo(1));
            Assert.That(stage.IsFarming, Is.True);
            Assert.That(stage.KillsInStage, Is.EqualTo(Kills));
        }

        [Test]
        public void ResetForRebirth_StartsOver()
        {
            var stage = new StageProgress();
            stage.Restore(30, 40, true, Kills);

            stage.ResetForRebirth();

            Assert.That(stage.Number, Is.EqualTo(1));
            Assert.That(stage.HighestStage, Is.EqualTo(1));
            Assert.That(stage.IsFarming, Is.False);
        }
    }
}
