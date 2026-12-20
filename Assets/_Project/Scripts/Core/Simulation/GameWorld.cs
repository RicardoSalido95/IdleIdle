using IdleIdle.Core.Achievements;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Economy;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Prestige;
using IdleIdle.Core.Progression;
using IdleIdle.Core.Skills;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Todo o estado do jogo em andamento: herói, inimigos, flechas, ouro, fase, e o que dura entre
    /// jornadas (Almas do Renascer, contadores e conquistas).
    /// Os sistemas leem e alteram este objeto; a Presentation e a UI só leem.
    /// </summary>
    public sealed class GameWorld
    {
        /// <summary>
        /// Máximo de flechas no ar ao mesmo tempo. Não é balanceamento: só o tamanho fixo do buffer.
        /// Folgado para a velocidade de ataque máxima; se lotar, o golpe vira instantâneo.
        /// </summary>
        public const int ProjectileCapacity = 64;

        /// <summary>
        /// Máximo de projéteis de monstro no ar ao mesmo tempo. Não é balanceamento: só o tamanho fixo do
        /// buffer. Se lotar, o golpe do atirador vira instantâneo.
        /// </summary>
        public const int EnemyShotCapacity = 32;

        /// <summary>Cria o mundo vazio, com os buffers já no tamanho máximo.</summary>
        public GameWorld(GameConfig config, GameEvents events)
        {
            Hero = new HeroState();
            Enemies = new EnemyBuffer(config.Stage.MaxAliveEnemies);
            Projectiles = new ProjectileBuffer(ProjectileCapacity);
            EnemyShots = new FixedBuffer<EnemyShotState>(EnemyShotCapacity);
            Wallet = new Wallet(events);
            Stage = new StageProgress();
            Prestige = new PrestigeState();
            Lifetime = new LifetimeStats();
            Achievements = new AchievementProgress(config.Achievements);
            Skills = new SkillState();
        }

        /// <summary>O herói.</summary>
        public HeroState Hero { get; }

        /// <summary>Inimigos vivos.</summary>
        public EnemyBuffer Enemies { get; }

        /// <summary>Flechas em voo.</summary>
        public ProjectileBuffer Projectiles { get; }

        /// <summary>Projéteis arremessados pelos monstros atiradores, voando até o herói.</summary>
        public FixedBuffer<EnemyShotState> EnemyShots { get; }

        /// <summary>Ouro do jogador.</summary>
        public Wallet Wallet { get; }

        /// <summary>Fase atual, chefe e modo treino.</summary>
        public StageProgress Stage { get; }

        /// <summary>Almas e renascimentos (não zeram ao renascer).</summary>
        public PrestigeState Prestige { get; }

        /// <summary>Contadores da conta inteira (não zeram ao renascer).</summary>
        public LifetimeStats Lifetime { get; }

        /// <summary>Conquistas desbloqueadas (não zeram ao renascer).</summary>
        public AchievementProgress Achievements { get; }

        /// <summary>Recarga das habilidades ativas, Foco do caçador e uso automático.</summary>
        public SkillState Skills { get; }

        /// <summary>Velocidade do jogo escolhida pelo jogador (1 a 3; ver <see cref="Simulation.GameSpeed"/>).</summary>
        public int GameSpeed { get; internal set; } = Simulation.GameSpeed.Normal;

        /// <summary>
        /// Bônus permanente atual (Almas × conquistas), aplicado ao dano do herói e ao ouro dos monstros.
        /// 1 = sem bônus. Ver <see cref="BonusFormula"/>.
        /// </summary>
        public double BonusMultiplier { get; internal set; } = BonusFormula.None;
    }
}
