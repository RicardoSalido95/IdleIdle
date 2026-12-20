using System.Numerics;
using IdleIdle.Core.Common;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Projéteis dos monstros atiradores: cada um persegue o herói e tira vida quando chega. Herói caído
    /// ou Renascer cancelam os que estão no ar. Regra em <c>docs/regras/inimigos.md</c>.
    /// </summary>
    /// <remarks>
    /// Mesma ideia das flechas do herói (<see cref="ProjectileSystem"/>): o dano é sorteado no arremesso e
    /// só entra na chegada, para a vida do herói cair no instante em que o projétil encosta nele na tela.
    /// </remarks>
    public sealed class EnemyShotSystem
    {
        private const int FirstShotId = 1;

        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private int _nextShotId = FirstShotId;

        /// <summary>Cria o sistema de projéteis dos monstros.</summary>
        public EnemyShotSystem(GameWorld world, GameEvents events)
        {
            _world = world;
            _events = events;
        }

        /// <summary>Arremessa um projétil de <paramref name="from"/> no herói.</summary>
        /// <param name="sourceEnemyId">Monstro que arremessou (para a tela tocar o golpe dele).</param>
        /// <returns><c>false</c> se não coube (buffer cheio); quem chama aplica o dano na hora.</returns>
        public bool TryFire(int sourceEnemyId, Vector2 from, float speed, float damage, bool isCritical)
        {
            FixedBuffer<EnemyShotState> shots = _world.EnemyShots;
            if (shots.IsFull || !(speed > 0f))
            {
                return false;
            }

            var shot = new EnemyShotState
            {
                Id = _nextShotId++,
                SourceEnemyId = sourceEnemyId,
                StartPosition = from,
                Position = from,
                PreviousPosition = from,
                TargetPosition = _world.Hero.Position,
                Speed = speed,
                Damage = damage,
                IsCritical = isCritical,
            };

            shots.TryAdd(shot);
            _events.RaiseEnemyShotFired(new EnemyShotFiredEvent(shot.Id, sourceEnemyId));
            return true;
        }

        /// <summary>Move os projéteis um tick e aplica o dano dos que chegaram no herói.</summary>
        public void Tick(float deltaTime)
        {
            FixedBuffer<EnemyShotState> shots = _world.EnemyShots;
            HeroState hero = _world.Hero;

            // De trás para frente: RemoveAt traz o último item para o índice removido.
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                ref EnemyShotState shot = ref shots[i];
                shot.PreviousPosition = shot.Position;
                shot.TargetPosition = hero.Position;

                Vector2 toTarget = shot.TargetPosition - shot.Position;
                float distance = toTarget.Length();
                float step = shot.Speed * deltaTime;
                if (step < distance)
                {
                    shot.Position += toTarget / distance * step;
                    continue;
                }

                shot.Position = shot.TargetPosition;
                bool hit = hero.IsAlive;
                if (hit)
                {
                    hero.Health -= shot.Damage;
                    _events.RaiseHeroHit(new HeroHitEvent(shot.SourceEnemyId, shot.Damage, shot.IsCritical, hero.Position.X, hero.Position.Y, isRanged: true));
                }

                int shotId = shot.Id;
                shots.RemoveAt(i);
                _events.RaiseEnemyShotEnded(new EnemyShotEndedEvent(shotId, hit));
            }
        }

        /// <summary>
        /// Cancela todos os projéteis no ar, sem dano (herói caiu ou Renascer). Sem isso, um projétil
        /// arremessado antes acertaria o herói que acabou de voltar com a vida cheia.
        /// </summary>
        public void CancelAll()
        {
            FixedBuffer<EnemyShotState> shots = _world.EnemyShots;
            for (int i = 0; i < shots.Count; i++)
            {
                _events.RaiseEnemyShotEnded(new EnemyShotEndedEvent(shots[i].Id, false));
            }

            shots.Clear();
        }
    }
}
