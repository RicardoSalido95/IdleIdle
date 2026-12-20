using System.Numerics;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Um projétil arremessado por um monstro atirador, voando até o herói. Fica num
    /// <see cref="Common.FixedBuffer{T}"/> e é alterado por referência, sem alocação. O dano já vem
    /// sorteado no arremesso (inclusive o crítico e a defesa do herói naquele momento).
    /// </summary>
    public struct EnemyShotState
    {
        /// <summary>Identificador único, usado pela Presentation para achar o desenho do projétil.</summary>
        public int Id;

        /// <summary>Monstro que arremessou (pode já ter morrido; o projétil segue voando).</summary>
        public int SourceEnemyId;

        /// <summary>Onde o projétil saiu (a Presentation usa para desenhar o arco da trajetória).</summary>
        public Vector2 StartPosition;

        /// <summary>Posição atual.</summary>
        public Vector2 Position;

        /// <summary>Posição no tick anterior, para interpolação na tela.</summary>
        public Vector2 PreviousPosition;

        /// <summary>Última posição conhecida do herói (o projétil persegue o herói).</summary>
        public Vector2 TargetPosition;

        /// <summary>Velocidade, em unidades do mundo por segundo.</summary>
        public float Speed;

        /// <summary>Dano aplicado ao herói na chegada.</summary>
        public float Damage;

        /// <summary>Se o arremesso foi crítico.</summary>
        public bool IsCritical;
    }
}
