using System;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento dos pontos de atributo: quantos pontos cada nível dá e quanto cada ponto rende.
    /// Fórmulas em <see cref="Formulas.AttributeFormula"/> e em <c>docs/regras/atributos.md</c>.
    /// </summary>
    [Serializable]
    public struct AttributeConfig
    {
        /// <summary>Pontos ganhos a cada nível acima do 1.</summary>
        public int PointsPerLevel;

        /// <summary>Ataque somado por ponto de Força.</summary>
        public float AttackPerStrength;

        /// <summary>Vida máxima somada por ponto de Vida.</summary>
        public float HealthPerVitality;

        /// <summary>Defesa somada por ponto de Defesa.</summary>
        public float DefensePerPoint;

        /// <summary>Fração somada aos ataques por segundo por ponto de Velocidade (0,05 = +5% do valor base).</summary>
        public float AttackSpeedPerPoint;

        /// <summary>Teto de ataques por segundo, para a velocidade não crescer sem limite.</summary>
        public float MaxAttacksPerSecond;
    }
}
