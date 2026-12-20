namespace IdleIdle.Core.Offline
{
    /// <summary>
    /// Resumo do ganho offline, para a tela "Bem-vindo de volta" mostrar o que o herói fez enquanto o
    /// jogo esteve fechado. Regra em <c>docs/regras/ganho-offline.md</c>.
    /// </summary>
    public readonly struct OfflineReport
    {
        /// <summary>Cria o resumo.</summary>
        public OfflineReport(double elapsedSeconds, double effectiveSeconds, double kills, double gold, double experience, int levelsGained)
        {
            ElapsedSeconds = elapsedSeconds;
            EffectiveSeconds = effectiveSeconds;
            Kills = kills;
            Gold = gold;
            Experience = experience;
            LevelsGained = levelsGained;
        }

        /// <summary>Tempo real fora do jogo, em segundos.</summary>
        public double ElapsedSeconds { get; }

        /// <summary>Tempo que contou para o ganho (limitado ao máximo offline), em segundos.</summary>
        public double EffectiveSeconds { get; }

        /// <summary>Monstros derrotados (estimados) no tempo fora.</summary>
        public double Kills { get; }

        /// <summary>Ouro creditado.</summary>
        public double Gold { get; }

        /// <summary>XP creditado.</summary>
        public double Experience { get; }

        /// <summary>Níveis que o herói subiu com o XP offline.</summary>
        public int LevelsGained { get; }

        /// <summary>Se o tempo fora passou do limite e parte dele não contou.</summary>
        public bool WasCapped => ElapsedSeconds > EffectiveSeconds;

        /// <summary>Se houve algum ganho para mostrar.</summary>
        public bool HasRewards => Gold > 0d || Experience > 0d;
    }
}
