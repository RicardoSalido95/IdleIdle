using System;
using IdleIdle.Core.Simulation;

namespace IdleIdle.Save
{
    /// <summary>
    /// Converte entre o retrato do Core (<see cref="GameSnapshot"/>) e o formato do arquivo
    /// (<see cref="SaveData"/>). É o único lugar que conhece os dois lados.
    /// </summary>
    public static class SaveMapper
    {
        /// <summary>Versão atual do formato do save.</summary>
        public const int CurrentVersion = 4;

        /// <summary>Monta o save a partir do retrato do jogo.</summary>
        public static SaveData ToSaveData(in GameSnapshot snapshot, DateTime savedAtUtc)
        {
            return new SaveData
            {
                Version = CurrentVersion,
                HeroLevel = snapshot.HeroLevel,
                Stage = snapshot.Stage,
                Gold = snapshot.Gold,
                AttributePoints = (int[])snapshot.AttributePoints.Clone(),
                Experience = snapshot.Experience,
                HighestStage = snapshot.HighestStage,
                IsFarming = snapshot.IsFarming,
                Souls = snapshot.Souls,
                Rebirths = snapshot.Rebirths,
                MonstersDefeated = snapshot.MonstersDefeated,
                BossesDefeated = snapshot.BossesDefeated,
                HighestStageEver = snapshot.HighestStageEver,
                HighestLevelEver = snapshot.HighestLevelEver,
                Achievements = (bool[])snapshot.Achievements.Clone(),
                SkillsManual = snapshot.SkillsManual,
                GameSpeed = snapshot.GameSpeed,
                SavedAtUtcTicks = savedAtUtc.ToUniversalTime().Ticks,
            };
        }

        /// <summary>Lê o retrato do jogo a partir do save.</summary>
        public static GameSnapshot ToSnapshot(SaveData data)
        {
            // Versão 1 não tinha pontos de atributo (nulo vira zeros no GameSnapshot); versões 1 e 2
            // não tinham XP (o JsonUtility deixa 0). Os pontos de saves antigos continuam valendo,
            // mesmo tendo sido ganhos por nível: o jogador não perde o que já distribuiu.
            // Versões 1 a 3 não tinham chefes, Renascer nem conquistas: os campos chegam zerados, e a
            // simulação deduz os recordes da fase e do nível atuais (as conquistas já batidas
            // desbloqueiam sozinhas ao carregar).
            return new GameSnapshot(
                data.HeroLevel,
                data.Stage,
                data.Gold,
                data.AttributePoints,
                data.Experience,
                data.HighestStage,
                data.IsFarming,
                data.Souls,
                data.Rebirths,
                data.MonstersDefeated,
                data.BossesDefeated,
                data.HighestStageEver,
                data.HighestLevelEver,
                data.Achievements,
                data.SkillsManual,
                data.GameSpeed);
        }

        /// <summary>
        /// Data e hora (UTC) em que o save foi gravado. Valores fora da faixa válida
        /// (arquivo corrompido ou editado) viram o limite mais próximo em vez de lançar erro.
        /// </summary>
        public static DateTime GetSavedAtUtc(SaveData data)
        {
            long ticks = Math.Clamp(data.SavedAtUtcTicks, DateTime.MinValue.Ticks, DateTime.MaxValue.Ticks);
            return new DateTime(ticks, DateTimeKind.Utc);
        }
    }
}
