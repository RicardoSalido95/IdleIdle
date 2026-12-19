using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Curvas das animações procedurais dos bonecos. Funções puras, sem estado: recebem o progresso
    /// (0 a 1) ou o tempo e devolvem quanto do efeito aplicar.
    /// </summary>
    public static class ProceduralMotion
    {
        /// <summary>
        /// Mola amortecida: começa em 1 e oscila até 0, passando do zero (o "balanço" depois de um tranco).
        /// <para>valor = e^(−amortecimento × t) × cos(2π × frequência × t)</para>
        /// </summary>
        /// <param name="seconds">Tempo desde o tranco.</param>
        /// <param name="frequency">Oscilações por segundo.</param>
        /// <param name="damping">Quão rápido para (maior = para antes).</param>
        public static float DampedSpring(float seconds, float frequency, float damping)
        {
            return Mathf.Exp(-damping * seconds) * Mathf.Cos(2f * Mathf.PI * frequency * seconds);
        }

        /// <summary>
        /// Entrada com sobra: vai de 0 a 1 passando um pouco de 1 antes de assentar (efeito "pop").
        /// <para>valor = 1 + (s + 1)(t − 1)³ + s(t − 1)²</para>
        /// </summary>
        /// <param name="t">Progresso, de 0 a 1.</param>
        /// <param name="overshoot">Quanto passa de 1 (1,7 ≈ 10%).</param>
        public static float EaseOutBack(float t, float overshoot = 1.70158f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }

        /// <summary>Desaceleração quadrática: rápido no começo, suave no fim. <para>valor = 1 − (1 − t)²</para></summary>
        public static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t;
        }

        /// <summary>Aceleração quadrática: suave no começo, rápido no fim. <para>valor = t²</para></summary>
        public static float EaseIn(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        /// <summary>
        /// Arco de pulo: sobe e desce como uma parábola, 0 no começo e no fim, 1 no meio.
        /// <para>valor = 4t(1 − t)</para>
        /// </summary>
        public static float Hop(float t)
        {
            t = Mathf.Clamp01(t);
            return 4f * t * (1f - t);
        }
    }
}
