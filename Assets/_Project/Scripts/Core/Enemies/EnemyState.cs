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

        /// <summary>Tipo do monstro (0 a <c>EnemyConfig.KindCount</c> − 1). Só muda a aparência.</summary>
        public int Kind;

        /// <summary>
        /// Dano de flechas já disparadas que ainda estão no ar rumo a este inimigo. O herói não atira
        /// em quem já vai morrer com elas (evita flecha desperdiçada). Ver <c>ProjectileSystem</c>.
        /// </summary>
        public float IncomingDamage;

        /// <summary>Ouro dado ao morrer.</summary>
        public double GoldReward;

        /// <summary>XP dado ao morrer.</summary>
        public double ExperienceReward;

        /// <summary>Se é o chefe da fase. Derrotá-lo avança a fase; ver <c>docs/regras/chefes.md</c>.</summary>
        public bool IsBoss;

        /// <summary>Se o inimigo ainda está vivo.</summary>
        public bool IsAlive => Health > 0f;

        /// <summary>Se ainda vale atirar: vivo e a vida passa do dano que já está a caminho.</summary>
        public bool IsTargetable => Health - IncomingDamage > 0f;
    }
}
