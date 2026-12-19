using System.Numerics;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Enemies
{
    /// <summary>
    /// Estado de um inimigo vivo. Fica num array contíguo dentro de <see cref="EnemyBuffer"/>
    /// e é alterado por referência (<c>ref</c>), sem cópias e sem alocação.
    /// </summary>
    public struct EnemyState
    {
        /// <summary>Identificador único, usado pela Presentation para achar o boneco certo.</summary>
        public int Id;

        /// <summary>Posição no mundo.</summary>
        public Vector2 Position;

        /// <summary>Posição no tick anterior, para interpolação na tela.</summary>
        public Vector2 PreviousPosition;

        /// <summary>Vida atual.</summary>
        public float Health;

        /// <summary>Atributos (já escalados pela fase em que nasceu).</summary>
        public CombatStats Stats;

        /// <summary>Segundos até o próximo ataque.</summary>
        public float AttackCooldown;

        /// <summary>Ouro dado ao morrer.</summary>
        public double GoldReward;

        /// <summary>Se o inimigo ainda está vivo.</summary>
        public bool IsAlive => Health > 0f;
    }
}
