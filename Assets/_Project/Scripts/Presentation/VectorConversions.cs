using UnityEngine;
using SimVector2 = System.Numerics.Vector2;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Converte posições do Core (<c>System.Numerics.Vector2</c>) para posições do Unity.
    /// </summary>
    public static class VectorConversions
    {
        /// <summary>Posição do Core para posição no mundo do Unity (plano XY, 2D).</summary>
        public static Vector3 ToWorld(SimVector2 position)
        {
            return new Vector3(position.X, position.Y, 0f);
        }

        /// <summary>
        /// Posição suavizada entre o tick anterior e o atual.
        /// <para>posição = anterior + (atual − anterior) × alpha</para>
        /// </summary>
        /// <param name="alpha">Fração do caminho até o próximo tick, de 0 a 1.</param>
        public static Vector3 Interpolate(SimVector2 previous, SimVector2 current, float alpha)
        {
            return ToWorld(SimVector2.Lerp(previous, current, alpha));
        }
    }
}
