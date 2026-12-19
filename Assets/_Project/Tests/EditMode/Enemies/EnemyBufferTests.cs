using System;
using IdleIdle.Core.Enemies;
using NUnit.Framework;

namespace IdleIdle.Tests.Enemies
{
    public sealed class EnemyBufferTests
    {
        private static EnemyState Enemy(int id) => new EnemyState { Id = id, Health = 1f };

        [Test]
        public void TryAdd_BeyondCapacity_Fails()
        {
            var buffer = new EnemyBuffer(2);
            Assert.That(buffer.TryAdd(Enemy(1)), Is.True);
            Assert.That(buffer.TryAdd(Enemy(2)), Is.True);
            Assert.That(buffer.TryAdd(Enemy(3)), Is.False);
            Assert.That(buffer.Count, Is.EqualTo(2));
        }

        [Test]
        public void RemoveAt_MovesLastIntoRemovedSlot()
        {
            var buffer = new EnemyBuffer(3);
            buffer.TryAdd(Enemy(1));
            buffer.TryAdd(Enemy(2));
            buffer.TryAdd(Enemy(3));

            buffer.RemoveAt(0);

            Assert.That(buffer.Count, Is.EqualTo(2));
            Assert.That(buffer[0].Id, Is.EqualTo(3));
            Assert.That(buffer[1].Id, Is.EqualTo(2));
        }

        [Test]
        public void Indexer_ReturnsReference_SoChangesStick()
        {
            var buffer = new EnemyBuffer(1);
            buffer.TryAdd(Enemy(1));

            ref EnemyState enemy = ref buffer[0];
            enemy.Health = 42f;

            Assert.That(buffer[0].Health, Is.EqualTo(42f));
        }

        [Test]
        public void Indexer_OutOfRange_Throws()
        {
            var buffer = new EnemyBuffer(2);
            buffer.TryAdd(Enemy(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => { var _ = buffer[1]; });
        }

        [Test]
        public void FindNearestAlive_IgnoresDeadAndPicksClosest()
        {
            var buffer = new EnemyBuffer(3);
            buffer.TryAdd(new EnemyState { Id = 1, Health = 0f, Position = new System.Numerics.Vector2(1f, 0f) });
            buffer.TryAdd(new EnemyState { Id = 2, Health = 1f, Position = new System.Numerics.Vector2(5f, 0f) });
            buffer.TryAdd(new EnemyState { Id = 3, Health = 1f, Position = new System.Numerics.Vector2(3f, 0f) });

            int index = EnemyQueries.FindNearestAlive(buffer, System.Numerics.Vector2.Zero);

            Assert.That(buffer[index].Id, Is.EqualTo(3));
        }

        [Test]
        public void FindNearestAlive_Empty_ReturnsNoEnemy()
        {
            var buffer = new EnemyBuffer(1);
            Assert.That(EnemyQueries.FindNearestAlive(buffer, System.Numerics.Vector2.Zero), Is.EqualTo(EnemyQueries.NoEnemy));
        }
    }
}
