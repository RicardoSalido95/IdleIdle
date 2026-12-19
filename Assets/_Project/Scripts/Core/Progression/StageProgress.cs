namespace IdleIdle.Core.Progression
{
    /// <summary>
    /// Fase atual e quantos inimigos já foram derrotados nela.
    /// Regra em <c>docs/regras/progressao.md</c>.
    /// </summary>
    public sealed class StageProgress
    {
        /// <summary>Número da primeira fase.</summary>
        public const int FirstStage = 1;

        /// <summary>Fase atual (começa em 1).</summary>
        public int Number { get; private set; } = FirstStage;

        /// <summary>Inimigos derrotados na fase atual.</summary>
        public int KillsInStage { get; private set; }

        /// <summary>
        /// Conta um inimigo derrotado e avança de fase ao atingir a meta.
        /// </summary>
        /// <param name="killsToAdvance">Meta de abates da fase.</param>
        /// <returns><c>true</c> se avançou de fase.</returns>
        public bool RegisterKill(int killsToAdvance)
        {
            KillsInStage++;
            if (KillsInStage < killsToAdvance)
            {
                return false;
            }

            KillsInStage = 0;
            if (Number == int.MaxValue)
            {
                return false; // última fase possível: Number++ estouraria o int
            }

            Number++;
            return true;
        }

        /// <summary>Zera os abates da fase atual (usado quando o herói cai).</summary>
        public void ResetKills()
        {
            KillsInStage = 0;
        }

        /// <summary>Define a fase direto (usado ao carregar o save). Valores abaixo de 1 viram 1.</summary>
        public void Restore(int stage)
        {
            Number = stage < FirstStage ? FirstStage : stage;
            KillsInStage = 0;
        }
    }
}
