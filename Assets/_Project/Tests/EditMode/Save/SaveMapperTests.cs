using System;
using IdleIdle.Core.Simulation;
using IdleIdle.Save;
using NUnit.Framework;

namespace IdleIdle.Tests.Save
{
    public sealed class SaveMapperTests
    {
        [Test]
        public void RoundTrip_KeepsProgressAndTime()
        {
            var savedAt = new DateTime(2026, 12, 18, 10, 30, 0, DateTimeKind.Utc);
            var snapshot = new GameSnapshot(heroLevel: 5, stage: 3, gold: 999.5d);

            SaveData data = SaveMapper.ToSaveData(snapshot, savedAt);
            GameSnapshot restored = SaveMapper.ToSnapshot(data);

            Assert.That(data.Version, Is.EqualTo(SaveMapper.CurrentVersion));
            Assert.That(restored.HeroLevel, Is.EqualTo(5));
            Assert.That(restored.Stage, Is.EqualTo(3));
            Assert.That(restored.Gold, Is.EqualTo(999.5d));
            Assert.That(SaveMapper.GetSavedAtUtc(data), Is.EqualTo(savedAt));
        }

        [Test]
        public void RoundTrip_KeepsAttributePoints()
        {
            var snapshot = new GameSnapshot(heroLevel: 5, stage: 3, gold: 1d, attributePoints: new[] { 1, 2, 3, 4 });

            GameSnapshot restored = SaveMapper.ToSnapshot(SaveMapper.ToSaveData(snapshot, DateTime.UtcNow));

            Assert.That(restored.AttributePoints, Is.EqualTo(new[] { 1, 2, 3, 4 }));
        }

        [Test]
        public void RoundTrip_KeepsManualSkills_AndOldSavesStartOnAuto()
        {
            var snapshot = new GameSnapshot(heroLevel: 1, stage: 1, gold: 0d, skillsManual: true);

            GameSnapshot restored = SaveMapper.ToSnapshot(SaveMapper.ToSaveData(snapshot, DateTime.UtcNow));
            GameSnapshot old = SaveMapper.ToSnapshot(new SaveData { Version = 4, HeroLevel = 1, Stage = 1 });

            Assert.That(restored.SkillsManual, Is.True);
            Assert.That(old.SkillsManual, Is.False, "save sem o campo: automático ligado");
        }

        [Test]
        public void ToSnapshot_VersionOneSaveWithoutPoints_HasZeroPoints()
        {
            var data = new SaveData { Version = 1, HeroLevel = 4, Stage = 2, Gold = 10d, AttributePoints = null };

            GameSnapshot snapshot = SaveMapper.ToSnapshot(data);

            Assert.That(snapshot.AttributePoints, Is.EqualTo(new int[IdleIdle.Core.Attributes.HeroAttributes.Count]));
        }

        [Test]
        public void GetSavedAtUtc_CorruptTicks_DoesNotThrow()
        {
            var data = new SaveData { SavedAtUtcTicks = long.MaxValue };
            Assert.That(SaveMapper.GetSavedAtUtc(data), Is.EqualTo(DateTime.MaxValue));
        }

        [Test]
        public void RoundTrip_KeepsBossPrestigeAndAchievements()
        {
            var snapshot = new GameSnapshot(
                heroLevel: 3,
                stage: 7,
                gold: 2d,
                highestStage: 9,
                isFarming: true,
                souls: 12d,
                rebirths: 2,
                monstersDefeated: 1500d,
                bossesDefeated: 40,
                highestStageEver: 60,
                highestLevelEver: 80,
                achievements: new[] { true, false, true });

            GameSnapshot loaded = SaveMapper.ToSnapshot(SaveMapper.ToSaveData(snapshot, DateTime.UtcNow));

            Assert.That(loaded.HighestStage, Is.EqualTo(9));
            Assert.That(loaded.IsFarming, Is.True);
            Assert.That(loaded.Souls, Is.EqualTo(12d));
            Assert.That(loaded.Rebirths, Is.EqualTo(2));
            Assert.That(loaded.MonstersDefeated, Is.EqualTo(1500d));
            Assert.That(loaded.BossesDefeated, Is.EqualTo(40));
            Assert.That(loaded.HighestStageEver, Is.EqualTo(60));
            Assert.That(loaded.HighestLevelEver, Is.EqualTo(80));
            Assert.That(loaded.Achievements, Is.EqualTo(new[] { true, false, true }));
        }

        [Test]
        public void ToSnapshot_VersionThreeSave_HasNoPrestigeOrAchievements()
        {
            var data = new SaveData { Version = 3, HeroLevel = 4, Stage = 12, Gold = 10d, Experience = 3d };

            GameSnapshot snapshot = SaveMapper.ToSnapshot(data);

            Assert.That(snapshot.Stage, Is.EqualTo(12));
            Assert.That(snapshot.Souls, Is.EqualTo(0d));
            Assert.That(snapshot.IsFarming, Is.False);
            Assert.That(snapshot.Achievements, Is.Empty);
        }
    }
}
