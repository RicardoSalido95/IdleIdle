using System;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Quanto o Roubo de vida cura a cada acerto. Função pura. Documentado em <c>docs/regras/atributos.md</c>.
    /// </summary>
    public static class LifeStealFormula
    {
        /// <summary>
        /// Vida curada por um acerto.
        /// <para>cura = min(dano × rouboDeVida, vidaMáx − vidaAtual)</para>
        /// Nunca negativa: dano, fração ou espaço para curar zerados (ou inválidos) dão cura zero.
        /// </summary>
        /// <param name="damageDealt">Dano que tirou vida do monstro (sem o excesso além da vida dele).</param>
        /// <param name="lifeSteal">Fração do dano que vira vida (0,05 = 5%).</param>
        /// <param name="health">Vida atual do herói.</param>
        /// <param name="maxHealth">Vida máxima do herói.</param>
        public static float Heal(float damageDealt, float lifeSteal, float health, float maxHealth)
        {
            if (!(damageDealt > 0f) || !(lifeSteal > 0f))
            {
                return 0f; // "!(x > 0)" também pega NaN
            }

            float missing = maxHealth - health;
            if (!(missing > 0f))
            {
                return 0f;
            }

            // Em double: dano perto do maior float vezes a fração ainda cabe, sem virar infinito.
            double heal = (double)damageDealt * lifeSteal;
            return (float)Math.Min(heal, missing);
        }
    }
}
