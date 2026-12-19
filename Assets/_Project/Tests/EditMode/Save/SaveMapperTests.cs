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
        public void ToSnapshot_VersionOneSaveWithoutPoints_HasZeroPoints()
        {
            var data = new SaveData { Version = 1, HeroLevel = 4, Stage = 2, Gold = 10d, AttributePoints = null };

            GameSnapshot snapshot = SaveMapper.ToSnapshot(data);

            Assert.That(snapshot.AttributePoints, Is.EqualTo(new[] { 0, 0, 0, 0 }));
        }

        [Test]
        public void GetSavedAtUtc_CorruptTicks_DoesNotThrow()
        {
            var data = new SaveData { SavedAtUtcTicks = long.MaxValue };
            Assert.That(SaveMapper.GetSavedAtUtc(data), Is.EqualTo(DateTime.MaxValue));
        }
    }
}
