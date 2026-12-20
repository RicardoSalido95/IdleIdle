using System.Numerics;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Movement
{
    /// <summary>
    /// Movimentação numa faixa horizontal: o herói corre para a direita até ter um monstro no
    /// alcance do arco e os monstros andam até o herói. Cada um para ao chegar no próprio alcance de
    /// ataque. Regra em <c>docs/regras/movimentacao.md</c>.
    /// </summary>
    public sealed class MovementSystem
    {
        /// <summary>Direção em que o herói avança no mundo (para a direita).</summary>
        public static readonly Vector2 Forward = Vector2.UnitX;

        private readonly GameWorld _world;

        /// <summary>Cria o sistema de movimento.</summary>
        public MovementSystem(GameWorld world)
        {
            _world = world;
        }

        /// <summary>Move todo mundo um tick.</summary>
        public void Tick(float deltaTime)
        {
            SavePreviousPositions();
            MoveHero(deltaTime);
            MoveEnemies(deltaTime);
        }

        /// <summary>
        /// Anda de <paramref name="current"/> rumo a <paramref name="target"/> no máximo
        /// <paramref name="maxStep"/>, parando a <paramref name="stopDistance"/> do alvo (nunca passa do ponto).
        /// </summary>
        /// <returns>A nova posição.</returns>
        public static Vector2 MoveTowards(Vector2 current, Vector2 target, float maxStep, float stopDistance)
        {
            Vector2 toTarget = target - current;
            float distance = toTarget.Length();
            float remaining = distance - stopDistance;
            if (remaining <= 0f || maxStep <= 0f)
            {
                return current;
            }

            float step = remaining < maxStep ? remaining : maxStep;
            return current + toTarget / distance * step;
        }

        // Guarda onde cada um estava antes de mover, para a tela interpolar entre os dois ticks.
        private void SavePreviousPositions()
        {
            HeroState hero = _world.Hero;
            hero.PreviousPosition = hero.Position;

            EnemyBuffer enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                enemy.PreviousPosition = enemy.Position;
            }
        }

        private void MoveHero(float deltaTime)
        {
            HeroState hero = _world.Hero;
            if (!hero.IsAlive)
            {
                return;
            }

            float step = hero.Stats.MoveSpeed * deltaTime;
            int targetIndex = EnemyQueries.FindNearestAlive(_world.Enemies, hero.Position);
            if (targetIndex == EnemyQueries.NoEnemy)
            {
                // Sem monstros: segue correndo. É isso que faz o cenário rolar na tela.
                hero.Position += Forward * step;
                return;
            }

            // Com monstro: avança até ele entrar no alcance do arco e para ali para atirar.
            Vector2 targetPosition = _world.Enemies[targetIndex].Position;
            hero.Position = MoveTowards(hero.Position, targetPosition, step, hero.Stats.AttackRange);
        }

        private void MoveEnemies(float deltaTime)
        {
            Vector2 heroPosition = _world.Hero.Position;
            EnemyBuffer enemies = _world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                // Monstro lento (Flecha de gelo) anda menos por tick.
                float step = enemy.Stats.MoveSpeed * enemy.SpeedFactor * deltaTime;
                enemy.Position = MoveTowards(enemy.Position, heroPosition, step, enemy.Stats.AttackRange);
            }
        }
    }
}
