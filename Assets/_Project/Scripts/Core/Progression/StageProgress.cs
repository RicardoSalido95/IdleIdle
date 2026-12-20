namespace IdleIdle.Core.Progression
{
    /// <summary>
    /// Fase atual, abates nela, o chefe da fase e o modo treino.
    /// Regras em <c>docs/regras/progressao.md</c> e <c>docs/regras/chefes.md</c>.
    /// </summary>
    /// <remarks>
    /// Cada fase pede <c>KillsToAdvance</c> abates; com a meta cumprida aparece o chefe, e só derrotá-lo
    /// avança a fase. Se o chefe vence (tempo esgotado ou herói caído), a fase entra em <b>modo treino</b>:
    /// o herói segue derrotando monstros comuns da mesma fase (ouro e XP) sem chamar o chefe, até o
    /// jogador desafiar de novo ou o herói ficar mais forte.
    /// </remarks>
    public sealed class StageProgress
    {
        /// <summary>Número da primeira fase.</summary>
        public const int FirstStage = 1;

        /// <summary>Fase atual (começa em 1).</summary>
        public int Number { get; private set; } = FirstStage;

        /// <summary>Inimigos comuns derrotados na fase atual (para na meta da fase).</summary>
        public int KillsInStage { get; private set; }

        /// <summary>Maior fase alcançada na jornada atual (zera ao renascer). Base das Almas do Renascer.</summary>
        public int HighestStage { get; private set; } = FirstStage;

        /// <summary>
        /// Modo treino: o chefe não é chamado e o herói fica derrotando monstros comuns desta fase.
        /// Liga quando o chefe vence (tempo esgotado ou herói caído na luta).
        /// </summary>
        public bool IsFarming { get; private set; }

        /// <summary>Se o chefe da fase está em campo agora.</summary>
        public bool IsBossFight { get; private set; }

        /// <summary>Segundos que restam para derrotar o chefe (só vale durante a luta).</summary>
        public float BossTimeLeft { get; private set; }

        /// <summary>Se é hora de chamar o chefe: meta de abates cumprida, sem treino e sem chefe em campo.</summary>
        public bool IsBossReady(int killsToAdvance)
        {
            return !IsFarming && !IsBossFight && KillsInStage >= killsToAdvance;
        }

        /// <summary>
        /// Conta um inimigo comum derrotado. O contador para na meta: a fase só avança derrotando o chefe.
        /// </summary>
        /// <returns><c>true</c> se o contador mudou (para a tela atualizar).</returns>
        public bool RegisterKill(int killsToAdvance)
        {
            if (KillsInStage >= killsToAdvance)
            {
                return false;
            }

            KillsInStage++;
            return true;
        }

        /// <summary>O chefe entrou em campo: começa a contagem regressiva.</summary>
        public void StartBoss(float timeLimitSeconds)
        {
            IsBossFight = true;
            BossTimeLeft = timeLimitSeconds;
        }

        /// <summary>Desconta o tempo da luta contra o chefe.</summary>
        /// <returns><c>true</c> se o tempo acabou neste passo.</returns>
        public bool TickBossTimer(float deltaTime)
        {
            if (!IsBossFight)
            {
                return false;
            }

            BossTimeLeft -= deltaTime;
            if (BossTimeLeft > 0f)
            {
                return false;
            }

            BossTimeLeft = 0f;
            return true;
        }

        /// <summary>O chefe foi derrotado: avança para a próxima fase, com os abates zerados.</summary>
        /// <returns><c>true</c> se avançou (a última fase possível não avança).</returns>
        public bool CompleteBoss()
        {
            IsBossFight = false;
            BossTimeLeft = 0f;
            KillsInStage = 0;
            if (Number == int.MaxValue)
            {
                return false; // última fase possível: Number++ estouraria o int
            }

            Number++;
            if (Number > HighestStage)
            {
                HighestStage = Number;
            }

            return true;
        }

        /// <summary>O chefe venceu (tempo ou herói caído): sai de campo e a fase entra em modo treino.</summary>
        public void FailBoss()
        {
            IsBossFight = false;
            BossTimeLeft = 0f;
            IsFarming = true;
        }

        /// <summary>
        /// O herói caiu para monstros comuns: os abates da fase zeram (a fase continua a mesma). Em treino
        /// a meta fica cumprida, porque a fase já foi limpa e só falta o chefe.
        /// </summary>
        public void ResetKills()
        {
            if (!IsFarming)
            {
                KillsInStage = 0;
            }
        }

        /// <summary>Liga ou desliga o modo treino (desligar = o chefe volta a ser chamado).</summary>
        /// <returns><c>true</c> se mudou.</returns>
        public bool SetFarming(bool farming)
        {
            if (IsFarming == farming)
            {
                return false;
            }

            IsFarming = farming;
            return true;
        }

        /// <summary>Volta à fase 1 para uma jornada nova (Renascer).</summary>
        public void ResetForRebirth()
        {
            Number = FirstStage;
            HighestStage = FirstStage;
            KillsInStage = 0;
            IsFarming = false;
            IsBossFight = false;
            BossTimeLeft = 0f;
        }

        /// <summary>
        /// Define o estado direto (usado ao carregar o save). Fase abaixo de 1 vira 1; a maior fase nunca
        /// fica abaixo da atual. Em treino a meta já vem cumprida (a fase já foi limpa); fora dele, zerada.
        /// </summary>
        public void Restore(int stage, int highestStage, bool farming, int killsToAdvance)
        {
            Number = stage < FirstStage ? FirstStage : stage;
            HighestStage = highestStage > Number ? highestStage : Number;
            IsFarming = farming;
            KillsInStage = farming ? killsToAdvance : 0;
            IsBossFight = false;
            BossTimeLeft = 0f;
        }
    }
}
