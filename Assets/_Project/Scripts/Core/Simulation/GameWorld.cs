using IdleIdle.Core.Config;
using IdleIdle.Core.Economy;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Progression;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Todo o estado do jogo em andamento: herói, inimigos, ouro e fase.
    /// Os sistemas leem e alteram este objeto; a Presentation e a UI só leem.
    /// </summary>
    public sealed class GameWorld
    {
        /// <summary>Cria o mundo vazio, com o buffer de inimigos já no tamanho máximo.</summary>
        public GameWorld(GameConfig config, GameEvents events)
        {
            Hero = new HeroState();
            Enemies = new EnemyBuffer(config.Stage.MaxAliveEnemies);
            Wallet = new Wallet(events);
            Stage = new StageProgress();
        }

        /// <summary>O herói.</summary>
        public HeroState Hero { get; }

        /// <summary>Inimigos vivos.</summary>
        public EnemyBuffer Enemies { get; }

        /// <summary>Ouro do jogador.</summary>
        public Wallet Wallet { get; }

        /// <summary>Fase atual.</summary>
        public StageProgress Stage { get; }
    }
}
