namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Todo o balanceamento que a simulação precisa, reunido num objeto só.
    /// </summary>
    /// <remarks>
    /// O Core não conhece ScriptableObjects. Quem monta este objeto é a camada <c>Data</c>
    /// (<c>GameBalance.ToConfig()</c>) ou os testes. Depois de criado, não muda.
    /// </remarks>
    public sealed class GameConfig
    {
        /// <summary>Cria a configuração a partir de cada parte do balanceamento.</summary>
        public GameConfig(
            SimulationConfig simulation,
            HeroConfig hero,
            EnemyConfig enemy,
            StageConfig stage,
            OfflineConfig offline,
            AttributeConfig attributes,
            BossConfig boss,
            PrestigeConfig prestige,
            AchievementConfig achievements,
            SkillConfig skills = default,
            EnemyVarietyConfig enemyVariety = default,
            PassiveConfig passives = default)
        {
            Simulation = simulation;
            Hero = hero;
            Enemy = enemy;
            Stage = stage;
            Offline = offline;
            Attributes = attributes;
            Boss = boss;
            Prestige = prestige;
            Achievements = achievements;
            Skills = skills;
            EnemyVariety = enemyVariety;
            Passives = passives;
        }

        /// <summary>Passivas do arqueiro (Tiro múltiplo, Flecha perfurante, Ricochete). Padrão: nenhuma.</summary>
        public PassiveConfig Passives { get; }

        /// <summary>Chefes de fase.</summary>
        public BossConfig Boss { get; }

        /// <summary>Renascer (prestígio).</summary>
        public PrestigeConfig Prestige { get; }

        /// <summary>Conquistas.</summary>
        public AchievementConfig Achievements { get; }

        /// <summary>Relógio da simulação.</summary>
        public SimulationConfig Simulation { get; }

        /// <summary>Balanceamento do herói.</summary>
        public HeroConfig Hero { get; }

        /// <summary>Balanceamento dos inimigos.</summary>
        public EnemyConfig Enemy { get; }

        /// <summary>Regras das fases e do nascimento de inimigos.</summary>
        public StageConfig Stage { get; }

        /// <summary>Regras do ganho offline.</summary>
        public OfflineConfig Offline { get; }

        /// <summary>Pontos de atributo.</summary>
        public AttributeConfig Attributes { get; }

        /// <summary>
        /// Tipos de monstro com comportamento próprio (tanque, rápido, atirador). Padrão: nenhum, e o
        /// tipo só muda a aparência.
        /// </summary>
        public EnemyVarietyConfig EnemyVariety { get; }

        /// <summary>Habilidades ativas (liberação, recarga e força). Padrão: todas desligadas.</summary>
        public SkillConfig Skills { get; }
    }
}
