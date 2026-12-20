using System;

namespace IdleIdle.Core.Stats
{
    /// <summary>
    /// Atributos de combate de um personagem (herói ou inimigo).
    /// </summary>
    /// <remarks>
    /// É um <c>struct</c> com campos públicos de propósito: é copiado barato, fica contíguo em
    /// arrays (bom para o cache da CPU no tick) e é serializável pelo Unity, então os assets de
    /// balanceamento em <c>Data</c> usam este mesmo tipo, sem precisar de conversão.
    /// </remarks>
    [Serializable]
    public struct CombatStats
    {
        /// <summary>Vida máxima.</summary>
        public float MaxHealth;

        /// <summary>Dano base de cada ataque, antes da defesa do alvo e do crítico.</summary>
        public float Attack;

        /// <summary>Quantos ataques o personagem faz por segundo.</summary>
        public float AttacksPerSecond;

        /// <summary>Distância máxima, em unidades do mundo, em que o personagem consegue atacar.</summary>
        public float AttackRange;

        /// <summary>Velocidade de movimento, em unidades do mundo por segundo.</summary>
        public float MoveSpeed;

        /// <summary>Defesa: reduz o dano recebido (ver <see cref="Formulas.DamageFormula"/>).</summary>
        public float Defense;

        /// <summary>Chance de acerto crítico, de 0 (nunca) a 1 (sempre).</summary>
        public float CritChance;

        /// <summary>Multiplicador de dano do crítico (2 = dano dobrado).</summary>
        public float CritMultiplier;

        /// <summary>Fração do dano causado que volta como vida (0,05 = cura 5% do dano). Vem do Roubo de vida.</summary>
        public float LifeSteal;

        /// <summary>
        /// Tempo em segundos entre dois ataques. Infinito quando <see cref="AttacksPerSecond"/>
        /// é zero, ou seja, o personagem nunca ataca.
        /// </summary>
        public float AttackInterval => AttacksPerSecond > 0f ? 1f / AttacksPerSecond : float.PositiveInfinity;
    }
}
