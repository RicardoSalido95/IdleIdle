using IdleIdle.Core.Common;
using IdleIdle.Core.Config;
using IdleIdle.Core.Stats;

namespace IdleIdle.Core.Formulas
{
    /// <summary>
    /// Tipos de monstro: sorteio do tipo pela fase e como cada tipo muda atributos e recompensa do
    /// monstro comum. Regra em <c>docs/regras/inimigos.md</c>.
    /// </summary>
    public static class EnemyKindFormula
    {
        /// <summary>Tipo usado quando nenhum tipo está liberado (o primeiro da lista, o comum).</summary>
        public const int FallbackKind = 0;

        /// <summary>
        /// Se o tipo pode aparecer na fase: peso maior que zero e fase ≥ primeira fase do tipo.
        /// Com <paramref name="meleeOnly"/>, só tipos que atacam de perto (o chefe nunca é atirador).
        /// </summary>
        public static bool IsAvailable(in EnemyKindConfig kind, int stage, bool meleeOnly)
        {
            return kind.SpawnWeight > 0f
                && stage >= kind.FirstStage
                && (!meleeOnly || !IsRanged(kind));
        }

        /// <summary>Se o tipo ataca de longe, com projétil.</summary>
        public static bool IsRanged(in EnemyKindConfig kind)
        {
            return kind.ProjectileSpeed > 0f;
        }

        /// <summary>
        /// Sorteia um tipo entre os liberados na fase, proporcional ao peso:
        /// <para>chance(tipo) = peso(tipo) ÷ soma dos pesos liberados</para>
        /// </summary>
        /// <param name="roll">Número sorteado em [0, 1).</param>
        /// <returns>Índice do tipo; <see cref="FallbackKind"/> se nenhum estiver liberado.</returns>
        public static int PickKind(EnemyKindConfig[] kinds, int stage, float roll, bool meleeOnly)
        {
            float total = TotalWeight(kinds, stage, meleeOnly);
            if (!(total > 0f))
            {
                return FallbackKind;
            }

            // Anda pela lista descontando os pesos até o sorteio "cair" dentro de um tipo.
            float remaining = roll * total;
            int last = FallbackKind;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (!IsAvailable(kinds[i], stage, meleeOnly))
                {
                    continue;
                }

                last = i;
                remaining -= kinds[i].SpawnWeight;
                if (remaining < 0f)
                {
                    return i;
                }
            }

            // Arredondamento de float com roll quase 1: fica com o último liberado.
            return last;
        }

        /// <summary>
        /// Atributos do monstro do tipo, a partir do monstro comum da fase:
        /// <para>vida = vida × multVida; ataque = ataque × multAtaque</para>
        /// <para>velocidade = velocidade × multVelocidade; ataquesPorSegundo = ataquesPorSegundo × multRitmo</para>
        /// <para>alcance = alcance do tipo (se maior que zero)</para>
        /// </summary>
        public static CombatStats ApplyToStats(CombatStats stats, in EnemyKindConfig kind)
        {
            stats.MaxHealth = SaturatingMath.Finite(stats.MaxHealth * Multiplier(kind.HealthMultiplier));
            stats.Attack = SaturatingMath.Finite(stats.Attack * Multiplier(kind.AttackMultiplier));
            stats.MoveSpeed *= Multiplier(kind.MoveSpeedMultiplier);
            stats.AttacksPerSecond *= Multiplier(kind.AttackSpeedMultiplier);
            if (kind.AttackRange > 0f)
            {
                stats.AttackRange = kind.AttackRange;
            }

            return stats;
        }

        /// <summary>
        /// Ouro ou XP do monstro do tipo.
        /// <para>recompensa = recompensaDaFase × multRecompensa</para>
        /// </summary>
        public static double ApplyToReward(double reward, in EnemyKindConfig kind)
        {
            double multiplier = kind.RewardMultiplier > 0d ? kind.RewardMultiplier : 1d;
            return SaturatingMath.Finite(reward * multiplier);
        }

        /// <summary>
        /// Médias ponderadas pelo peso dos tipos liberados na fase, para o ganho offline estimar o
        /// monstro "médio":
        /// <para>vidaMédia = Σ(peso × multVida) ÷ Σpeso; recompensaMédia = Σ(peso × multRecompensa) ÷ Σpeso</para>
        /// A média da vida (e não da velocidade de abate) é a certa: o tempo para matar cresce em linha
        /// reta com a vida, então o tempo médio por abate é dano por segundo ÷ vida média.
        /// Sem tipos liberados, as duas médias são 1.
        /// </summary>
        public static void AverageMultipliers(EnemyKindConfig[] kinds, int stage, out double health, out double reward)
        {
            health = 1d;
            reward = 1d;
            double total = TotalWeight(kinds, stage, meleeOnly: false);
            if (!(total > 0d))
            {
                return;
            }

            double healthSum = 0d;
            double rewardSum = 0d;
            for (int i = 0; i < kinds.Length; i++)
            {
                ref readonly EnemyKindConfig kind = ref kinds[i];
                if (!IsAvailable(kind, stage, meleeOnly: false))
                {
                    continue;
                }

                healthSum += kind.SpawnWeight * Multiplier(kind.HealthMultiplier);
                rewardSum += kind.SpawnWeight * (kind.RewardMultiplier > 0d ? kind.RewardMultiplier : 1d);
            }

            health = healthSum / total;
            reward = rewardSum / total;
        }

        private static float TotalWeight(EnemyKindConfig[] kinds, int stage, bool meleeOnly)
        {
            if (kinds == null)
            {
                return 0f;
            }

            float total = 0f;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (IsAvailable(kinds[i], stage, meleeOnly))
                {
                    total += kinds[i].SpawnWeight;
                }
            }

            return total;
        }

        // Multiplicador zero ou negativo (campo não preenchido) vale 1: nunca cria monstro de vida zero.
        private static float Multiplier(float value)
        {
            return value > 0f ? value : 1f;
        }
    }
}
