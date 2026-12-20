using System;

namespace IdleIdle.Core.Simulation
{
    /// <summary>
    /// Tudo o que a simulação avisa para fora. É a única "saída" do Core:
    /// Presentation (boneco, inimigos, efeitos) e UI (HUD) se inscrevem aqui para reagir.
    /// </summary>
    /// <remarks>
    /// Só o Core dispara (os métodos <c>Raise</c> são <c>internal</c>). Os eventos são disparados
    /// dentro do tick, então quem escuta deve ser rápido e não alocar memória.
    /// </remarks>
    public sealed class GameEvents
    {
        /// <summary>Um inimigo nasceu.</summary>
        public event Action<EnemySpawnedEvent> EnemySpawned;

        /// <summary>O herói acertou um inimigo.</summary>
        public event Action<EnemyHitEvent> EnemyHit;

        /// <summary>Um inimigo foi derrotado.</summary>
        public event Action<EnemyDiedEvent> EnemyDied;

        /// <summary>Um inimigo saiu do mundo sem ser derrotado.</summary>
        public event Action<EnemyDespawnedEvent> EnemyDespawned;

        /// <summary>Um inimigo acertou o herói.</summary>
        public event Action<HeroHitEvent> HeroHit;

        /// <summary>O herói caiu (vida chegou a zero) e a fase recomeçou.</summary>
        public event Action HeroDefeated;

        /// <summary>O ouro mudou. Recebe o total atual.</summary>
        public event Action<double> GoldChanged;

        /// <summary>A fase mudou. Recebe o número da fase atual.</summary>
        public event Action<int> StageChanged;

        /// <summary>O nível do herói mudou. Recebe o nível atual.</summary>
        public event Action<int> HeroLevelChanged;

        /// <summary>O herói disparou um ataque.</summary>
        public event Action<HeroAttackedEvent> HeroAttacked;

        /// <summary>Uma flecha foi disparada.</summary>
        public event Action<ProjectileFiredEvent> ProjectileFired;

        /// <summary>Uma flecha chegou ao destino (acertou ou não) e saiu do mundo.</summary>
        public event Action<ProjectileEndedEvent> ProjectileEnded;

        /// <summary>Uma flecha acertou e seguiu para outro monstro (Flecha perfurante ou Ricochete).</summary>
        public event Action<ProjectileRedirectedEvent> ProjectileRedirected;

        /// <summary>
        /// O mundo foi deslocado em X para voltar à origem (ver <c>WorldRecenterSystem</c>). Recebe o
        /// deslocamento (negativo). Quem guarda posições do mundo fora do Core soma este valor a elas.
        /// </summary>
        public event Action<float> WorldRecentered;

        /// <summary>Os atributos mudaram (ponto comprado, nível novo ou save carregado).</summary>
        public event Action AttributesChanged;

        /// <summary>O XP do herói mudou (abate, nível novo ou save carregado). A barra de XP escuta.</summary>
        public event Action ExperienceChanged;

        /// <summary>
        /// O andamento da fase mudou: abate contado, chefe entrou, venceu ou perdeu, modo treino ligado
        /// ou desligado. A faixa da fase na HUD escuta.
        /// </summary>
        public event Action StageProgressChanged;

        /// <summary>Uma conquista foi desbloqueada. Recebe o índice dela no balanceamento.</summary>
        public event Action<int> AchievementUnlocked;

        /// <summary>O jogador renasceu: Almas e renascimentos mudaram e a jornada recomeçou.</summary>
        public event Action Reborn;

        /// <summary>O herói recuperou vida pelo Roubo de vida (valor = vida curada).</summary>
        public event Action<float> HeroHealed;

        /// <summary>O herói usou uma habilidade ativa (a tela toca o efeito dela).</summary>
        public event Action<SkillCastEvent> SkillCast;

        /// <summary>Mudou a escolha de usar as habilidades sozinho (botão Auto).</summary>
        public event Action SkillAutoCastChanged;

        /// <summary>Mudou a velocidade do jogo (1x, 2x, 3x). O App ajusta o relógio; a UI, o botão.</summary>
        public event Action<int> GameSpeedChanged;

        /// <summary>Um monstro atirador arremessou um projétil no herói (a tela toca o golpe e desenha o projétil).</summary>
        public event Action<EnemyShotFiredEvent> EnemyShotFired;

        /// <summary>Um projétil de monstro chegou (acertou o herói ou não) e saiu do mundo.</summary>
        public event Action<EnemyShotEndedEvent> EnemyShotEnded;

        internal void RaiseEnemyShotFired(EnemyShotFiredEvent data) => EnemyShotFired?.Invoke(data);

        internal void RaiseEnemyShotEnded(EnemyShotEndedEvent data) => EnemyShotEnded?.Invoke(data);

        internal void RaiseEnemySpawned(EnemySpawnedEvent data) => EnemySpawned?.Invoke(data);

        internal void RaiseEnemyHit(EnemyHitEvent data) => EnemyHit?.Invoke(data);

        internal void RaiseEnemyDied(EnemyDiedEvent data) => EnemyDied?.Invoke(data);

        internal void RaiseEnemyDespawned(EnemyDespawnedEvent data) => EnemyDespawned?.Invoke(data);

        internal void RaiseHeroHit(HeroHitEvent data) => HeroHit?.Invoke(data);

        internal void RaiseHeroDefeated() => HeroDefeated?.Invoke();

        internal void RaiseGoldChanged(double gold) => GoldChanged?.Invoke(gold);

        internal void RaiseStageChanged(int stage) => StageChanged?.Invoke(stage);

        internal void RaiseHeroLevelChanged(int level) => HeroLevelChanged?.Invoke(level);

        internal void RaiseHeroAttacked(HeroAttackedEvent data) => HeroAttacked?.Invoke(data);

        internal void RaiseProjectileFired(ProjectileFiredEvent data) => ProjectileFired?.Invoke(data);

        internal void RaiseProjectileEnded(ProjectileEndedEvent data) => ProjectileEnded?.Invoke(data);

        internal void RaiseProjectileRedirected(ProjectileRedirectedEvent data) => ProjectileRedirected?.Invoke(data);

        internal void RaiseWorldRecentered(float shiftX) => WorldRecentered?.Invoke(shiftX);

        internal void RaiseAttributesChanged() => AttributesChanged?.Invoke();

        internal void RaiseExperienceChanged() => ExperienceChanged?.Invoke();

        internal void RaiseStageProgressChanged() => StageProgressChanged?.Invoke();

        internal void RaiseAchievementUnlocked(int index) => AchievementUnlocked?.Invoke(index);

        internal void RaiseReborn() => Reborn?.Invoke();

        internal void RaiseHeroHealed(float amount) => HeroHealed?.Invoke(amount);

        internal void RaiseSkillCast(SkillCastEvent data) => SkillCast?.Invoke(data);

        internal void RaiseSkillAutoCastChanged() => SkillAutoCastChanged?.Invoke();

        internal void RaiseGameSpeedChanged(int speed) => GameSpeedChanged?.Invoke(speed);
    }
}
