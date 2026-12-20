using System.Text;
using IdleIdle.Core.Config;
using IdleIdle.Core.Enemies;

namespace IdleIdle.UI.Formatting
{
    /// <summary>
    /// Textos dos anúncios no meio da tela (<see cref="AnnouncementBanner"/>): fase nova, cenário novo,
    /// monstro novo e chefe. Escreve em <see cref="StringBuilder"/> reaproveitados, sem criar strings.
    /// Regra em <c>docs/regras/efeitos-de-combate.md</c>.
    /// </summary>
    public static class AnnouncementText
    {
        private const string StagePrefix = "Fase ";
        private const string NewMonsterPrefix = "Novo monstro: ";
        private const string NewBiome = "Novo cenário";
        private const string BossTitle = "CHEFE!";
        private const string BossPrefix = "Derrote em ";
        private const string SecondsSuffix = " s";

        /// <summary>
        /// Anúncio de fase nova: "Fase N" e, embaixo, o monstro que passa a aparecer nela (se algum tipo
        /// começa nesta fase) ou "Novo cenário" (se o cenário troca). Sem novidade, o subtítulo fica vazio.
        /// </summary>
        public static void BuildStage(StringBuilder title, StringBuilder subtitle, int stage, GameConfig config)
        {
            title.Clear().Append(StagePrefix);
            NumberFormatter.AppendInteger(title, stage);
            subtitle.Clear();

            int kind = KindStartingAt(config.EnemyVariety, stage);
            if (kind >= 0)
            {
                subtitle.Append(NewMonsterPrefix).Append(MonsterNames.Of((EnemyKind)kind));
            }
            else if (StartsNewBiome(stage, config.Stage.StagesPerBiome))
            {
                subtitle.Append(NewBiome);
            }
        }

        /// <summary>Anúncio do chefe: "CHEFE!" e o prazo para vencê-lo.</summary>
        public static void BuildBoss(StringBuilder title, StringBuilder subtitle, float timeLimitSeconds)
        {
            title.Clear().Append(BossTitle);
            subtitle.Clear();
            if (timeLimitSeconds > 0f)
            {
                subtitle.Append(BossPrefix);
                NumberFormatter.AppendInteger(subtitle, (long)System.Math.Ceiling(timeLimitSeconds));
                subtitle.Append(SecondsSuffix);
            }
        }

        /// <summary>
        /// Se o cenário troca nesta fase. Mesma regra do <c>BiomeFormula</c>: um bioma a cada
        /// <paramref name="stagesPerBiome"/> fases, a partir da fase 1.
        /// </summary>
        public static bool StartsNewBiome(int stage, int stagesPerBiome)
        {
            return stage > 1 && stagesPerBiome > 0 && (stage - 1) % stagesPerBiome == 0;
        }

        // Primeiro tipo (com peso) cuja primeira fase é esta; −1 se nenhum. O tipo da fase 1 não conta:
        // é o monstro de sempre, não uma novidade.
        private static int KindStartingAt(in EnemyVarietyConfig variety, int stage)
        {
            EnemyKindConfig[] kinds = variety.Kinds;
            if (kinds == null || stage <= 1)
            {
                return -1;
            }

            for (int i = 0; i < kinds.Length; i++)
            {
                if (kinds[i].SpawnWeight > 0f && kinds[i].FirstStage == stage)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
