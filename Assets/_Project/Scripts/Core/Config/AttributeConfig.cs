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

        /// <summary>Preço da Força.</summary>
        public AttributeCostConfig StrengthCost;

        /// <summary>Preço da Vida.</summary>
        public AttributeCostConfig VitalityCost;

        /// <summary>Preço da Defesa.</summary>
        public AttributeCostConfig DefenseCost;

        /// <summary>Preço da Velocidade de ataque.</summary>
        public AttributeCostConfig AttackSpeedCost;

        /// <summary>Preço do atributo informado.</summary>
        public readonly AttributeCostConfig CostFor(HeroAttribute attribute)
        {
            switch (attribute)
            {
                case HeroAttribute.Strength: return StrengthCost;
                case HeroAttribute.Vitality: return VitalityCost;
                case HeroAttribute.Defense: return DefenseCost;
                case HeroAttribute.AttackSpeed: return AttackSpeedCost;
                default: throw new ArgumentOutOfRangeException(nameof(attribute), attribute, null);
            }
        }
    }
}
