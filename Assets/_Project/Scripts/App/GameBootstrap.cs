using System;
using IdleIdle.Core.Config;
using IdleIdle.Core.Offline;
using IdleIdle.Core.Simulation;
using IdleIdle.Data;
using IdleIdle.Platform;
using IdleIdle.Presentation;
using IdleIdle.Save;
using IdleIdle.UI;
using UnityEngine;

namespace IdleIdle.App
{
    /// <summary>
    /// Ponto de partida do jogo na cena (raiz de composição): cria a simulação a partir do
    /// balanceamento, carrega o save, aplica o ganho offline, liga Presentation e UI e roda o
    /// relógio de ticks. É o único lugar que conhece todas as camadas.
    /// </summary>
    /// <remarks>Fluxo em <c>docs/fluxos/inicializacao-e-save.md</c>.</remarks>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField]
        private GameBalance _balance;

        [SerializeField]
        private WorldPresenter _worldPresenter;

        [SerializeField]
        private HudPresenter _hudPresenter;

        [SerializeField]
        private AttributePanel _attributePanel;

        [SerializeField, Tooltip("Tela \"Como jogar\", aberta pelo botão ⓘ do topo.")]
        private RulesPanel _rulesPanel;

        [SerializeField, Tooltip("Faixa da fase (abates, chefe, treino), abaixo da barra do topo.")]
        private StageStatusBar _stageStatusBar;

        [SerializeField, Tooltip("Tela de conquistas.")]
        private AchievementsPanel _achievementsPanel;

        [SerializeField, Tooltip("Aviso curto de conquista desbloqueada.")]
        private AchievementToast _achievementToast;

        [SerializeField, Tooltip("Tela do Renascer.")]
        private RebirthPanel _rebirthPanel;

        [SerializeField, Tooltip("Barra das habilidades ativas, no cabeçalho da aba de atributos.")]
        private SkillBar _skillBar;

        [SerializeField, Tooltip("Botão de velocidade do jogo (1x, 2x, 3x), no canto do campo de batalha.")]
        private SpeedButton _speedButton;

        [SerializeField, Tooltip("Tela \"Bem-vindo de volta\" com o resumo do ganho offline.")]
        private OfflinePanel _offlinePanel;

        [SerializeField, Tooltip("Câmera do mundo; recebe a área livre entre a barra do topo e a aba de baixo.")]
        private SideScrollCamera _worldCamera;

        [SerializeField, Tooltip("Mede a barra do topo da HUD.")]
        private ViewportInsetProbe _topInsetProbe;

        [SerializeField, Tooltip("Mede a aba de atributos.")]
        private ViewportInsetProbe _bottomInsetProbe;

        [SerializeField, Min(1f), Tooltip("Segundos entre salvamentos automáticos.")]
        private float _autosaveIntervalSeconds = 30f;

        [SerializeField]
        private string _saveFileName = "save.json";

        private GameSimulation _simulation;
        private FixedTickRunner _tickRunner;
        private RealTimeGapDetector _gapDetector;
        private ISaveStorage _saveStorage;
        private float _timeUntilAutosave;

        // Ganho offline do carregamento (Awake), mostrado no Start, quando as telas já estão prontas.
        private OfflineReport _pendingOfflineReport;
        private bool _hasPendingOfflineReport;

        private void Awake()
        {
            GameConfig config = _balance.ToConfig();
            _simulation = new GameSimulation(config, (uint)Environment.TickCount);
            _tickRunner = new FixedTickRunner(config.Simulation.TickSeconds, config.Simulation.MaxTicksPerFrame);
            _gapDetector = new RealTimeGapDetector(config.Offline.MinGapSeconds);
            _saveStorage = new JsonFileSaveStorage(_saveFileName);
            _timeUntilAutosave = _autosaveIntervalSeconds;

            LoadGame();
        }

        // Liga as telas no Start, quando todos os componentes da cena já passaram pelo Awake.
        private void Start()
        {
            _simulation.Events.GameSpeedChanged += ApplyGameSpeed;
            ApplyGameSpeed(_simulation.World.GameSpeed);
            _speedButton.Bind(_simulation);

            _worldPresenter.Bind(_simulation);
            _hudPresenter.Bind(_simulation);
            _attributePanel.Bind(_simulation);
            _rulesPanel.Bind(_simulation);
            _stageStatusBar.Bind(_simulation);
            _achievementsPanel.Bind(_simulation);
            _achievementToast.Bind(_simulation);
            _rebirthPanel.Bind(_simulation);

            // Teclas 1 a 4 são atalho de PC: no celular as dicas nos botões só ocupariam espaço.
            _skillBar.Bind(_simulation, PlatformInfo.IsDesktop);

            // A UI diz quanto da tela ocupa; a câmera do mundo se encaixa no espaço que sobra.
            // Ligado aqui porque só o App conhece as duas camadas.
            _topInsetProbe.Changed += _worldCamera.SetTopInset;
            _bottomInsetProbe.Changed += _worldCamera.SetBottomInset;

            if (_hasPendingOfflineReport)
            {
                _hasPendingOfflineReport = false;
                ShowOfflineReport(_pendingOfflineReport);
            }
        }

        private void Update()
        {
            // Tempo real que os ticks não cobriram (celular voltando do segundo plano, PC acordando
            // da suspensão) vira ganho offline. Um caminho só, igual nas duas plataformas.
            double gapSeconds = _gapDetector.Sample(UtcNowSeconds());
            if (gapSeconds > 0d)
            {
                ApplyOfflineProgress(gapSeconds);
            }

            // Lógica em passo fixo; desenho uma vez por frame, interpolado (ver docs/fluxos/tick-da-simulacao.md).
            // Time.deltaTime já vem multiplicado pela velocidade do jogo (Time.timeScale, ver ApplyGameSpeed).
            int steps = _tickRunner.Advance(Time.deltaTime);
            for (int i = 0; i < steps; i++)
            {
                _simulation.Tick(_tickRunner.StepSeconds);
            }

            _worldPresenter.Render(_tickRunner.Alpha);
            TickAutosave(Time.unscaledDeltaTime);
        }

        // Velocidade do jogo pelo Time.timeScale: acelera de uma vez os ticks (Time.deltaTime) e tudo o que
        // anima na tela (bonecos, partículas, efeitos), então a luta a 3x continua coerente. O autosave usa
        // o tempo real (unscaledDeltaTime) e o ganho offline usa o relógio do sistema: nenhum dos dois muda.
        private static void ApplyGameSpeed(int speed)
        {
            Time.timeScale = speed;
        }

        // Celular: o app vai para segundo plano sem fechar e pode ser morto pelo sistema sem aviso
        // (OnApplicationQuit nem sempre é chamado no Android). Salvar aqui é o que garante o progresso.
        // A volta não precisa de tratamento: o buraco de tempo é detectado no Update.
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveGame();
            }
        }

        // PC: com runInBackground o jogo não pausa ao perder o foco, mas o jogador pode fechar pelo
        // Gerenciador de Tarefas ou desligar o PC. Salvar ao perder o foco é barato e cobre isso.
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveGame();
            }
        }

        private void OnApplicationQuit()
        {
            SaveGame();
        }

        private void TickAutosave(float deltaTime)
        {
            _timeUntilAutosave -= deltaTime;
            if (_timeUntilAutosave <= 0f)
            {
                SaveGame();
            }
        }

        private void LoadGame()
        {
            if (TestLaunchOptions.StartFresh)
            {
                // Teste do zero: nem lê o save (nem paga tempo offline); o próximo save grava por cima.
                Debug.Log("IdleIdle: começando do zero, sem carregar o save (opção de teste).");
                return;
            }

            if (!_saveStorage.TryLoad(out SaveData data))
            {
                return;
            }

            _simulation.Restore(SaveMapper.ToSnapshot(data));
            double elapsedSeconds = (DateTime.UtcNow - SaveMapper.GetSavedAtUtc(data)).TotalSeconds;

            // Ainda no Awake: as telas só são ligadas no Start, então o resumo espera até lá.
            _pendingOfflineReport = CreditOfflineProgress(elapsedSeconds);
            _hasPendingOfflineReport = true;
        }

        // Volta do segundo plano (celular) ou da suspensão (PC) com o jogo aberto: mostra na hora.
        private void ApplyOfflineProgress(double elapsedSeconds)
        {
            ShowOfflineReport(CreditOfflineProgress(elapsedSeconds));
        }

        private OfflineReport CreditOfflineProgress(double elapsedSeconds)
        {
            OfflineReport report = _simulation.ApplyOfflineProgress(elapsedSeconds);

            // Salva na hora: se o app fechasse antes do próximo save, o mesmo tempo fora seria pago de novo.
            SaveGame();
            return report;
        }

        private void ShowOfflineReport(in OfflineReport report)
        {
            _offlinePanel.Show(report, _simulation.Config.Offline.MaxOfflineHours);
        }

        private void SaveGame()
        {
            _timeUntilAutosave = _autosaveIntervalSeconds;
            _saveStorage.Save(SaveMapper.ToSaveData(_simulation.CreateSnapshot(), DateTime.UtcNow));
        }

        // Relógio de parede em segundos. DateTime é struct: chamar todo frame não aloca.
        private static double UtcNowSeconds()
        {
            return (double)DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond;
        }
    }
}
