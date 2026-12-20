using System;
using IdleIdle.Core.Achievements;
using IdleIdle.Core.Attributes;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Movement;
using IdleIdle.Core.Offline;
using IdleIdle.Core.Progression;
using IdleIdle.Core.Skills;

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
        private readonly EnemyShotSystem _enemyShotSystem;
        private readonly DeathSystem _deathSystem;
        private readonly BossSystem _bossSystem;
        private readonly WorldRecenterSystem _recenterSystem;
        private readonly AchievementSystem _achievementSystem;
        private readonly SkillSystem _skillSystem;
        private readonly StatusEffectSystem _statusEffectSystem;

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
            _projectileSystem = new ProjectileSystem(World, Events, config.Skills);
            _enemyShotSystem = new EnemyShotSystem(World, Events);
            _combatSystem = new CombatSystem(World, Events, random, _projectileSystem, config.Hero.ProjectileSpeed);
            _combatSystem.SetEnemyShots(_enemyShotSystem);
            _combatSystem.SetPassives(config.Passives);
            _projectileSystem.SetPassives(config.Passives, random);
            _skillSystem = new SkillSystem(World, Events, random, _projectileSystem, config.Hero.ProjectileSpeed, config.Skills);
            _statusEffectSystem = new StatusEffectSystem(World, Events, config.Skills);
            HeroProgression = new HeroProgression(config.Hero, config.Attributes, World.Hero, World.Wallet, Events, config.Passives);
            _deathSystem = new DeathSystem(config, World, Events, HeroProgression, _enemyShotSystem);
            _bossSystem = new BossSystem(World, Events);
            _recenterSystem = new WorldRecenterSystem(World, Events);
            _achievementSystem = new AchievementSystem(World, Events);

            HeroProgression.SetLevel(World.Hero.Level);
            World.Hero.RestoreFullHealth();

            // Herói mais forte (nível novo, ponto comprado, bônus permanente) tenta o chefe de novo
            // sozinho: o jogo continua avançando sem o jogador, que é o que se espera de um idle.
            Events.AttributesChanged += OnHeroGotStronger;
        }

        /// <summary>Balanceamento em uso.</summary>
        public GameConfig Config { get; }

        /// <summary>Eventos para Presentation e UI.</summary>
        public GameEvents Events { get; }

        /// <summary>Estado atual do jogo (para leitura fora do Core).</summary>
        public GameWorld World { get; }

        /// <summary>XP e nível do herói e compra de pontos de atributo.</summary>
        public HeroProgression HeroProgression { get; }

        /// <summary>Habilidades ativas: liberação, recarga e uso (para a barra de habilidades ler).</summary>
        public SkillSystem Skills => _skillSystem;

        /// <summary>Almas que renascer agora rende (0 se ainda não chegou na fase mínima).</summary>
        public double SoulsForRebirth => PrestigeFormula.SoulsForStage(Config.Prestige, World.Stage.HighestStage);

        /// <summary>Se renascer agora rende alguma Alma.</summary>
        public bool CanRebirth => SoulsForRebirth > 0d;

        /// <summary>
        /// Avança a simulação um tick. A ordem importa: nasce → anda → habilidades → ataca → flechas voam → projéteis dos monstros voam →
        /// queimaduras e lentidão → resolve mortes → relógio do chefe → recentraliza o mundo → contadores e conquistas. Assim quem
        /// morreu neste tick some antes de a tela desenhar, e ninguém ataca parado longe.
        /// </summary>
        /// <param name="deltaTime">Duração do tick, em segundos (o passo fixo).</param>
        public void Tick(float deltaTime)
        {
            _spawnSystem.Tick(deltaTime);
            _movementSystem.Tick(deltaTime);
            _skillSystem.Tick(deltaTime);
            _combatSystem.Tick(deltaTime);
            _projectileSystem.Tick(deltaTime);
            _enemyShotSystem.Tick(deltaTime);
            _statusEffectSystem.Tick(deltaTime);
            _deathSystem.Tick();
            _bossSystem.Tick(deltaTime);
            _recenterSystem.Tick();
            UpdateAchievements();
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

        /// <summary>
        /// Ação do jogador: usar uma habilidade agora (toque no botão ou tecla 1 a 4 no PC). Só usa se ela
        /// estiver liberada e pronta, com o herói de pé e um monstro no alcance.
        /// </summary>
        /// <returns><c>true</c> se usou.</returns>
        public bool TryCastSkill(SkillId skill)
        {
            return _skillSystem.TryCast(skill);
        }

        /// <summary>Ação do jogador: ligar ou desligar o uso automático das habilidades (botão Auto).</summary>
        public void SetSkillAutoCast(bool enabled)
        {
            if (World.Skills.AutoCast == enabled)
            {
                return;
            }

            World.Skills.AutoCast = enabled;
            Events.RaiseSkillAutoCastChanged();
        }

        /// <summary>
        /// Ação do jogador: escolher a velocidade do jogo (1 a 3; fora disso é limitada). Só guarda a
        /// escolha e avisa: quem acelera o relógio é o App, que chama <see cref="Tick"/> mais vezes.
        /// </summary>
        public void SetGameSpeed(int speed)
        {
            int clamped = GameSpeed.Clamp(speed);
            if (World.GameSpeed == clamped)
            {
                return;
            }

            World.GameSpeed = clamped;
            Events.RaiseGameSpeedChanged(clamped);
        }

        /// <summary>Ação do jogador: botão de velocidade, que passa para a próxima (1x → 2x → 3x → 1x).</summary>
        public void CycleGameSpeed()
        {
            SetGameSpeed(GameSpeed.Next(World.GameSpeed));
        }

        /// <summary>
        /// Ação do jogador: sair do modo treino e chamar o chefe da fase (assim que a meta de abates
        /// estiver cumprida).
        /// </summary>
        /// <returns><c>true</c> se estava em treino.</returns>
        public bool ChallengeBoss()
        {
            if (!World.Stage.SetFarming(false))
            {
                return false;
            }

            Events.RaiseStageProgressChanged();
            return true;
        }

        /// <summary>
        /// Ação do jogador: Renascer. Troca a jornada atual (fase, nível, XP, ouro e pontos de atributo)
        /// por Almas, que dão bônus permanente de dano e ouro. Conquistas e contadores ficam.
        /// </summary>
        /// <returns><c>true</c> se renasceu; <c>false</c> se ainda não rende Almas.</returns>
        public bool TryRebirth()
        {
            double souls = SoulsForRebirth;
            if (!(souls > 0d))
            {
                return false;
            }

            RemoveAllEnemies();
            _enemyShotSystem.CancelAll();
            World.Prestige.RegisterRebirth(souls);
            World.Stage.ResetForRebirth();
            World.Wallet.Restore(0d);
            HeroProgression.ResetForRebirth();
            World.Skills.Reset();
            World.Lifetime.MarkDirty(); // conquista de renascimentos
            UpdateAchievements();
            RefreshBonus();

            Events.RaiseStageChanged(World.Stage.Number);
            Events.RaiseStageProgressChanged();
            Events.RaiseReborn();
            return true;
        }

        /// <summary>Calcula e credita o ouro e o XP do tempo em que o jogo esteve fechado.</summary>
        /// <param name="elapsedSeconds">Segundos desde o último save.</param>
        /// <returns>Resumo do ganho (para a tela "Bem-vindo de volta").</returns>
        public OfflineReport ApplyOfflineProgress(double elapsedSeconds)
        {
            OfflineProgressCalculator.Estimate estimate = OfflineProgressCalculator.Calculate(Config, World, elapsedSeconds);
            World.Wallet.Add(estimate.Gold);
            int levels = HeroProgression.AddExperience(estimate.Experience);
            World.Lifetime.AddMonsters(estimate.Kills);
            UpdateAchievements();
            return new OfflineReport(Math.Max(0d, elapsedSeconds), estimate.EffectiveSeconds, estimate.Kills, estimate.Gold, estimate.Experience, levels);
        }

        /// <summary>Retrato do progresso para salvar.</summary>
        public GameSnapshot CreateSnapshot()
        {
            HeroState hero = World.Hero;
            LifetimeStats lifetime = World.Lifetime;
            return new GameSnapshot(
                hero.Level,
                World.Stage.Number,
                World.Wallet.Gold,
                hero.Attributes.ToArray(),
                hero.Experience,
                World.Stage.HighestStage,
                World.Stage.IsFarming,
                World.Prestige.Souls,
                World.Prestige.Rebirths,
                lifetime.MonstersDefeated,
                lifetime.BossesDefeated,
                lifetime.HighestStage,
                lifetime.HighestLevel,
                World.Achievements.ToArray(),
                !World.Skills.AutoCast,
                World.GameSpeed);
        }

        /// <summary>Restaura o progresso de um save. Chamar logo depois de criar a simulação.</summary>
        public void Restore(in GameSnapshot snapshot)
        {
            World.Prestige.Restore(snapshot.Souls, snapshot.Rebirths);
            World.Achievements.Restore(snapshot.Achievements);
            World.Skills.Reset();
            World.Skills.AutoCast = !snapshot.SkillsManual;
            World.GameSpeed = GameSpeed.Clamp(snapshot.GameSpeed);

            HeroProgression.SetLevel(snapshot.HeroLevel, snapshot.Experience);
            HeroProgression.RestoreAttributes(snapshot.AttributePoints);
            RefreshBonus();
            World.Hero.RestoreFullHealth();
            World.Wallet.Restore(snapshot.Gold);

            // Saves antigos não têm os recordes: no mínimo, o que o jogador tem agora.
            int highestStage = Math.Max(snapshot.Stage, snapshot.HighestStage);
            World.Lifetime.Restore(
                snapshot.MonstersDefeated,
                snapshot.BossesDefeated,
                Math.Max(snapshot.HighestStageEver, highestStage),
                Math.Max(snapshot.HighestLevelEver, World.Hero.Level));
            UpdateAchievements();

            // A fase vem por último: os eventos de atributo acima (nível, pontos, bônus de conquista
            // nova) desligariam o modo treino (ver OnHeroGotStronger), e o treino salvo tem que valer.
            World.Stage.Restore(snapshot.Stage, snapshot.HighestStage, snapshot.IsFarming, Config.Stage.KillsToAdvance);

            Events.RaiseStageChanged(World.Stage.Number);
            Events.RaiseStageProgressChanged();
        }

        // Atualiza o recorde de nível e confere as conquistas; uma conquista nova muda o bônus.
        private void UpdateAchievements()
        {
            World.Lifetime.ReachLevel(World.Hero.Level);
            if (_achievementSystem.Check() > 0)
            {
                RefreshBonus();
            }
        }

        // Bônus permanente = Almas × conquistas. Entra no ataque do herói e no ouro dos próximos monstros.
        private void RefreshBonus()
        {
            double soulMultiplier = PrestigeFormula.SoulMultiplier(Config.Prestige, World.Prestige.Souls);
            double multiplier = BonusFormula.Total(soulMultiplier, World.Achievements.TotalBonus);
            World.BonusMultiplier = multiplier;
            HeroProgression.SetBonusMultiplier(multiplier);
        }

        private void OnHeroGotStronger()
        {
            ChallengeBoss();
        }

        private void RemoveAllEnemies()
        {
            EnemyBuffer enemies = World.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Events.RaiseEnemyDespawned(new EnemyDespawnedEvent(enemies[i].Id));
            }

            enemies.Clear();
        }
    }
}
