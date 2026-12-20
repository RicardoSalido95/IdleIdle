using System.Numerics;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Progression;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Core.Enemies
{
    /// <summary>
    /// Faz os inimigos nascerem: no intervalo configurado, até o máximo de vivos, à frente do herói
    /// (à direita, fora da tela) e com um tipo de monstro sorteado. Com a meta de abates da fase
    /// cumprida, chama o chefe no lugar do próximo monstro e não chama mais ninguém enquanto ele luta.
    /// Regras em <c>docs/regras/inimigos.md</c> e <c>docs/regras/chefes.md</c>.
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

        /// <summary>Avança o relógio de nascimento e cria um inimigo (ou o chefe) quando for a hora.</summary>
        public void Tick(float deltaTime)
        {
            StageProgress stage = _world.Stage;
            // Chefe em campo: luta só com ele (e com quem já estava vivo), sem reforços.
            if (stage.IsBossFight)
            {
                return;
            }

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
            if (stage.IsBossReady(_config.Stage.KillsToAdvance))
            {
                SpawnBoss();
            }
            else
            {
                Spawn(isBoss: false);
            }
        }

        private void SpawnBoss()
        {
            if (Spawn(isBoss: true))
            {
                _world.Stage.StartBoss(_config.Boss.TimeLimitSeconds);
                _events.RaiseStageProgressChanged();
            }
        }

        private bool Spawn(bool isBoss)
        {
            int stage = _world.Stage.Number;

            // O mundo é uma faixa horizontal: o herói corre para a direita (+X) e os monstros nascem
            // na mesma linha do chão, à frente dele: distância + variação sorteada em [0, spread).
            float distance = _config.Stage.SpawnDistance + _random.Range(0f, _config.Stage.SpawnSpread);
            Vector2 position = _world.Hero.Position + new Vector2(distance, 0f);

            // Bônus permanente (Almas e conquistas) vezes a Ganância do herói.
            double goldMultiplier = _world.BonusMultiplier * AttributeFormula.GoldMultiplier(_world.Hero.Attributes, _config.Attributes);
            double gold = BonusFormula.ApplyToGold(EnemyScalingFormula.GoldForStage(_config.Enemy, stage), goldMultiplier);
            double experience = EnemyScalingFormula.ExperienceForStage(_config.Enemy, stage);

            EnemyState enemy = default;
            enemy.Id = _nextEnemyId++;
            enemy.Kind = _random.NextInt(_config.Enemy.KindCount);
            enemy.IsBoss = isBoss;
            enemy.Position = position;
            enemy.PreviousPosition = position;
            enemy.Stats = isBoss
                ? BossFormula.StatsForStage(_config.Enemy, _config.Boss, stage)
                : EnemyScalingFormula.StatsForStage(_config.Enemy, stage);
            enemy.Health = enemy.Stats.MaxHealth;
            // Nasce com o ataque "recarregando": o herói sempre tem a chance do primeiro golpe.
            enemy.AttackCooldown = enemy.Stats.AttackInterval;
            enemy.GoldReward = isBoss ? BossFormula.Reward(gold, _config.Boss) : gold;
            enemy.ExperienceReward = isBoss ? BossFormula.Reward(experience, _config.Boss) : experience;

            if (!_world.Enemies.TryAdd(enemy))
            {
                return false;
            }

            _events.RaiseEnemySpawned(new EnemySpawnedEvent(enemy.Id, enemy.Kind, isBoss));
            return true;
        }
    }
}
