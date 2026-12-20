using System;
using System.Collections.Generic;
using IdleIdle.Core.Combat;
using IdleIdle.Core.Enemies;
using IdleIdle.Core.Formulas;
using IdleIdle.Core.Hero;
using IdleIdle.Core.Simulation;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Desenha o mundo da simulação na cena: posiciona herói, monstros e flechas, cria e recicla
    /// bonecos, dispara animações a partir dos eventos do Core e troca o cenário pela fase.
    /// Só lê o Core; nunca altera regra.
    /// </summary>
    public sealed class WorldPresenter : MonoBehaviour
    {
        // Capacidades iniciais das coleções, para não crescerem (e alocarem) durante o jogo.
        private const int InitialEnemyCapacity = 32;
        private const int InitialArrowCapacity = 64;

        // Arco da flecha: altura máxima = distância × fator. Desenho apenas; o Core voa em linha reta.
        private const float ParabolaPeak = 4f;

        [SerializeField]
        private HeroView _heroView;

        [SerializeField]
        private EnemyViewPool _enemyPool;

        [SerializeField]
        private ArrowViewPool _arrowPool;

        [SerializeField]
        private SideScrollCamera _camera;

        [SerializeField]
        private ParallaxBackground _background;

        [SerializeField, Tooltip("Opcional. Faíscas, clarões e tremida da câmera do combate.")]
        private CombatEffects _effects;

        [SerializeField, Min(0f), Tooltip("Altura do arco da flecha em fração da distância (0 = reta).")]
        private float _arrowArcFactor = 0.06f;

        private readonly Dictionary<int, EnemyView> _activeEnemies = new Dictionary<int, EnemyView>(InitialEnemyCapacity);
        private readonly Dictionary<int, ArrowView> _activeArrows = new Dictionary<int, ArrowView>(InitialArrowCapacity);
        private readonly List<EnemyView> _dyingEnemies = new List<EnemyView>(InitialEnemyCapacity);
        private Action<EnemyView> _onEnemyDeathFinished;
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
            events.HeroAttacked += OnHeroAttacked;
            events.ProjectileFired += OnProjectileFired;
            events.ProjectileEnded += OnProjectileEnded;
            events.StageChanged += OnStageChanged;
            events.WorldRecentered += OnWorldRecentered;
            events.HeroDefeated += OnHeroDefeated;

            // Inimigos que já existiam antes do Bind também ganham boneco.
            EnemyBuffer enemies = simulation.World.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ShowEnemy(enemies[i].Id, enemies[i].Kind, enemies[i].IsBoss);
            }

            OnStageChanged(simulation.World.Stage.Number);
        }

        /// <summary>Para de escutar a simulação e devolve todos os bonecos aos pools.</summary>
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
            events.HeroAttacked -= OnHeroAttacked;
            events.ProjectileFired -= OnProjectileFired;
            events.ProjectileEnded -= OnProjectileEnded;
            events.StageChanged -= OnStageChanged;
            events.WorldRecentered -= OnWorldRecentered;
            events.HeroDefeated -= OnHeroDefeated;

            foreach (EnemyView view in _activeEnemies.Values)
            {
                _enemyPool.Release(view);
            }

            foreach (ArrowView arrow in _activeArrows.Values)
            {
                _arrowPool.Release(arrow);
            }

            for (int i = 0; i < _dyingEnemies.Count; i++)
            {
                _enemyPool.Release(_dyingEnemies[i]);
            }

            _activeEnemies.Clear();
            _activeArrows.Clear();
            _dyingEnemies.Clear();
            _simulation = null;
        }

        /// <summary>
        /// Posiciona todos os bonecos e flechas. Chamado uma vez por frame, depois dos ticks.
        /// </summary>
        /// <param name="alpha">Fração até o próximo tick (ver <see cref="FixedTickRunner.Alpha"/>).</param>
        public void Render(float alpha)
        {
            if (_simulation == null)
            {
                return;
            }

            GameWorld world = _simulation.World;
            HeroState hero = world.Hero;
            _heroView.SetPosition(VectorConversions.Interpolate(hero.PreviousPosition, hero.Position, alpha));

            EnemyBuffer enemies = world.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                ref EnemyState enemy = ref enemies[i];
                if (_activeEnemies.TryGetValue(enemy.Id, out EnemyView view))
                {
                    view.SetPosition(VectorConversions.Interpolate(enemy.PreviousPosition, enemy.Position, alpha));
                    view.SetHealth(enemy.Stats.MaxHealth > 0f ? enemy.Health / enemy.Stats.MaxHealth : 0f);
                }
            }

            RenderArrows(world.Projectiles, alpha);
        }

        private void Awake()
        {
            // Delegate criado uma vez: passar um método direto a cada morte criaria um objeto novo.
            _onEnemyDeathFinished = OnEnemyDeathFinished;
        }

        private void OnDestroy()
        {
            Unbind();
        }

        // A flecha do Core voa reto, dos pés do herói até o monstro. Na tela ela sai da ponta do arco,
        // chega no meio do corpo do monstro e faz um arco leve:
        // posição = lerp(saída, chegada, t) + cima × altura × 4t(1 − t), com t = progresso do Core.
        private void RenderArrows(ProjectileBuffer projectiles, float alpha)
        {
            Vector2 launchOffset = _heroView.ArrowLaunchOffset;
            for (int i = 0; i < projectiles.Count; i++)
            {
                ref ProjectileState projectile = ref projectiles[i];
                if (!_activeArrows.TryGetValue(projectile.Id, out ArrowView arrow))
                {
                    continue;
                }

                float hitHeight = _activeEnemies.TryGetValue(projectile.TargetEnemyId, out EnemyView target) ? target.HitHeight : launchOffset.y;
                Vector3 start = VectorConversions.ToWorld(projectile.StartPosition) + new Vector3(launchOffset.x, launchOffset.y, 0f);
                Vector3 end = VectorConversions.ToWorld(projectile.TargetPosition) + new Vector3(0f, hitHeight, 0f);
                Vector3 current = VectorConversions.Interpolate(projectile.PreviousPosition, projectile.Position, alpha);

                float total = Vector2.Distance(ToVector2(projectile.StartPosition), ToVector2(projectile.TargetPosition));
                float travelled = Vector2.Distance(ToVector2(projectile.StartPosition), new Vector2(current.x, current.y));
                float t = total > 0f ? Mathf.Clamp01(travelled / total) : 1f;

                Vector3 chord = end - start;
                float arcHeight = chord.magnitude * _arrowArcFactor;
                Vector3 position = start + chord * t + Vector3.up * (arcHeight * ParabolaPeak * t * (1f - t));

                // Inclinação = derivada da trajetória: corda + cima × altura × 4 × (1 − 2t).
                float slopeY = chord.y + arcHeight * ParabolaPeak * (1f - 2f * t);
                float angle = Mathf.Atan2(slopeY, chord.x) * Mathf.Rad2Deg;
                arrow.SetPose(position, angle);
            }
        }

        private static Vector2 ToVector2(System.Numerics.Vector2 value)
        {
            return new Vector2(value.X, value.Y);
        }

        private void OnEnemySpawned(EnemySpawnedEvent data) => ShowEnemy(data.EnemyId, data.Kind, data.IsBoss);

        private void OnEnemyDied(EnemyDiedEvent data)
        {
            if (_activeEnemies.Remove(data.EnemyId, out EnemyView view))
            {
                _dyingEnemies.Add(view);
                if (_effects != null)
                {
                    _effects.PlayEnemyDeath(BodyCenter(view));
                }

                view.PlayDeath(_onEnemyDeathFinished);
            }
        }

        private void OnEnemyDeathFinished(EnemyView view)
        {
            _dyingEnemies.Remove(view);
            _enemyPool.Release(view);
        }

        private void OnEnemyDespawned(EnemyDespawnedEvent data)
        {
            if (_activeEnemies.Remove(data.EnemyId, out EnemyView view))
            {
                _enemyPool.Release(view);
            }
        }

        private void OnEnemyHit(EnemyHitEvent data)
        {
            if (_activeEnemies.TryGetValue(data.EnemyId, out EnemyView view))
            {
                view.PlayHit();
                if (_effects != null)
                {
                    _effects.PlayEnemyHit(BodyCenter(view), data.IsCritical);
                }
            }
        }

        private void OnHeroAttacked(HeroAttackedEvent data) => _heroView.PlayAttack();

        private void OnHeroDefeated() => _heroView.PlayRespawn();

        private void OnHeroHit(HeroHitEvent data)
        {
            _heroView.PlayHit();
            if (_effects != null)
            {
                Vector2 chest = _heroView.ArrowLaunchOffset;
                _effects.PlayHeroHit(_heroView.Position + new Vector3(0f, chest.y, 0f));
            }

            if (_activeEnemies.TryGetValue(data.AttackerId, out EnemyView view))
            {
                view.PlayAttack();
            }
        }

        private void OnProjectileFired(ProjectileFiredEvent data)
        {
            ArrowView arrow = _arrowPool.Get();
            arrow.Bind(data.ProjectileId);
            _activeArrows[data.ProjectileId] = arrow;
        }

        private void OnProjectileEnded(ProjectileEndedEvent data)
        {
            if (_activeArrows.Remove(data.ProjectileId, out ArrowView arrow))
            {
                _arrowPool.Release(arrow);
            }
        }

        private void OnStageChanged(int stage)
        {
            if (_background == null)
            {
                return;
            }

            int biome = BiomeFormula.BiomeForStage(stage, _simulation.Config.Stage.StagesPerBiome, _background.BiomeCount);
            _background.SetBiome(biome);
        }

        // Os bonecos vivos e as flechas são reposicionados pelo Render a partir do Core; só a câmera,
        // o cenário e os monstros morrendo (que o Core já esqueceu) precisam acompanhar o deslocamento.
        private void OnWorldRecentered(float shiftX)
        {
            var offset = new Vector3(shiftX, 0f, 0f);
            for (int i = 0; i < _dyingEnemies.Count; i++)
            {
                _dyingEnemies[i].Translate(offset);
            }

            _heroView.Translate(offset);
            foreach (ArrowView arrow in _activeArrows.Values)
            {
                arrow.RestartTrail();
            }

            if (_effects != null)
            {
                _effects.ShiftWorld(offset);
            }

            if (_camera != null)
            {
                _camera.ShiftWorld(shiftX);
            }
        }

        // Meio do corpo do monstro (onde a flecha chega), para as faíscas saírem dali.
        private static Vector3 BodyCenter(EnemyView view)
        {
            return view.Position + new Vector3(0f, view.HitHeight, 0f);
        }

        private void ShowEnemy(int enemyId, int kind, bool isBoss)
        {
            EnemyView view = _enemyPool.Get();
            view.Bind(enemyId, kind, isBoss);
            _activeEnemies[enemyId] = view;
        }
    }
}
