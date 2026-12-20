using System;
using IdleIdle.Core.Attributes;

namespace IdleIdle.Core.Config
{
    /// <summary>Preço em ouro de um atributo: quanto custa o primeiro ponto e quanto o preço sobe a cada ponto.</summary>
    [Serializable]
    public struct AttributeCostConfig
    {
        /// <summary>Preço do primeiro ponto.</summary>
        public double BaseCost;

        /// <summary>Quanto o preço é multiplicado a cada ponto comprado neste atributo (1,1 = +10%).</summary>
        public double Growth;
    }

    /// <summary>
    /// Balanceamento dos atributos: quanto cada ponto rende e quanto custa em ouro.
    /// Fórmulas em <see cref="Formulas.AttributeFormula"/>, <see cref="Formulas.AttributeCostFormula"/>
    /// e em <c>docs/regras/atributos.md</c>.
    /// </summary>
    [Serializable]
    public struct AttributeConfig
    {
        /// <summary>
        /// Quanto cada ponto de Força multiplica o ataque, em fração (0,15 = cada ponto dá +15% sobre o total).
        /// Juros compostos: é o que deixa o herói crescer no mesmo ritmo exponencial dos monstros.
        /// </summary>
        public float AttackGrowthPerStrength;

        /// <summary>Quanto cada ponto de Vida multiplica a vida máxima, em fração (0,1 = +10% sobre o total).</summary>
        public float HealthGrowthPerVitality;

        /// <summary>Defesa somada por ponto de Defesa.</summary>
        public float DefensePerPoint;

        /// <summary>Fração somada aos ataques por segundo por ponto de Velocidade (0,05 = +5% do valor base).</summary>
        public float AttackSpeedPerPoint;

        /// <summary>Teto de ataques por segundo, para a velocidade não crescer sem limite.</summary>
        public float MaxAttacksPerSecond;

        /// <summary>Chance de crítico somada por ponto de Precisão (0,005 = +0,5 ponto percentual).</summary>
        public float CritChancePerPrecision;

        /// <summary>Teto da chance de crítico (0,6 = 60%), para o crítico continuar sendo surpresa.</summary>
        public float MaxCritChance;

        /// <summary>Multiplicador de crítico somado por ponto de Golpe fatal (0,05 = crítico +5% do dano).</summary>
        public float CritDamagePerPoint;

        /// <summary>Roubo de vida somado por ponto (0,002 = cura 0,2% do dano causado).</summary>
        public float LifeStealPerPoint;

        /// <summary>Teto do roubo de vida (0,25 = cura no máximo 25% do dano), senão o herói fica imortal.</summary>
        public float MaxLifeSteal;

        /// <summary>Ouro a mais por ponto de Ganância, em fração (0,05 = +5% de ouro por ponto).</summary>
        public float GoldBonusPerGreed;

        /// <summary>Preço da Força.</summary>
        public AttributeCostConfig StrengthCost;

        /// <summary>Preço da Vida.</summary>
        public AttributeCostConfig VitalityCost;

        /// <summary>Preço da Defesa.</summary>
        public AttributeCostConfig DefenseCost;

        /// <summary>Preço da Velocidade de ataque.</summary>
        public AttributeCostConfig AttackSpeedCost;

        /// <summary>Preço da Precisão.</summary>
        public AttributeCostConfig PrecisionCost;

        /// <summary>Preço do Golpe fatal.</summary>
        public AttributeCostConfig CritDamageCost;

        /// <summary>Preço do Roubo de vida.</summary>
        public AttributeCostConfig LifeStealCost;

        /// <summary>Preço da Ganância.</summary>
        public AttributeCostConfig GreedCost;

        /// <summary>Preço do atributo informado.</summary>
        public readonly AttributeCostConfig CostFor(HeroAttribute attribute)
        {
            switch (attribute)
            {
                case HeroAttribute.Strength: return StrengthCost;
                case HeroAttribute.Vitality: return VitalityCost;
                case HeroAttribute.Defense: return DefenseCost;
                case HeroAttribute.AttackSpeed: return AttackSpeedCost;
                case HeroAttribute.Precision: return PrecisionCost;
                case HeroAttribute.CritDamage: return CritDamageCost;
                case HeroAttribute.LifeSteal: return LifeStealCost;
                case HeroAttribute.Greed: return GreedCost;
                default: throw new ArgumentOutOfRangeException(nameof(attribute), attribute, null);
            }
        }
    }
}
