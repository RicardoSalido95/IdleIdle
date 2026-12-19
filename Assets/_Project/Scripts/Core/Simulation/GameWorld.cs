using IdleIdle.Core.Combat;
using IdleIdle.Core.Config;
using IdleIdle.Core.Economy;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Progression;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Todo o estado do jogo em andamento: herói, inimigos, flechas, ouro e fase.
    /// Os sistemas leem e alteram este objeto; a Presentation e a UI só leem.
    /// </summary>
    public sealed class GameWorld
    {
        /// <summary>
        /// Máximo de flechas no ar ao mesmo tempo. Não é balanceamento: só o tamanho fixo do buffer.
        /// Folgado para a velocidade de ataque máxima; se lotar, o golpe vira instantâneo.
        /// </summary>
        public const int ProjectileCapacity = 64;

        /// <summary>Cria o mundo vazio, com os buffers já no tamanho máximo.</summary>
        public GameWorld(GameConfig config, GameEvents events)
        {
            Hero = new HeroState();
            Enemies = new EnemyBuffer(config.Stage.MaxAliveEnemies);
            Projectiles = new ProjectileBuffer(ProjectileCapacity);
            Wallet = new Wallet(events);
            Stage = new StageProgress();
        }

        /// <summary>O herói.</summary>
        public HeroState Hero { get; }

        /// <summary>Inimigos vivos.</summary>
        public EnemyBuffer Enemies { get; }

        /// <summary>Flechas em voo.</summary>
        public ProjectileBuffer Projectiles { get; }

        /// <summary>Ouro do jogador.</summary>
        public Wallet Wallet { get; }

        /// <summary>Fase atual.</summary>
        public StageProgress Stage { get; }
    }
}
