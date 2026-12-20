using IdleIdle.Core.Enemies;

namespace IdleIdle.UI.Formatting
{
    /// <summary>
    /// Nome de cada tipo de monstro na tela (tela "Como jogar" e anúncio de monstro novo).
    /// Fica na UI porque é texto para o jogador; o Core só conhece o <see cref="EnemyKind"/>.
    /// </summary>
    public static class MonsterNames
    {
        /// <summary>Nome do tipo, com o papel dele entre parênteses (ex.: "Ogro (tanque)").</summary>
        public static string Of(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Common: return "Orc";
                case EnemyKind.Tank: return "Ogro (tanque)";
                case EnemyKind.Fast: return "Goblin (rápido)";
                case EnemyKind.Ranged: return "Orc lançador (atirador)";
                default: return "Monstro";
            }
        }
    }
}
