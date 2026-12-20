using System;
using System.Text;
using IdleIdle.Core.Achievements;
using IdleIdle.Core.Config;
using IdleIdle.Core.Offline;
using IdleIdle.Core.Progression;
using IdleIdle.Core.Simulation;

namespace IdleIdle.UI.Formatting
{
    /// <summary>
    /// Monta os textos das telas de progresso: faixa da fase (abates, chefe, treino), lista de
    /// conquistas, tela do Renascer e tela "Bem-vindo de volta". Usa rich text do TextMeshPro.
    /// </summary>
    /// <remarks>
    /// Escreve num <see cref="StringBuilder"/> reaproveitado e números via <see cref="NumberFormatter"/>,
    /// sem criar strings: a faixa da fase muda a cada abate e não pode alocar.
    /// Regras em <c>docs/regras/chefes.md</c>, <c>docs/regras/renascer.md</c>,
    /// <c>docs/regras/conquistas.md</c> e <c>docs/regras/ganho-offline.md</c>.
    /// </remarks>
    public static class ProgressText
    {
        /// <summary>Capacidade inicial sugerida para o <see cref="StringBuilder"/> das listas.</summary>
        public const int SuggestedCapacity = 2500;

        private const string BossColor = "<color=#FF6B5A>";
        private const string DoneColor = "<color=#FFD159>";
        private const string LockedColor = "<color=#FFFFFF99>";
        private const string EndColor = "</color>";
        private const double SecondsPerMinute = 60d;
        private const int MinutesPerHour = 60;

        /// <summary>
        /// Faixa da fase: "Monstros 7/10", "CHEFE! 23s" ou "Treinando". O tempo do chefe é arredondado
        /// para cima (0,2 s ainda mostra 1 s).
        /// </summary>
        public static void BuildStageStatus(StringBuilder builder, StageProgress stage, int killsToAdvance)
        {
            builder.Clear();
            if (stage.IsBossFight)
            {
                builder.Append(BossColor).Append("CHEFE! ");
                NumberFormatter.AppendInteger(builder, BossSecondsShown(stage));
                builder.Append('s').Append(EndColor);
                return;
            }

            if (stage.IsFarming)
            {
                builder.Append("Treinando");
                return;
            }

            builder.Append("Monstros ");
            NumberFormatter.AppendInteger(builder, stage.KillsInStage);
            builder.Append('/');
            NumberFormatter.AppendInteger(builder, killsToAdvance);
        }

        /// <summary>Segundos do chefe como aparecem na faixa (inteiro, arredondado para cima).</summary>
        public static int BossSecondsShown(StageProgress stage)
        {
            return (int)Math.Ceiling(Math.Max(0f, stage.BossTimeLeft));
        }

        /// <summary>Nome da conquista: "Derrote 100 monstros", "Chegue à fase 10", "Renasça 5 vezes"…</summary>
        public static void AppendAchievementName(StringBuilder builder, in AchievementDefinition definition)
        {
            long target = (long)definition.Target;
            bool one = target == 1;
            switch (definition.Kind)
            {
                case AchievementKind.MonstersDefeated:
                    builder.Append("Derrote ");
                    NumberFormatter.AppendAbbreviated(builder, definition.Target);
                    builder.Append(one ? " monstro" : " monstros");
                    break;
                case AchievementKind.BossesDefeated:
                    builder.Append("Derrote ");
                    NumberFormatter.AppendInteger(builder, target);
                    builder.Append(one ? " chefe" : " chefes");
                    break;
                case AchievementKind.StageReached:
                    builder.Append("Chegue à fase ");
                    NumberFormatter.AppendInteger(builder, target);
                    break;
                case AchievementKind.HeroLevel:
                    builder.Append("Herói no nível ");
                    NumberFormatter.AppendInteger(builder, target);
                    break;
                case AchievementKind.Rebirths:
                    builder.Append("Renasça ");
                    NumberFormatter.AppendInteger(builder, target);
                    builder.Append(one ? " vez" : " vezes");
                    break;
                default:
                    builder.Append('?');
                    break;
            }
        }

        /// <summary>Bônus como "+2% dano e ouro".</summary>
        public static void AppendBonus(StringBuilder builder, double fraction)
        {
            builder.Append('+');
            RulesText.AppendPercent(builder, fraction);
            builder.Append(" dano e ouro");
        }

        /// <summary>
        /// Lista de conquistas: cabeçalho com o total e uma linha por conquista (dourada se desbloqueada;
        /// apagada com o progresso "37/100" se não).
        /// </summary>
        public static void BuildAchievementList(StringBuilder builder, GameWorld world)
        {
            builder.Clear();
            AchievementProgress progress = world.Achievements;
            builder.Append("<b>");
            NumberFormatter.AppendInteger(builder, progress.UnlockedCount);
            builder.Append('/');
            NumberFormatter.AppendInteger(builder, progress.Count);
            builder.Append("</b> desbloqueadas · bônus total ").Append(DoneColor).Append("<b>");
            AppendBonus(builder, progress.TotalBonus);
            builder.Append("</b>").Append(EndColor).Append("\n\n");

            for (int i = 0; i < progress.Count; i++)
            {
                AppendAchievementLine(builder, world, progress, i);
            }
        }

        private static void AppendAchievementLine(StringBuilder builder, GameWorld world, AchievementProgress progress, int index)
        {
            AchievementDefinition definition = progress.Definition(index);
            bool unlocked = progress.IsUnlocked(index);
            // Só "•": a fonte padrão não tem símbolo de "feito"; a cor e o "concluída" mostram o estado.
            builder.Append(unlocked ? DoneColor : LockedColor).Append("• ");
            AppendAchievementName(builder, definition);
            builder.Append(EndColor).Append('\n').Append("<size=85%>").Append(LockedColor);
            AppendBonus(builder, definition.Bonus);
            if (unlocked)
            {
                builder.Append(" · concluída");
            }
            else
            {
                double current = Math.Min(world.Lifetime.ValueFor(definition.Kind, world.Prestige.Rebirths), definition.Target);
                builder.Append(" · ");
                NumberFormatter.AppendAbbreviated(builder, Math.Floor(current));
                builder.Append('/');
                NumberFormatter.AppendAbbreviated(builder, definition.Target);
            }

            builder.Append(EndColor).Append("</size>\n");
        }

        /// <summary>
        /// Tela do Renascer: Almas guardadas e o bônus delas, quanto renascer agora rende e o que zera.
        /// </summary>
        public static void BuildRebirthInfo(StringBuilder builder, GameSimulation simulation)
        {
            builder.Clear();
            GameWorld world = simulation.World;
            PrestigeConfig config = simulation.Config.Prestige;

            builder.Append("Almas: <b>");
            NumberFormatter.AppendAbbreviated(builder, world.Prestige.Souls);
            builder.Append("</b> (");
            AppendBonus(builder, world.Prestige.Souls * config.BonusPerSoul);
            builder.Append(")\nRenascimentos: ");
            NumberFormatter.AppendInteger(builder, world.Prestige.Rebirths);
            builder.Append("\nMaior fase nesta jornada: ");
            NumberFormatter.AppendInteger(builder, world.Stage.HighestStage);
            builder.Append("\n\n");

            double gain = simulation.SoulsForRebirth;
            if (gain > 0d)
            {
                builder.Append("Renascer agora rende ").Append(DoneColor).Append("<b>+");
                NumberFormatter.AppendAbbreviated(builder, gain);
                builder.Append(gain == 1d ? " Alma" : " Almas").Append("</b>").Append(EndColor).Append(" (");
                AppendBonus(builder, gain * config.BonusPerSoul);
                builder.Append(").\n");
            }
            else
            {
                builder.Append("Chegue à <b>fase ");
                NumberFormatter.AppendInteger(builder, config.UnlockStage);
                builder.Append("</b> para poder renascer.\n");
            }

            builder.Append("\n<size=85%>").Append(LockedColor);
            builder.Append("Renascer volta à fase 1 e zera nível, XP, ouro e atributos. Almas, conquistas e recordes ficam.");
            builder.Append(EndColor).Append("</size>");
        }

        /// <summary>Tela "Bem-vindo de volta": tempo fora e o que o herói ganhou nele.</summary>
        /// <param name="maxOfflineHours">Limite de horas que contam, para avisar quando passou dele.</param>
        public static void BuildOfflineReport(StringBuilder builder, in OfflineReport report, double maxOfflineHours)
        {
            builder.Clear();
            builder.Append("Você ficou fora <b>");
            AppendDuration(builder, report.ElapsedSeconds);
            builder.Append("</b>.");
            if (report.WasCapped)
            {
                builder.Append(' ').Append(LockedColor).Append("(contam até ");
                RulesText.AppendNumber(builder, maxOfflineHours);
                builder.Append(maxOfflineHours == 1d ? " hora)" : " horas)").Append(EndColor);
            }

            builder.Append("\n\nEnquanto isso o herói derrotou <b>");
            NumberFormatter.AppendAbbreviated(builder, report.Kills);
            builder.Append(report.Kills == 1d ? " monstro" : " monstros").Append("</b> e ganhou:\n\n");
            builder.Append(DoneColor).Append("<b>+");
            NumberFormatter.AppendAbbreviated(builder, report.Gold);
            builder.Append(" ouro</b>").Append(EndColor).Append('\n');
            builder.Append("<color=#8CCBFF><b>+");
            NumberFormatter.AppendAbbreviated(builder, report.Experience);
            builder.Append(" XP</b>").Append(EndColor);
            if (report.LevelsGained > 0)
            {
                builder.Append(" (+");
                NumberFormatter.AppendInteger(builder, report.LevelsGained);
                builder.Append(report.LevelsGained == 1 ? " nível)" : " níveis)");
            }
        }

        /// <summary>Duração curta: "2h 13min", "45min" ou "30s".</summary>
        public static void AppendDuration(StringBuilder builder, double seconds)
        {
            if (!(seconds > 0d))
            {
                builder.Append("0s");
                return;
            }

            if (seconds < SecondsPerMinute)
            {
                NumberFormatter.AppendInteger(builder, (long)seconds);
                builder.Append('s');
                return;
            }

            long totalMinutes = (long)(Math.Min(seconds, long.MaxValue / 2d) / SecondsPerMinute);
            long hours = totalMinutes / MinutesPerHour;
            long minutes = totalMinutes % MinutesPerHour;
            if (hours > 0)
            {
                NumberFormatter.AppendInteger(builder, hours);
                builder.Append('h');
                if (minutes == 0)
                {
                    return;
                }

                builder.Append(' ');
            }

            NumberFormatter.AppendInteger(builder, minutes);
            builder.Append("min");
        }
    }
}
