using System;

namespace IdleIdle.Core.Config
{
    /// <summary>
    /// Balanceamento do Renascer (prestígio): a partir de que fase dá para renascer, quantas Almas a
    /// jornada rende e quanto cada Alma fortalece o herói para sempre.
    /// Fórmulas em <see cref="Formulas.PrestigeFormula"/> e regra em <c>docs/regras/renascer.md</c>.
    /// </summary>
    [Serializable]
    public struct PrestigeConfig
    {
        /// <summary>Fase mínima (a maior alcançada na jornada) para o Renascer render Almas.</summary>
        public int UnlockStage;

        /// <summary>Almas ganhas ao renascer exatamente na fase mínima.</summary>
        public double SoulsAtUnlock;

        /// <summary>
        /// Expoente do crescimento das Almas com a fase (2 = dobrar a fase rende 4× as Almas). Maior
        /// que 1 recompensa ir mais longe antes de renascer.
        /// </summary>
        public double SoulsExponent;

        /// <summary>Bônus de dano e ouro de cada Alma, em fração (0,1 = +10% por Alma, somados).</summary>
        public double BonusPerSoul;
    }
}
