using System.Collections;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using MeuPequenoReino.StimulusBank;
using MeuPequenoReino.Telemetry;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MeuPequenoReino
{
    /// <summary>Scene composition and screen transitions; session rules live in GameSession.</summary>
    public sealed class GameApplication : MonoBehaviour
    {
        public KingdomDefinition definition;
        public GameUI ui;
        public TrialController trials;
        public TutorialController tutorial;
        public ScoringConfig scoringConfig;
        public GameSession Session { get; private set; }
        public VillageWorld Village { get; private set; }
        public ResolvedTrialSpec[][] SessionResolvedTrials { get; private set; }
        public ResolvedTrialSpec[] SessionTutorialCases { get; private set; }

        int selected = -1;
        bool initialized;
        TrialTelemetrySession telemetry;

        IEnumerator Start()
        {
            if (initialized)
                yield break;
            initialized = true;
            StartSession();
            ui.Show(GameScreen.Menu);
            ui.menu.startButton.onClick.AddListener(StartTutorial);
            ui.observatory.backButton.onClick.AddListener(ReturnToVillage);
            ui.village.actionButton.onClick.AddListener(VillageAction);
            if (ui.village.restartButton != null)
                ui.village.restartButton.onClick.AddListener(RestartFromVillage);
            if (ui.village.constructionDialog != null)
                ui.village.constructionDialog.Initialize(ConfirmSelectedBuilding, CancelSelectedBuilding);
            if (ui.village.greatBookButton != null)
                ui.village.greatBookButton.onClick.AddListener(OpenGreatBook);
            if (ui.village.greatBookView != null)
                ui.village.greatBookView.Initialize(RequestStartFromBook, ResumeFromBook, OpenObservatoryFromBook, OnGreatBookClosed);
            tutorial.Initialize(ui, definition, CompleteTutorialAndConstructFirstHouse, SessionTutorialCases);
            ui.menu.startButton.interactable = false;
            if (!SceneManager.GetSceneByName(definition.villageScene).isLoaded)
                yield return SceneManager.LoadSceneAsync(definition.villageScene, LoadSceneMode.Additive);
            var village = FindFirstObjectByType<VillageWorld>(FindObjectsInactive.Include);
            if (village == null)
                throw new System.InvalidOperationException("Cena da vila não contém VillageWorld.");
            if (!SceneManager.GetSceneByName(VillageWorld.CompositionScene).isLoaded)
                yield return SceneManager.LoadSceneAsync(VillageWorld.CompositionScene, LoadSceneMode.Additive);
            var composition = SceneManager.GetSceneByName(VillageWorld.CompositionScene);
            village.AttachComposition(composition.GetRootGameObjects()[0].GetComponent<VillagePrototype>());
            village.Initialize(Session, definition);
            village.Selected = SelectBuilding;
            village.gameObject.SetActive(false);
            ui.village.BindVillage(village);
            ui.trial.BindEnvironment(village.Lighting, trials);
            ui.tutorialFirst.BindEnvironment(village.Lighting);
            ui.tutorialSecond.BindEnvironment(village.Lighting);
            ui.menu.ShowScenery(village);
            Village = village;
            ui.menu.startButton.interactable = true;
            ui.menu.SelectDefaultAction(forceReselect: true);
        }

        void StartTutorial()
        {
            if (Session.Screen != GameScreen.Menu)
                return;
            if (!ui.menu.startButton.interactable || !ui.menu.IsAcceptingConfirmInput)
                return;
            Village?.EnsureGameplayClockStarted();
            OpenTelemetry();
            Session.Screen = GameScreen.Tutorial;
            tutorial.Play();
        }

        void CompleteTutorialAndConstructFirstHouse()
        {
            if (Session == null)
                return;
            if (Session.TryCompleteInitialTutorialHouse())
            {
                StartCoroutine(ShowFirstHouseConstruction());
                return;
            }

            // Idempotent guard: repeating the tutorial never duplicates the initial house, rewards, or progression.
            ShowVillage();
        }

        IEnumerator ShowFirstHouseConstruction()
        {
            CloseConstructionDialog();
            Session.Screen = GameScreen.BuildingComplete;
            Village.PrepareFirstHouseReveal();
            Village.gameObject.SetActive(true);
            ui.Show(Session.Screen);
            RefreshHUD();
            Sprite feedbackIcon = ui != null && ui.village != null && ui.village.constructionDialog != null && ui.village.constructionDialog.confirmCheckIcon != null
                ? ui.village.constructionDialog.confirmCheckIcon.sprite
                : null;
            yield return Village.RevealFirstHouse(feedbackIcon);
            Session.Screen = Session.Complete ? GameScreen.FinalVillage : GameScreen.Village;
            ui.Show(Session.Screen);
            Village.Refresh();
            RefreshHUD();
        }

        public void StartBuilding(int index)
        {
            if (Village.Busy || trials.Busy || !Session.StartBuilding(index))
                return;
            Village?.EnsureGameplayClockStarted();
            OpenTelemetry();
            CloseConstructionDialog();
            Village.gameObject.SetActive(false);
            trials.Present(false);
        }

        void FinishBuilding(int index)
        {
            StartCoroutine(ShowConstruction(index));
        }

        IEnumerator ShowConstruction(int index)
        {
            CloseConstructionDialog();
            Session.Screen = GameScreen.BuildingComplete;
            Village.gameObject.SetActive(true);
            Village.Refresh();
            ui.Show(Session.Screen);
            RefreshHUD();
            yield return Village.Reveal(index);
            Session.Screen = Session.Complete ? GameScreen.FinalVillage : GameScreen.Village;
            RefreshHUD();
            if (Session.Complete)
                EndTelemetry();
        }

        public void ShowVillage()
        {
            Session.Screen = Session.Complete ? GameScreen.FinalVillage : GameScreen.Village;
            CloseConstructionDialog();
            Village.gameObject.SetActive(true);
            Village.Refresh();
            ui.Show(Session.Screen);
            RefreshHUD();
        }

        void SelectBuilding(VillageBuilding building)
        {
            if (Village.Busy)
                return;
            if (building.Built)
            {
                if (building.definition.opensObservatory)
                {
                    CloseConstructionDialog();
                    Session.Screen = GameScreen.Observatory;
                    Village.gameObject.SetActive(false);
                    ui.Show(Session.Screen);
                }

                return;
            }

            if (Session.Paused)
                return;

            bool unlocked = Session.IsUnlocked(building.Index);
            selected = unlocked ? building.Index : -1;
            foreach (var b in Village.buildings)
                b.SetSelected(b == building);

            if (ui.village.constructionDialog != null)
            {
                if (Village.cameraDrag != null)
                    Village.cameraDrag.InputBlocked = true;
                if (unlocked)
                    ui.village.constructionDialog.ShowAvailable(building.definition);
                else
                    ui.village.constructionDialog.ShowLocked(building.definition, Session, definition);
            }
            RefreshHUD();
        }

        void ConfirmSelectedBuilding()
        {
            if (Village == null || Village.Busy || Session.Paused || selected < 0 || !Session.IsUnlocked(selected))
                return;
            int target = selected;
            CloseConstructionDialog();
            StartBuilding(target);
        }

        void CancelSelectedBuilding()
        {
            CloseConstructionDialog();
            RefreshHUD();
        }

        void CloseConstructionDialog()
        {
            selected = -1;
            if (ui != null && ui.village != null && ui.village.constructionDialog != null)
                ui.village.constructionDialog.Hide();
            if (ui != null && ui.village != null && ui.village.greatBookView != null && ui.village.greatBookView.IsOpen)
                ui.village.greatBookView.Close(notifyCallback: false);
            if (Village != null)
            {
                if (Village.cameraDrag != null)
                    Village.cameraDrag.InputBlocked = false;
                foreach (var b in Village.buildings)
                    b.SetSelected(false);
            }
        }

        public void OpenGreatBook()
        {
            if (Village == null || Village.Busy || Session == null || ui == null || ui.village == null || ui.village.greatBookView == null)
                return;
            if (Session.Screen != GameScreen.Village && Session.Screen != GameScreen.FinalVillage)
                return;
            if (ui.village.IsDialogOpen || ui.village.IsBookOpen)
                return;

            CloseConstructionDialog();
            if (Village.cameraDrag != null)
                Village.cameraDrag.InputBlocked = true;
            ui.village.greatBookView.Open(Session, definition);
            RefreshHUD();
        }

        void OnGreatBookClosed()
        {
            if (Village != null && Village.cameraDrag != null && (ui == null || ui.village == null || !ui.village.IsDialogOpen))
                Village.cameraDrag.InputBlocked = false;
            RefreshHUD();
        }

        void RequestStartFromBook(int buildingIndex)
        {
            if (Village == null || Village.Busy || Session == null || Session.Paused ||
                definition == null || buildingIndex < 0 || buildingIndex >= definition.buildings.Length)
                return;
            var target = Village.Find(definition.buildings[buildingIndex]);
            if (target == null || target.Built)
                return;

            if (ui.village.greatBookView != null && ui.village.greatBookView.IsOpen)
                ui.village.greatBookView.Close(notifyCallback: false);
            SelectBuilding(target);
        }

        void ResumeFromBook()
        {
            if (Village == null || Village.Busy || Session == null || !Session.Paused)
                return;
            CloseConstructionDialog();
            Village.gameObject.SetActive(false);
            trials.Resume();
        }

        void OpenObservatoryFromBook()
        {
            if (Village == null || Village.Busy || Session == null || Village.buildings == null)
                return;
            var observatory = System.Array.Find(Village.buildings, b => b != null && b.definition != null && b.definition.opensObservatory);
            if (observatory == null || !observatory.Built)
                return;
            CloseConstructionDialog();
            Session.Screen = GameScreen.Observatory;
            Village.gameObject.SetActive(false);
            ui.Show(Session.Screen);
        }

        void ReturnToVillage()
        {
            ShowVillage();
        }

        void VillageAction()
        {
            if (Village.Busy)
                return;
            if (Session.Paused)
            {
                CloseConstructionDialog();
                Village.gameObject.SetActive(false);
                trials.Resume();
                return;
            }

            if (Session.Complete)
            {
                Restart();
                return;
            }

            if (selected >= 0)
                StartBuilding(selected);
        }

        void RestartFromVillage()
        {
            if (Village.Busy || !Session.Complete)
                return;
            Restart();
        }

        void RefreshHUD()
        {
            ui.village.Refresh(Session, Village != null && Village.Busy);
        }

        public void Restart()
        {
            StopAllCoroutines();
            tutorial?.CancelTutorial();
            EndTelemetry();
            StartSession();
            CloseConstructionDialog();
            Village.ResetView();
            Village.Initialize(Session, definition);
            Village.gameObject.SetActive(false);
            ui.Show(GameScreen.Menu);
            ui.menu.ShowScenery(Village);
            ui.menu.SelectDefaultAction(forceReselect: true);
        }

        void StartSession()
        {
            SessionResolvedTrials = definition.ResolveSessionTrials(out var tutCases);
            SessionTutorialCases = tutCases;
            Session = definition.CreateSession(
                scoringConfig != null ? scoringConfig.CreateRules() : ScoringRules.Default,
                SessionResolvedTrials);
            telemetry = null;
            if (ui != null && ui.trial != null)
                ui.trial.ResetVillagerQueueForSession();
            if (initialized && tutorial != null && SessionTutorialCases != null && SessionTutorialCases.Length > 0)
                tutorial.ApplyResolvedTutorialCases(SessionTutorialCases);
            trials.Initialize(Session, definition, ui, ShowVillage, FinishBuilding, null, SessionResolvedTrials);
        }

        void OpenTelemetry()
        {
            if (telemetry != null)
                return;
            telemetry = new TrialTelemetrySession(Application.version, Application.persistentDataPath);
            trials.Initialize(Session, definition, ui, ShowVillage, FinishBuilding, telemetry, SessionResolvedTrials);
        }

        void EndTelemetry()
        {
            if (trials != null)
                trials.CancelTrial();
            telemetry?.End(Time.realtimeSinceStartupAsDouble);
        }

        void OnApplicationQuit() => EndTelemetry();

        void OnDestroy() => EndTelemetry();
    }
}
