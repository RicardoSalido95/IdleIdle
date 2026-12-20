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

        /// <summary>
        /// Tipo do monstro (ver <see cref="EnemyKind"/>). Com a lista de tipos do balanceamento vazia,
        /// vai de 0 a <c>EnemyConfig.KindCount</c> − 1 e só muda a aparência.
        /// </summary>
        public int Kind;

        /// <summary>
        /// Velocidade do projétil que este monstro arremessa (copiada do tipo ao nascer). Zero = ataca
        /// de perto, com dano na hora. Ver <c>Combat/EnemyShotSystem</c>.
        /// </summary>
        public float ProjectileSpeed;

        /// <summary>Se ataca de longe, com projétil.</summary>
        public bool IsRanged => ProjectileSpeed > 0f;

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

        /// <summary>Segundos que o monstro ainda fica queimando (Flecha de fogo). Zero = não queima.</summary>
        public float BurnRemaining;

        /// <summary>Dano por segundo da queimadura atual (já passado pela defesa).</summary>
        public float BurnDamagePerSecond;

        /// <summary>Segundos até o próximo pulso de dano da queimadura.</summary>
        public float BurnTickTimer;

        /// <summary>Segundos que o monstro ainda fica lento (Flecha de gelo). Zero = velocidade normal.</summary>
        public float SlowRemaining;

        /// <summary>Quanto da velocidade sobra enquanto lento (1 = normal, 0,5 = metade).</summary>
        public float SlowSpeedFactor;

        /// <summary>Se está queimando agora.</summary>
        public bool IsBurning => BurnRemaining > 0f;

        /// <summary>Se está lento agora.</summary>
        public bool IsSlowed => SlowRemaining > 0f;

        /// <summary>Fator de velocidade de movimento e de ataque (1 = normal; menor enquanto lento).</summary>
        public float SpeedFactor => SlowRemaining > 0f ? SlowSpeedFactor : 1f;

        /// <summary>Se o inimigo ainda está vivo.</summary>
        public bool IsAlive => Health > 0f;

        /// <summary>Se ainda vale atirar: vivo e a vida passa do dano que já está a caminho.</summary>
        public bool IsTargetable => Health - IncomingDamage > 0f;
    }
}
