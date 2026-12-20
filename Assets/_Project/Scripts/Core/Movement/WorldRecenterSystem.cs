using System.Numerics;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Movement
{
    /// <summary>
    /// Traz o mundo de volta para perto da origem quando o herói corre longe demais.
    /// </summary>
    /// <remarks>
    /// O herói corre para a direita sem parar (horas, dias com o PC aberto). Posições em <c>float</c>
    /// perdem precisão longe da origem (em 1.000.000 o passo mínimo já é ~0,06 unidade) e o movimento
    /// começaria a tremer. Por isso, passado <see cref="RecenterDistance"/>, todo mundo é deslocado
    /// para trás pela mesma distância: nada muda na tela, e a Presentation é avisada por
    /// <see cref="GameEvents.WorldRecentered"/> para acompanhar o deslocamento.
    /// Regra em <c>docs/regras/movimentacao.md</c>.
    /// </remarks>
    public sealed class WorldRecenterSystem
    {
        /// <summary>Distância da origem (em X) a partir da qual o mundo é recentralizado.</summary>
        public const float RecenterDistance = 1000f;

        private readonly GameWorld _world;
        private readonly GameEvents _events;

        /// <summary>Cria o sistema.</summary>
        public WorldRecenterSystem(GameWorld world, GameEvents events)
        {
            _world = world;
            _events = events;
        }

        /// <summary>Recentraliza se o herói passou do limite.</summary>
        public void Tick()
        {
            float heroX = _world.Hero.Position.X;
            if (heroX < RecenterDistance)
            {
                return;
            }

            Shift(new Vector2(-heroX, 0f));
            _events.RaiseWorldRecentered(-heroX);
        }

        private void Shift(Vector2 offset)
        {
            HeroState hero = _world.Hero;
            hero.Position += offset;
            hero.PreviousPosition += offset;

            EnemyBuffer enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                enemy.Position += offset;
                enemy.PreviousPosition += offset;
            }

            ProjectileBuffer projectiles = _world.Projectiles;
            for (int i = 0; i < projectiles.Count; i++)
            {
                ref ProjectileState projectile = ref projectiles[i];
                projectile.Position += offset;
                projectile.PreviousPosition += offset;
                projectile.StartPosition += offset;
                projectile.TargetPosition += offset;
            }

            FixedBuffer<EnemyShotState> shots = _world.EnemyShots;
            for (int i = 0; i < shots.Count; i++)
            {
                ref EnemyShotState shot = ref shots[i];
                shot.Position += offset;
                shot.PreviousPosition += offset;
                shot.StartPosition += offset;
                shot.TargetPosition += offset;
            }
        }
    }
}
