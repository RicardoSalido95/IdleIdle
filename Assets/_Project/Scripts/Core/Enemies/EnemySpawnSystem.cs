using System.Numerics;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Enemies
{
    /// <summary>
    /// Faz os inimigos nascerem: no intervalo configurado, até o máximo de vivos, à frente do herói
    /// (à direita, fora da tela) e com um tipo de monstro sorteado. Regra em <c>docs/regras/inimigos.md</c>.
    /// </summary>
    public sealed class EnemySpawnSystem
    {
        private const int FirstEnemyId = 1;

        private readonly GameConfig _config;
        private readonly GameWorld _world;
        private readonly GameEvents _events;
        private readonly DeterministicRandom _random;

        private float _timeUntilNextSpawn;
        private int _nextEnemyId = FirstEnemyId;

        /// <summary>Cria o sistema de nascimento.</summary>
        public EnemySpawnSystem(GameConfig config, GameWorld world, GameEvents events, DeterministicRandom random)
        {
            _config = config;
            _world = world;
            _events = events;
            _random = random;
        }

        /// <summary>Avança o relógio de nascimento e cria um inimigo quando for a hora.</summary>
        public void Tick(float deltaTime)
        {
            _timeUntilNextSpawn -= deltaTime;
            if (_timeUntilNextSpawn > 0f)
            {
                return;
            }

            // Lotado: o relógio fica "pronto" e o próximo nasce assim que abrir uma vaga.
            if (_world.Enemies.Count >= _config.Stage.MaxAliveEnemies || _world.Enemies.IsFull)
            {
                _timeUntilNextSpawn = 0f;
                return;
            }

            _timeUntilNextSpawn = _config.Stage.SpawnIntervalSeconds;
            Spawn();
        }

        private void Spawn()
        {
            int stage = _world.Stage.Number;

            // O mundo é uma faixa horizontal: o herói corre para a direita (+X) e os monstros nascem
            // na mesma linha do chão, à frente dele: distância + variação sorteada em [0, spread).
            float distance = _config.Stage.SpawnDistance + _random.Range(0f, _config.Stage.SpawnSpread);
            Vector2 position = _world.Hero.Position + new Vector2(distance, 0f);

            EnemyState enemy = default;
            enemy.Id = _nextEnemyId++;
            enemy.Kind = _random.NextInt(_config.Enemy.KindCount);
            enemy.Position = position;
            enemy.PreviousPosition = position;
            enemy.Stats = EnemyScalingFormula.StatsForStage(_config.Enemy, stage);
            enemy.Health = enemy.Stats.MaxHealth;
            // Nasce com o ataque "recarregando": o herói sempre tem a chance do primeiro golpe.
            enemy.AttackCooldown = enemy.Stats.AttackInterval;
            enemy.GoldReward = EnemyScalingFormula.GoldForStage(_config.Enemy, stage);
            enemy.ExperienceReward = EnemyScalingFormula.ExperienceForStage(_config.Enemy, stage);

            if (_world.Enemies.TryAdd(enemy))
            {
                _events.RaiseEnemySpawned(new EnemySpawnedEvent(enemy.Id, enemy.Kind));
            }
        }
    }
}
