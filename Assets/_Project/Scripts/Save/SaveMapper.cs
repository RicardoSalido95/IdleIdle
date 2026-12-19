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
        public const int CurrentVersion = 3;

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
                SavedAtUtcTicks = savedAtUtc.ToUniversalTime().Ticks,
            };
        }

        /// <summary>Lê o retrato do jogo a partir do save.</summary>
        public static GameSnapshot ToSnapshot(SaveData data)
        {
            // Versão 1 não tinha pontos de atributo (nulo vira zeros no GameSnapshot); versões 1 e 2
            // não tinham XP (o JsonUtility deixa 0). Os pontos de saves antigos continuam valendo,
            // mesmo tendo sido ganhos por nível: o jogador não perde o que já distribuiu.
            return new GameSnapshot(data.HeroLevel, data.Stage, data.Gold, data.AttributePoints, data.Experience);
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
