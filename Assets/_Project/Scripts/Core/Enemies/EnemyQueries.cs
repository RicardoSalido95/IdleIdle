using System.Numerics;

namespace IdleIdle.Core.Enemies
{
    /// <summary>
    /// Consultas sobre os inimigos, compartilhadas por movimento e combate.
    /// </summary>
    public static class EnemyQueries
    {
        /// <summary>Valor devolvido quando não há inimigo.</summary>
        public const int NoEnemy = -1;

        /// <summary>
        /// Índice do inimigo vivo mais próximo de um ponto, ou <see cref="NoEnemy"/>.
        /// </summary>
        /// <remarks>
        /// Busca linear: com poucos inimigos (dezenas) é mais rápido que qualquer estrutura espacial.
        /// Compara distância ao quadrado para evitar a raiz quadrada.
        /// </remarks>
        public static int FindNearestAlive(EnemyBuffer enemies, Vector2 from)
        {
            int nearestIndex = NoEnemy;
            float nearestDistanceSquared = float.MaxValue;

            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (!enemy.IsAlive)
                {
                    continue;
                }

                float distanceSquared = Vector2.DistanceSquared(from, enemy.Position);
                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestIndex = i;
                }
            }

            return nearestIndex;
        }
    }
}
