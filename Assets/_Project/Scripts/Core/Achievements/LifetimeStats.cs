using System;
using IdleIdle.Core.Common;

namespace IdleIdle.Core.Achievements
{
    /// <summary>
    /// Contadores da conta inteira, que não zeram ao renascer. Base das conquistas.
    /// Regra em <c>docs/regras/conquistas.md</c>.
    /// </summary>
    public sealed class LifetimeStats
    {
        /// <summary>Monstros derrotados no total (inclui chefes e abates offline).</summary>
        public double MonstersDefeated { get; private set; }

        /// <summary>Chefes derrotados no total.</summary>
        public int BossesDefeated { get; private set; }

        /// <summary>Maior fase já alcançada.</summary>
        public int HighestStage { get; private set; } = 1;

        /// <summary>Maior nível do herói já alcançado.</summary>
        public int HighestLevel { get; private set; } = 1;

        /// <summary>
        /// Marca de "algo mudou desde a última checagem das conquistas". Evita reavaliar a lista a cada
        /// tick sem necessidade.
        /// </summary>
        internal bool IsDirty { get; private set; }

        /// <summary>Valor atual do contador que a conquista mede.</summary>
        /// <param name="rebirths">Renascimentos (guardados no estado do Renascer, não aqui).</param>
        public double ValueFor(AchievementKind kind, int rebirths)
        {
            switch (kind)
            {
                case AchievementKind.MonstersDefeated: return MonstersDefeated;
                case AchievementKind.BossesDefeated: return BossesDefeated;
                case AchievementKind.StageReached: return HighestStage;
                case AchievementKind.HeroLevel: return HighestLevel;
                case AchievementKind.Rebirths: return rebirths;
                default: return 0d;
            }
        }

        /// <summary>Soma monstros derrotados (1 no combate, vários no ganho offline).</summary>
        internal void AddMonsters(double count)
        {
            if (count > 0d)
            {
                MonstersDefeated = SaturatingMath.Add(MonstersDefeated, count);
                IsDirty = true;
            }
        }

        /// <summary>Conta um chefe derrotado.</summary>
        internal void AddBoss()
        {
            if (BossesDefeated < int.MaxValue)
            {
                BossesDefeated++;
            }

            IsDirty = true;
        }

        /// <summary>Registra a fase alcançada, se for recorde.</summary>
        internal void ReachStage(int stage)
        {
            if (stage > HighestStage)
            {
                HighestStage = stage;
                IsDirty = true;
            }
        }

        /// <summary>Registra o nível alcançado, se for recorde.</summary>
        internal void ReachLevel(int level)
        {
            if (level > HighestLevel)
            {
                HighestLevel = level;
                IsDirty = true;
            }
        }

        /// <summary>Pede uma checagem das conquistas (ex.: depois de renascer).</summary>
        internal void MarkDirty() => IsDirty = true;

        /// <summary>Limpa a marca depois da checagem.</summary>
        internal void ClearDirty() => IsDirty = false;

        /// <summary>Define os contadores direto (usado ao carregar o save). Valores inválidos viram o mínimo.</summary>
        internal void Restore(double monsters, int bosses, int highestStage, int highestLevel)
        {
            MonstersDefeated = Math.Max(0d, SaturatingMath.Finite(monsters));
            BossesDefeated = Math.Max(0, bosses);
            HighestStage = Math.Max(1, highestStage);
            HighestLevel = Math.Max(1, highestLevel);
            IsDirty = true;
        }
    }
}
