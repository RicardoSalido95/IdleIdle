using System.Collections.Generic;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Desenha o mundo da simulação na cena: posiciona herói e inimigos, cria e recicla bonecos
    /// e dispara animações a partir dos eventos do Core. Só lê o Core; nunca altera regra.
    /// </summary>
    public sealed class WorldPresenter : MonoBehaviour
    {
        // Capacidade inicial do dicionário, para não crescer (e alocar) durante o jogo.
        private const int InitialEnemyCapacity = 32;

        [SerializeField]
        private HeroView _heroView;

        [SerializeField]
        private EnemyViewPool _enemyPool;

        private readonly Dictionary<int, EnemyView> _activeEnemies = new Dictionary<int, EnemyView>(InitialEnemyCapacity);
        private GameSimulation _simulation;

        /// <summary>Liga o presenter a uma simulação e passa a escutar os eventos dela.</summary>
        public void Bind(GameSimulation simulation)
        {
            Unbind();
            _simulation = simulation;

            GameEvents events = simulation.Events;
            events.EnemySpawned += OnEnemySpawned;
            events.EnemyDied += OnEnemyDied;
            events.EnemyDespawned += OnEnemyDespawned;
            events.EnemyHit += OnEnemyHit;
            events.HeroHit += OnHeroHit;

            // Inimigos que já existiam antes do Bind também ganham boneco.
            EnemyBuffer enemies = simulation.World.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ShowEnemy(enemies[i].Id);
            }
        }

        /// <summary>Para de escutar a simulação e devolve todos os bonecos ao pool.</summary>
        public void Unbind()
        {
            if (_simulation == null)
            {
                return;
            }

            GameEvents events = _simulation.Events;
            events.EnemySpawned -= OnEnemySpawned;
            events.EnemyDied -= OnEnemyDied;
            events.EnemyDespawned -= OnEnemyDespawned;
            events.EnemyHit -= OnEnemyHit;
            events.HeroHit -= OnHeroHit;

            foreach (EnemyView view in _activeEnemies.Values)
            {
                _enemyPool.Release(view);
            }

            _activeEnemies.Clear();
            _simulation = null;
        }

        /// <summary>
        /// Posiciona todos os bonecos. Chamado uma vez por frame, depois dos ticks.
        /// </summary>
        /// <param name="alpha">Fração até o próximo tick (ver <see cref="FixedTickRunner.Alpha"/>).</param>
        public void Render(float alpha)
        {
            if (_simulation == null)
            {
                return;
            }

            HeroState hero = _simulation.World.Hero;
            _heroView.SetPosition(VectorConversions.Interpolate(hero.PreviousPosition, hero.Position, alpha));

            EnemyBuffer enemies = _simulation.World.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (_activeEnemies.TryGetValue(enemy.Id, out EnemyView view))
                {
                    view.SetPosition(VectorConversions.Interpolate(enemy.PreviousPosition, enemy.Position, alpha));
                }
            }
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void OnEnemySpawned(EnemySpawnedEvent data) => ShowEnemy(data.EnemyId);

        // Morte e remoção hoje fazem o mesmo; separadas para a morte ganhar animação própria depois.
        private void OnEnemyDied(EnemyDiedEvent data) => HideEnemy(data.EnemyId);

        private void OnEnemyDespawned(EnemyDespawnedEvent data) => HideEnemy(data.EnemyId);

        private void OnEnemyHit(EnemyHitEvent data)
        {
            _heroView.PlayAttack();
            if (_activeEnemies.TryGetValue(data.EnemyId, out EnemyView view))
            {
                view.PlayHit();
            }
        }

        private void OnHeroHit(HeroHitEvent data)
        {
            _heroView.PlayHit();
            if (_activeEnemies.TryGetValue(data.AttackerId, out EnemyView view))
            {
                view.PlayAttack();
            }
        }

        private void ShowEnemy(int enemyId)
        {
            EnemyView view = _enemyPool.Get();
            view.Bind(enemyId);
            _activeEnemies[enemyId] = view;
        }

        private void HideEnemy(int enemyId)
        {
            if (_activeEnemies.Remove(enemyId, out EnemyView view))
            {
                _enemyPool.Release(view);
            }
        }
    }
}
