using IdleIdle.Core.Attributes;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Movement;
using IdleIdle.Core.Offline;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Ponto de entrada do Core: monta o mundo e os sistemas, roda o tick na ordem certa e
    /// expõe as ações do jogador. Quem está fora do Core (App, UI, Save) fala só com esta classe,
    /// com <see cref="GameEvents"/> e com a leitura de <see cref="GameWorld"/>.
    /// </summary>
    /// <remarks>Fluxo do tick em <c>docs/fluxos/tick-da-simulacao.md</c>.</remarks>
    public sealed class GameSimulation
    {
        private readonly EnemySpawnSystem _spawnSystem;
        private readonly MovementSystem _movementSystem;
        private readonly CombatSystem _combatSystem;
        private readonly ProjectileSystem _projectileSystem;
        private readonly DeathSystem _deathSystem;
        private readonly WorldRecenterSystem _recenterSystem;

        /// <summary>Cria a simulação num estado de jogo novo (nível 1, fase 1, sem ouro).</summary>
        /// <param name="config">Balanceamento.</param>
        /// <param name="seed">Semente do sorteio (críticos, posição e tipo dos monstros).</param>
        public GameSimulation(GameConfig config, uint seed)
        {
            Config = config;
            Events = new GameEvents();
            World = new GameWorld(config, Events);

            var random = new DeterministicRandom(seed);
            _spawnSystem = new EnemySpawnSystem(config, World, Events, random);
            _movementSystem = new MovementSystem(World);
            _projectileSystem = new ProjectileSystem(World, Events);
            _combatSystem = new CombatSystem(World, Events, random, _projectileSystem, config.Hero.ProjectileSpeed);
            HeroProgression = new HeroProgression(config.Hero, config.Attributes, World.Hero, World.Wallet, Events);
            _deathSystem = new DeathSystem(config, World, Events, HeroProgression);
            _recenterSystem = new WorldRecenterSystem(World, Events);

            HeroProgression.SetLevel(World.Hero.Level);
            World.Hero.RestoreFullHealth();
        }

        /// <summary>Balanceamento em uso.</summary>
        public GameConfig Config { get; }

        /// <summary>Eventos para Presentation e UI.</summary>
        public GameEvents Events { get; }

        /// <summary>Estado atual do jogo (para leitura fora do Core).</summary>
        public GameWorld World { get; }

        /// <summary>XP e nível do herói e compra de pontos de atributo.</summary>
        public HeroProgression HeroProgression { get; }

        /// <summary>
        /// Avança a simulação um tick. A ordem importa: nasce → anda → ataca → flechas voam → resolve
        /// mortes → recentraliza o mundo se o herói foi longe. Assim quem morreu neste tick some antes
        /// de a tela desenhar, e ninguém ataca parado longe.
        /// </summary>
        /// <param name="deltaTime">Duração do tick, em segundos (o passo fixo).</param>
        public void Tick(float deltaTime)
        {
            _spawnSystem.Tick(deltaTime);
            _movementSystem.Tick(deltaTime);
            _combatSystem.Tick(deltaTime);
            _projectileSystem.Tick(deltaTime);
            _deathSystem.Tick();
            _recenterSystem.Tick();
        }

        /// <summary>
        /// Ação do jogador: comprar pontos num atributo com ouro (+1, +10, +100 ou o máximo com
        /// <see cref="AttributeSpendAmounts.All"/>). Compra no máximo o que o ouro paga.
        /// </summary>
        /// <returns>Quantos pontos foram comprados.</returns>
        public int TryBuyAttributePoints(HeroAttribute attribute, int requested)
        {
            return HeroProgression.TryBuyAttributePoints(attribute, requested);
        }

        /// <summary>Calcula e credita o ouro do tempo em que o jogo esteve fechado.</summary>
        /// <param name="elapsedSeconds">Segundos desde o último save.</param>
        /// <returns>Ouro creditado (para a UI mostrar "você ganhou X").</returns>
        public double ApplyOfflineProgress(double elapsedSeconds)
        {
            double gold = OfflineProgressCalculator.CalculateGold(Config, World, elapsedSeconds);
            World.Wallet.Add(gold);
            return gold;
        }

        /// <summary>Retrato do progresso para salvar.</summary>
        public GameSnapshot CreateSnapshot()
        {
            HeroState hero = World.Hero;
            return new GameSnapshot(hero.Level, World.Stage.Number, World.Wallet.Gold, hero.Attributes.ToArray(), hero.Experience);
        }

        /// <summary>Restaura o progresso de um save. Chamar logo depois de criar a simulação.</summary>
        public void Restore(in GameSnapshot snapshot)
        {
            World.Stage.Restore(snapshot.Stage);
            Events.RaiseStageChanged(World.Stage.Number);

            HeroProgression.SetLevel(snapshot.HeroLevel, snapshot.Experience);
            HeroProgression.RestoreAttributes(snapshot.AttributePoints);
            World.Hero.RestoreFullHealth();

            World.Wallet.Restore(snapshot.Gold);
        }
    }
}
