using System;
using IdleIdle.Core.Common;
using IdleIdle.Core.Config;

namespace IdleIdle.Core.Achievements
{
    /// <summary>
    /// Quais conquistas já foram desbloqueadas e a soma dos bônus delas.
    /// Regra em <c>docs/regras/conquistas.md</c>.
    /// </summary>
    public sealed class AchievementProgress
    {
        private readonly AchievementConfig _config;
        private readonly bool[] _unlocked;

        /// <summary>Cria o progresso com tudo bloqueado.</summary>
        public AchievementProgress(AchievementConfig config)
        {
            _config = config;
            _unlocked = new bool[config.Count];
        }

        /// <summary>Quantas conquistas existem.</summary>
        public int Count => _unlocked.Length;

        /// <summary>Quantas já foram desbloqueadas.</summary>
        public int UnlockedCount { get; private set; }

        /// <summary>Soma dos bônus das conquistas desbloqueadas, em fração (0,15 = +15%).</summary>
        public double TotalBonus { get; private set; }

        /// <summary>Definição da conquista de índice <paramref name="index"/>.</summary>
        public AchievementDefinition Definition(int index) => _config.Definitions[index];

        /// <summary>Se a conquista de índice <paramref name="index"/> já foi desbloqueada.</summary>
        public bool IsUnlocked(int index) => _unlocked[index];

        /// <summary>Desbloqueia a conquista e soma o bônus dela.</summary>
        /// <returns><c>true</c> se estava bloqueada.</returns>
        internal bool Unlock(int index)
        {
            if (_unlocked[index])
            {
                return false;
            }

            _unlocked[index] = true;
            UnlockedCount++;
            TotalBonus = SaturatingMath.Add(TotalBonus, Math.Max(0d, _config.Definitions[index].Bonus));
            return true;
        }

        /// <summary>Lista de desbloqueadas, para o save (cópia nova; só chamar ao salvar).</summary>
        public bool[] ToArray() => (bool[])_unlocked.Clone();

        /// <summary>
        /// Restaura do save. Lista menor (save antigo) deixa o resto bloqueado; maior (conquista removida
        /// do balanceamento) ignora o excesso.
        /// </summary>
        internal void Restore(bool[] unlocked)
        {
            Array.Clear(_unlocked, 0, _unlocked.Length);
            UnlockedCount = 0;
            TotalBonus = 0d;
            if (unlocked == null)
            {
                return;
            }

            int count = Math.Min(unlocked.Length, _unlocked.Length);
            for (int i = 0; i < count; i++)
            {
                if (unlocked[i])
                {
                    Unlock(i);
                }
            }
        }
    }
}
