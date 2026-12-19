using System.Numerics;

namespace IdleIdle.Core.Combat
{
    /// <summary>
    /// Regras pequenas de combate compartilhadas pelos sistemas.
    /// </summary>
    public static class CombatRules
    {
        /// <summary>
        /// Folga somada ao alcance. O movimento para exatamente na distância do alcance e o
        /// arredondamento de float pode deixar o personagem um fio além dela; sem a folga ele
        /// ficaria parado sem conseguir atacar.
        /// </summary>
        public const float RangeTolerance = 0.01f;

        /// <summary>Se <paramref name="target"/> está ao alcance de quem está em <paramref name="attacker"/>.</summary>
        public static bool IsInRange(Vector2 attacker, Vector2 target, float attackRange)
        {
            float reach = attackRange + RangeTolerance;
            return Vector2.DistanceSquared(attacker, target) <= reach * reach;
        }
    }
}
