using System;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Animação quadro a quadro: uma sequência de sprites tocada numa velocidade fixa. Usada pelos
    /// monstros com folha de animação (andar, parado, golpe, dano, morte).
    /// </summary>
    [Serializable]
    public struct FrameClip
    {
        /// <summary>Quadros na ordem. Todos com o mesmo tamanho e os pés no mesmo ponto.</summary>
        public Sprite[] Frames;

        /// <summary>Quadros por segundo.</summary>
        public float FramesPerSecond;

        /// <summary>Se tem quadros para tocar.</summary>
        public bool HasFrames => Frames != null && Frames.Length > 0;

        /// <summary>Duração de uma volta completa, em segundos.</summary>
        public float Duration => HasFrames && FramesPerSecond > 0f ? Frames.Length / FramesPerSecond : 0f;

        /// <summary>Quadro do instante <paramref name="time"/> (segundos desde o início).</summary>
        /// <param name="time">Tempo desde o início da animação.</param>
        /// <param name="loop">Repete do começo (andar, parado) ou para no último quadro (golpe, morte).</param>
        public Sprite FrameAt(float time, bool loop)
        {
            int count = Frames.Length;
            int index = (int)(time * FramesPerSecond);
            index = loop ? index % count : Mathf.Min(index, count - 1);
            return Frames[Mathf.Max(0, index)];
        }
    }
}
