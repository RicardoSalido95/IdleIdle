using IdleIdle.Core.Skills;

namespace IdleIdle.Core.Simulation
{
    // Dados dos eventos de GameEvents. São readonly structs: disparar um evento não aloca memória
    // (Action<T> com struct não faz boxing) e quem recebe não consegue alterar o dado.

    /// <summary>Um inimigo acabou de nascer.</summary>
    public readonly struct EnemySpawnedEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemySpawnedEvent(int enemyId, int kind, bool isBoss = false)
        {
            EnemyId = enemyId;
            Kind = kind;
            IsBoss = isBoss;
        }

        /// <summary>Identificador único do inimigo.</summary>
        public int EnemyId { get; }

        /// <summary>Tipo do monstro, para a Presentation escolher a aparência.</summary>
        public int Kind { get; }

        /// <summary>Se é o chefe da fase (mais forte; a Presentation aumenta o boneco).</summary>
        public bool IsBoss { get; }
    }

    /// <summary>Um monstro atirador arremessou um projétil no herói.</summary>
    public readonly struct EnemyShotFiredEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyShotFiredEvent(int shotId, int enemyId)
        {
            ShotId = shotId;
            EnemyId = enemyId;
        }

        /// <summary>Identificador único do projétil.</summary>
        public int ShotId { get; }

        /// <summary>Monstro que arremessou.</summary>
        public int EnemyId { get; }
    }

    /// <summary>Um projétil de monstro chegou ao destino e saiu do mundo.</summary>
    public readonly struct EnemyShotEndedEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyShotEndedEvent(int shotId, bool hitHero)
        {
            ShotId = shotId;
            HitHero = hitHero;
        }

        /// <summary>Projétil que terminou.</summary>
        public int ShotId { get; }

        /// <summary>Se acertou o herói (falso quando foi cancelado: herói caiu ou Renascer).</summary>
        public bool HitHero { get; }
    }

    /// <summary>O herói disparou um ataque (com ou sem flecha). Serve para tocar a animação de ataque.</summary>
    public readonly struct HeroAttackedEvent
    {
        /// <summary>Cria o evento.</summary>
        public HeroAttackedEvent(int targetEnemyId) { TargetEnemyId = targetEnemyId; }

        /// <summary>Inimigo que é o alvo do ataque.</summary>
        public int TargetEnemyId { get; }
    }

    /// <summary>Uma flecha saiu do arco.</summary>
    public readonly struct ProjectileFiredEvent
    {
        /// <summary>Cria o evento.</summary>
        public ProjectileFiredEvent(int projectileId, int targetEnemyId)
            : this(projectileId, targetEnemyId, ArrowEffect.None)
        {
        }

        /// <summary>Cria o evento de uma flecha com efeito (fogo ou gelo).</summary>
        public ProjectileFiredEvent(int projectileId, int targetEnemyId, ArrowEffect effect)
        {
            ProjectileId = projectileId;
            TargetEnemyId = targetEnemyId;
            Effect = effect;
        }

        /// <summary>Efeito da flecha: a tela pinta a flecha de fogo de laranja e a de gelo de azul.</summary>
        public ArrowEffect Effect { get; }

        /// <summary>Identificador único da flecha.</summary>
        public int ProjectileId { get; }

        /// <summary>Inimigo que a flecha persegue.</summary>
        public int TargetEnemyId { get; }
    }

    /// <summary>Uma flecha chegou ao destino e saiu do mundo.</summary>
    public readonly struct ProjectileEndedEvent
    {
        /// <summary>Cria o evento.</summary>
        public ProjectileEndedEvent(int projectileId, bool hitTarget)
        {
            ProjectileId = projectileId;
            HitTarget = hitTarget;
        }

        /// <summary>Flecha que terminou.</summary>
        public int ProjectileId { get; }

        /// <summary>Se acertou o alvo (falso quando o alvo sumiu antes, ex.: o herói caiu).</summary>
        public bool HitTarget { get; }
    }

    /// <summary>
    /// Uma flecha acertou e, pela Flecha perfurante ou pelo Ricochete, seguiu voando para outro monstro (não terminou).
    /// </summary>
    public readonly struct ProjectileRedirectedEvent
    {
        /// <summary>Cria o evento.</summary>
        public ProjectileRedirectedEvent(int projectileId, int newTargetEnemyId, bool pierced)
        {
            ProjectileId = projectileId;
            NewTargetEnemyId = newTargetEnemyId;
            Pierced = pierced;
        }

        /// <summary>Flecha que mudou de alvo.</summary>
        public int ProjectileId { get; }

        /// <summary>Monstro que ela persegue agora.</summary>
        public int NewTargetEnemyId { get; }

        /// <summary><c>true</c> se atravessou (Flecha perfurante); <c>false</c> se quicou (Ricochete).</summary>
        public bool Pierced { get; }
    }

    /// <summary>O herói acertou um inimigo.</summary>
    public readonly struct EnemyHitEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyHitEvent(int enemyId, float damage, bool isCritical, float x, float y)
            : this(enemyId, damage, isCritical, x, y, false)
        {
        }

        /// <summary>Cria o evento, dizendo se o dano veio de uma queimadura (dano ao longo do tempo).</summary>
        public EnemyHitEvent(int enemyId, float damage, bool isCritical, float x, float y, bool isBurn)
        {
            EnemyId = enemyId;
            Damage = damage;
            IsCritical = isCritical;
            X = x;
            Y = y;
            IsBurn = isBurn;
        }

        /// <summary>Inimigo atingido.</summary>
        public int EnemyId { get; }

        /// <summary>Dano causado.</summary>
        public float Damage { get; }

        /// <summary>Se o golpe foi crítico.</summary>
        public bool IsCritical { get; }

        /// <summary>Posição X do inimigo no mundo, na hora do golpe (para o número de dano).</summary>
        public float X { get; }

        /// <summary>Posição Y do inimigo no mundo, na hora do golpe (os pés).</summary>
        public float Y { get; }

        /// <summary>
        /// Se o dano é um pulso de queimadura (Flecha de fogo) e não um golpe: a tela mostra o número em
        /// outra cor e sem o tranco de acerto.
        /// </summary>
        public bool IsBurn { get; }
    }

    /// <summary>Um inimigo atingiu o herói.</summary>
    public readonly struct HeroHitEvent
    {
        /// <summary>Cria o evento.</summary>
        public HeroHitEvent(int attackerId, float damage, bool isCritical, float x, float y, bool isRanged = false)
        {
            AttackerId = attackerId;
            Damage = damage;
            IsCritical = isCritical;
            X = x;
            Y = y;
            IsRanged = isRanged;
        }

        /// <summary>Inimigo que atacou.</summary>
        public int AttackerId { get; }

        /// <summary>
        /// Se o dano veio de um projétil que chegou agora. A animação do golpe do monstro já tocou no
        /// arremesso (<see cref="EnemyShotFiredEvent"/>), então a tela não toca de novo.
        /// </summary>
        public bool IsRanged { get; }

        /// <summary>Dano causado.</summary>
        public float Damage { get; }

        /// <summary>Se o golpe foi crítico.</summary>
        public bool IsCritical { get; }

        /// <summary>Posição X do herói no mundo, na hora do golpe (para o número de dano).</summary>
        public float X { get; }

        /// <summary>Posição Y do herói no mundo, na hora do golpe (os pés).</summary>
        public float Y { get; }
    }

    /// <summary>Um inimigo foi derrotado e deu recompensa.</summary>
    public readonly struct EnemyDiedEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyDiedEvent(int enemyId, double goldReward, double experienceReward, float x, float y, bool isBoss = false)
        {
            IsBoss = isBoss;
            EnemyId = enemyId;
            GoldReward = goldReward;
            ExperienceReward = experienceReward;
            X = x;
            Y = y;
        }

        /// <summary>Inimigo derrotado.</summary>
        public int EnemyId { get; }

        /// <summary>Ouro ganho.</summary>
        public double GoldReward { get; }

        /// <summary>XP ganho (a UI mostra "+X XP" saindo daqui até a barra).</summary>
        public double ExperienceReward { get; }

        /// <summary>Posição X do inimigo no mundo, na hora da morte.</summary>
        public float X { get; }

        /// <summary>Posição Y do inimigo no mundo, na hora da morte (os pés).</summary>
        public float Y { get; }

        /// <summary>Se era o chefe da fase (a tela solta mais moedas).</summary>
        public bool IsBoss { get; }
    }

    /// <summary>O herói usou uma habilidade ativa.</summary>
    public readonly struct SkillCastEvent
    {
        /// <summary>Cria o evento.</summary>
        public SkillCastEvent(SkillId skill, int targetEnemyId, float x, float y)
        {
            Skill = skill;
            TargetEnemyId = targetEnemyId;
            X = x;
            Y = y;
        }

        /// <summary>Habilidade usada.</summary>
        public SkillId Skill { get; }

        /// <summary>Monstro mirado (o centro da Chuva, o alvo da flecha). Sem alvo no Foco do caçador: −1.</summary>
        public int TargetEnemyId { get; }

        /// <summary>Posição X do ponto mirado no mundo (para o efeito na tela).</summary>
        public float X { get; }

        /// <summary>Posição Y do ponto mirado no mundo (os pés).</summary>
        public float Y { get; }
    }

    /// <summary>Um inimigo saiu do mundo sem ser derrotado (ex.: o herói caiu e a fase reiniciou).</summary>
    public readonly struct EnemyDespawnedEvent
    {
        /// <summary>Cria o evento.</summary>
        public EnemyDespawnedEvent(int enemyId) { EnemyId = enemyId; }

        /// <summary>Inimigo removido.</summary>
        public int EnemyId { get; }
    }
}
