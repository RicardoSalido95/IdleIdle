using System.Numerics;

namespace IdleIdle.Core.Enemies
{
    /// <summary>
    /// Consultas sobre os inimigos, compartilhadas por movimento, combate e projéteis.
    /// </summary>
    /// <remarks>
    /// Buscas lineares: com poucos inimigos (dezenas) são mais rápidas que qualquer estrutura espacial.
    /// As distâncias são comparadas ao quadrado para evitar a raiz quadrada.
    /// </remarks>
    public static class EnemyQueries
    {
        /// <summary>Valor devolvido quando não há inimigo.</summary>
        public const int NoEnemy = -1;

        /// <summary>Índice do inimigo vivo mais próximo de um ponto, ou <see cref="NoEnemy"/>.</summary>
        public static int FindNearestAlive(EnemyBuffer enemies, Vector2 from)
        {
            return FindNearest(enemies, from, requireTargetable: false);
        }

        /// <summary>
        /// Índice do inimigo mais próximo em quem ainda vale atirar (vivo e sem flechas suficientes
        /// a caminho para matá-lo), ou <see cref="NoEnemy"/>.
        /// </summary>
        public static int FindNearestTargetable(EnemyBuffer enemies, Vector2 from)
        {
            return FindNearest(enemies, from, requireTargetable: true);
        }

        /// <summary>
        /// Índice do inimigo mais próximo em quem vale atirar, sem contar o do índice <paramref name="exceptIndex"/>
        /// e só até <paramref name="maxDistance"/> de <paramref name="from"/>; ou <see cref="NoEnemy"/>. Usado pelo
        /// Tiro múltiplo para escolher o segundo alvo.
        /// </summary>
        public static int FindNearestTargetableExcept(EnemyBuffer enemies, Vector2 from, int exceptIndex, float maxDistance)
        {
            int nearestIndex = NoEnemy;
            float nearestDistanceSquared = maxDistance * maxDistance;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (i == exceptIndex || !enemy.IsTargetable)
                {
                    continue;
                }

                float distanceSquared = Vector2.DistanceSquared(from, enemy.Position);
                if (distanceSquared <= nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestIndex = i;
                }
            }

            return nearestIndex;
        }

        /// <summary>
        /// Índice do inimigo vivo mais próximo de <paramref name="from"/>, até <paramref name="maxDistance"/>, sem
        /// contar o de id <paramref name="exceptEnemyId"/>. Com <paramref name="onlyAhead"/>, só os que estão mais
        /// à direita que <paramref name="from"/> (atrás do monstro atravessado, no sentido do tiro). Usado pela
        /// Flecha perfurante e pelo Ricochete.
        /// </summary>
        public static int FindNearestAliveNear(EnemyBuffer enemies, Vector2 from, int exceptEnemyId, float maxDistance, bool onlyAhead)
        {
            int nearestIndex = NoEnemy;
            float nearestDistanceSquared = maxDistance * maxDistance;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (enemy.Id == exceptEnemyId || !enemy.IsAlive || (onlyAhead && enemy.Position.X <= from.X))
                {
                    continue;
                }

                float distanceSquared = Vector2.DistanceSquared(from, enemy.Position);
                if (distanceSquared <= nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestIndex = i;
                }
            }

            return nearestIndex;
        }

        /// <summary>Índice do inimigo com o id informado, ou <see cref="NoEnemy"/> se ele já saiu do mundo.</summary>
        public static int FindById(EnemyBuffer enemies, int enemyId)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i].Id == enemyId)
                {
                    return i;
                }
            }

            return NoEnemy;
        }

        private static int FindNearest(EnemyBuffer enemies, Vector2 from, bool requireTargetable)
        {
            int nearestIndex = NoEnemy;
            float nearestDistanceSquared = float.MaxValue;

            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (requireTargetable ? !enemy.IsTargetable : !enemy.IsAlive)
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
