using System.Numerics;
using IdleIdle.Core.Skills;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Uma flecha em voo. Fica num array contíguo dentro de <see cref="ProjectileBuffer"/> e é alterada
    /// por referência, sem alocação. O dano já vem sorteado no disparo (inclusive o crítico).
    /// </summary>
    public struct ProjectileState
    {
        /// <summary>Identificador único, usado pela Presentation para achar o desenho da flecha.</summary>
        public int Id;

        /// <summary>Inimigo perseguido.</summary>
        public int TargetEnemyId;

        /// <summary>Onde a flecha saiu do arco (a Presentation usa para desenhar o arco da trajetória).</summary>
        public Vector2 StartPosition;

        /// <summary>Posição atual.</summary>
        public Vector2 Position;

        /// <summary>Posição no tick anterior, para interpolação na tela.</summary>
        public Vector2 PreviousPosition;

        /// <summary>Último ponto conhecido do alvo. Se o alvo sumir, a flecha termina aqui sem acertar.</summary>
        public Vector2 TargetPosition;

        /// <summary>Velocidade, em unidades do mundo por segundo.</summary>
        public float Speed;

        /// <summary>Dano aplicado ao acertar.</summary>
        public float Damage;

        /// <summary>Se o disparo foi crítico.</summary>
        public bool IsCritical;

        /// <summary>Efeito ao acertar (fogo ou gelo das habilidades). Comum: nenhum.</summary>
        public ArrowEffect Effect;

        /// <summary>Se a flecha já atravessou um monstro (Flecha perfurante atravessa uma vez só).</summary>
        public bool HasPierced;

        /// <summary>Quantas vezes a flecha já quicou (Ricochete).</summary>
        public int Ricochets;

        /// <summary>
        /// Se a flecha saiu de um monstro (atravessou ou quicou) em vez do arco: a tela desenha a saída na altura
        /// do corpo do monstro, não na mão do herói.
        /// </summary>
        public bool IsRedirected => HasPierced || Ricochets > 0;
    }
}
