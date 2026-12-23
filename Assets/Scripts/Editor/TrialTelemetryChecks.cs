using System;
using System.Globalization;
using System.IO;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using MeuPequenoReino.Telemetry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class TrialTelemetryChecks
{
    const string Key = "MPRTelemetryCheck";
    const string ReportDirectory = "Library/TelemetryValidation";
    const string PlayReport = ReportDirectory + "/play.txt";
    static int stage;
    static double entered, firstSegment, pauseDuration, nextTick;
    static string sessionFile, trialId, trialStartedAt;
    static long firstResponse;
    static bool trialFocused;
    static double trialTimeOffset;

    static TrialTelemetryChecks()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    public static void RunStorage()
    {
        Directory.CreateDirectory(ReportDirectory);
        string report = ReportDirectory + "/storage.txt";
        File.WriteAllText(report, $"Application.persistentDataPath = {Application.persistentDataPath}\n");
        string root = Path.Combine(Path.GetTempPath(), "MPR-Telemetry-" + Guid.NewGuid().ToString("N"));
        try
        {
            // Verify historical 1.0 and experimental pre-release 2.0 session files in Telemetry/ are never rewritten when creating a final 2.0 session
            string telemetryDir = Path.Combine(root, "Telemetry");
            Directory.CreateDirectory(telemetryDir);
            string legacyPath = Path.Combine(telemetryDir, "session_legacy10fixture.json");
            const string legacyJson = "{\n  \"schema_version\": \"1.0\",\n  \"session_id\": \"legacy10fixture\",\n  \"game_version\": \"1.0-legacy\",\n  \"started_at_utc\": \"2026-11-26T12:00:00.0000000Z\",\n  \"trials\": []\n}\n";
            File.WriteAllText(legacyPath, legacyJson);
            string preRelease20Path = Path.Combine(telemetryDir, "session_prerelease20fixture.json");
            const string preRelease20Json = "{\n  \"schema_version\": \"2.0\",\n  \"session_id\": \"prerelease20fixture\",\n  \"game_version\": \"1.0-prerelease\",\n  \"started_at_utc\": \"2026-12-21T22:00:00.0000000Z\",\n  \"trials\": [{\"stimulus_catalog_version\": \"e4-bank-1.0.0\", \"stimulus_id\": \"SM_C05_118BD2\"}]\n}\n";
            File.WriteAllText(preRelease20Path, preRelease20Json);

            var session = new TrialTelemetrySession("synthetic-test", root);
            string file = SessionFiles(root).Single(p => p != legacyPath && p != preRelease20Path);
            var initial = Read(file);
            Check(initial.schema_version == TelemetrySessionRecord.CurrentSchemaVersion && initial.schema_version == "2.0" &&
                initial.game_version == "synthetic-test" &&
                Guid.TryParseExact(initial.session_id, "N", out _) &&
                DateTime.TryParseExact(initial.started_at_utc, "O", CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var started) && started.Kind == DateTimeKind.Utc &&
                initial.trials.Count == 0 && Path.GetFileName(file) == $"session_{initial.session_id}.json" &&
                File.ReadAllText(legacyPath) == legacyJson && File.ReadAllText(preRelease20Path) == preRelease20Json,
                "Cria JSON de sessão schema 2.0 final preservando arquivos históricos 1.0 e pré-lançamento 2.0 intactos.", report);

            session.BeginTrial("synthetic-building", 0, 7, false, 135, "Z", 1);
            string rawTrialJson = File.ReadAllText(file);
            var revealed = Read(file).trials.Single();
            Check(revealed.trial_index == 1 && revealed.candidate_index == 0 && IsOpen(revealed) &&
                !rawTrialJson.Contains("stimulus_catalog_version", StringComparison.Ordinal) &&
                !rawTrialJson.Contains("stimulus_id", StringComparison.Ordinal) &&
                !rawTrialJson.Contains("presentation_config_id", StringComparison.Ordinal) &&
                !rawTrialJson.Contains("reference_orientation_preset", StringComparison.Ordinal) &&
                !rawTrialJson.Contains("effective_disparity_degrees", StringComparison.Ordinal) &&
                !rawTrialJson.Contains("provisional_complexity_level", StringComparison.Ordinal),
                "A revelação grava o contrato 2.0 final sem os 6 campos aditivos removidos.", report);
            session.RecordAttempt(true, false, 4.350, ScoringRules.Default.Evaluate(0, false));
            var first = Read(file).trials.Single();
            Check(IsOpen(first) && first.trial_id == revealed.trial_id && first.started_at_utc == revealed.started_at_utc &&
                first.candidate_index == revealed.candidate_index && first.attempts.Count == 1 &&
                first.attempts[0].response_time_ms == 4350,
                "Persiste o primeiro erro enquanto o trial ainda está ativo.", report);
            session.PauseTrial(10);
            session.ResumeTrial(11.25);
            session.PauseTrial(14);
            session.ResumeTrial(16);
            var resumedTrial = Read(file).trials.Single();
            Check(resumedTrial.paused_duration_ms == 3250 && IsOpen(resumedTrial) &&
                resumedTrial.trial_id == first.trial_id && resumedTrial.started_at_utc == first.started_at_utc &&
                resumedTrial.candidate_index == first.candidate_index,
                "Acumula duas pausas explícitas sem mudar a ocorrência.", report);

            string previous = File.ReadAllText(file);
            string directory = Path.GetDirectoryName(file);
            string held = directory + "-held";
            int logged = 0;
            void OnLog(string message, string stack, LogType type)
            {
                if (type == LogType.Error && message.StartsWith("[Telemetry] Falha ao salvar", StringComparison.Ordinal))
                    logged++;
            }
            Directory.Move(directory, held);
            File.WriteAllText(directory, "synthetic directory conflict");
            Application.logMessageReceived += OnLog;
            try
            {
                session.RecordAttempt(true, false, 1.125, ScoringRules.Default.Evaluate(0, false));
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                File.Delete(directory);
                Directory.Move(held, directory);
            }
            Check(logged == 1 && File.ReadAllText(file) == previous,
                "Falha de I/O chega ao Console e o último JSON permanece íntegro.", report);

            session.RecordAttempt(false, true, 2.890, ScoringRules.Default.Evaluate(0, true));
            var completed = Read(file).trials.Single();
            Check(completed.status == "completed" && IsUtc(completed.ended_at_utc) &&
                completed.trial_id == first.trial_id && completed.started_at_utc == first.started_at_utc &&
                completed.candidate_index == first.candidate_index &&
                completed.paused_duration_ms == 3250 && completed.attempts.Count == 3 &&
                completed.attempts.Select(a => a.attempt_index).SequenceEqual(new[] { 1, 2, 3 }) &&
                completed.attempts.Select(a => a.response_time_ms).SequenceEqual(new long[] { 4350, 1125, 2890 }) &&
                completed.attempts.Select(a => a.is_correct).SequenceEqual(new[] { false, false, true }) &&
                completed.attempts.Select(a => a.player_answer).SequenceEqual(new[] { "SERVE", "SERVE", "NAO_SERVE" }),
                "A próxima gravação recupera a tentativa em memória, preserva a ordem e conclui o trial.", report);

            Check(completed.attempts.All(a => a.base_points == 100 && a.streak_before == 0) &&
                completed.attempts.Select(a => a.streak_after).SequenceEqual(new[] { 0, 0, 1 }) &&
                completed.attempts.Select(a => a.streak_multiplier).SequenceEqual(new[] { 0f, 0f, 1f }) &&
                completed.attempts.Select(a => a.points_earned).SequenceEqual(new[] { 0d, 0d, 100d }),
                "Persiste a pontuação em cada resposta, inclusive a recuperada após falha de I/O.", report);

            session.BeginTrial("synthetic-building", 1, 8, true, 180, "Y", 20);
            var open = Read(file).trials.Last();
            Check(open.trial_index == 2 && open.candidate_index == 1 && IsOpen(open),
                "Segunda peça tem índice local 1 e índice de sessão 2.", report);
            previous = File.ReadAllText(file);
            var newer = new TrialTelemetrySession("synthetic-test", root);
            string newFile = SessionFiles(root).Single(path => path != file && path != legacyPath && path != preRelease20Path);
            Check(Read(newFile).session_id != initial.session_id && Read(newFile).schema_version == "2.0" &&
                File.ReadAllText(file) == previous && File.ReadAllText(legacyPath) == legacyJson &&
                File.ReadAllText(preRelease20Path) == preRelease20Json &&
                Read(file).trials.Last().status == "in_progress",
                "Outra execução deixa o snapshot parcial anterior e arquivos históricos 1.0/pré-2.0 intactos.", report);
            newer.End(21);
            session.End(22);
            var ended = Read(file).trials;
            Check(ended[1].status == "interrupted" && IsUtc(ended[1].ended_at_utc) &&
                ended[1].trial_id == open.trial_id && ended[1].started_at_utc == open.started_at_utc &&
                ended[1].candidate_index == open.candidate_index && ended[0].status == "completed" &&
                ended[0].ended_at_utc == completed.ended_at_utc && Directory.GetFiles(directory, "*.tmp").Length == 0,
                "Encerramento interrompe apenas o trial ativo e preserva o concluído.", report);
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }
    }

    public static void RunPlay()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Execute em Edit Mode.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Salve as cenas modificadas antes de executar a verificação.");

        Directory.CreateDirectory(ReportDirectory);
        string root = Application.persistentDataPath;
        File.WriteAllText(PlayReport, $"Application.persistentDataPath = {root}\n");
        SessionState.SetString(Key + "Files", string.Join("|", SessionFiles(root)));
        SessionState.SetFloat(Key + "Started", (float)EditorApplication.timeSinceStartup);
        SessionState.SetBool(Key + "Background", PlayerSettings.runInBackground);
        SessionState.SetBool(Key + "Active", true);
        SessionState.SetString(Key + "ClosingFile", "");
        stage = 0;
        nextTick = 0;
        EditorApplication.isPaused = false;
        EditorSceneManager.OpenScene("Assets/Scenes/Kingdom.unity");
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key + "Active", false) || !EditorApplication.isPlaying || stage < 0)
            return;
        EditorApplication.QueuePlayerLoopUpdate();
        if (EditorApplication.isPaused)
            EditorApplication.isPaused = false;
        double editorTime = EditorApplication.timeSinceStartup;
        if (editorTime < nextTick)
            return;
        nextTick = editorTime + .025;
        Application.runInBackground = true;
        try
        {
            var app = UnityEngine.Object.FindFirstObjectByType<GameApplication>();
            if (editorTime - SessionState.GetFloat(Key + "Started", 0) > 90)
                throw new TimeoutException($"Tempo excedido na etapa {stage}. Tela: {app?.Session?.Screen}, " +
                    $"trial ocupado: {app?.trials.Busy}, retrato pronto: {app?.ui.trial.portrait.HasArrived}, quadro: {Time.frameCount}.");
            if (app != null && app.Village != null)
                Drive(app, Time.realtimeSinceStartupAsDouble);
        }
        catch (Exception error)
        {
            File.AppendAllText(PlayReport, $"FAIL {error}\n");
            Stop();
        }
    }

    static void Drive(GameApplication app, double now)
    {
        var session = app.Session;
        var ui = app.ui;
        var ready = session.Screen == GameScreen.Trial && !app.trials.Busy;
        switch (stage)
        {
            case 0:
                Check(app.scoringConfig != null && app.scoringConfig.basePoints == 100 &&
                    app.scoringConfig.streak1To2 == 1f && app.scoringConfig.streak3To4 == 1.25f &&
                    app.scoringConfig.streak5To7 == 1.5f && app.scoringConfig.streak8Plus == 2f,
                    "Kingdom vincula o asset com os valores provisórios de pontuação.");
                app.Village.revealDurationScale = 0.05f;
                app.tutorial.ReadFocused = () => true;
                trialFocused = true;
                trialTimeOffset = 0;
                var window = new Vector2Int(Screen.width, Screen.height);
                app.trials.ReadTiming = () => new TrialController.TimingSample(
                    Time.realtimeSinceStartupAsDouble + trialTimeOffset, 0, trialFocused, window);
                var config = app.trials.timeoutConfig;
                Check(config != null && config.neutralPromptSeconds == 45 && config.interruptionSeconds == 75,
                    "Kingdom vincula a configuração padrão de 45 s e 75 s.");
                var previous = SessionState.GetString(Key + "Files", "").Split('|');
                Check(!SessionFiles(Application.persistentDataPath).Except(previous).Any(),
                    "Menu não cria arquivo de telemetria.");
                ui.menu.startButton.onClick.Invoke();
                sessionFile = SessionFiles(Application.persistentDataPath).Except(previous).Single();
                var initial = Read(sessionFile);
                Check(initial.game_version == Application.version && initial.trials.Count == 0,
                    "Novo jogo cria o arquivo com a versão configurada e o tutorial fica fora dos trials.");
                Advance(now);
                break;
            case 1 when session.Screen == GameScreen.Tutorial:
                AdvanceTutorial(app);
                break;
            case 1 when session.Screen == GameScreen.Village && !app.Village.Busy:
                Check(session.InitialTutorialHouseBuilt && session.CompletedBuildings == 0 &&
                    session.TotalPoints == 0 && session.Streak == 0 && Read(sessionFile).trials.Count == 0,
                    "Primeira casa conclui o tutorial sem gravar trials, pontos ou sequência na telemetria.");
                app.StartBuilding(0);
                break;
            case 1 when ready:
                var trial = Read(sessionFile).trials.Single();
                CheckStimulus(app, trial, 1);
                Check(IsOpen(trial) && trial.attempts.Count == 0 &&
                    ui.trial.reference.gameObject.activeInHierarchy && ui.trial.servesButton.interactable,
                    "Apresentação abre um registro sem tentativas.");
                trialId = trial.trial_id;
                trialStartedAt = trial.started_at_utc;
                Advance(now);
                break;
            case 2 when now - entered >= .35:
                bool expected = app.definition.GetTrial(session).structuralMatch;
                Respond(app, !expected);
                Respond(app, expected);
                var afterError = Read(sessionFile).trials.Single();
                CheckStimulus(app, afterError, 1);
                var wrong = afterError.attempts.Single();
                Check(IsOpen(afterError) && afterError.trial_id == trialId && afterError.started_at_utc == trialStartedAt &&
                    wrong.attempt_index == 1 && !wrong.is_correct &&
                    wrong.player_answer == (expected ? "NAO_SERVE" : "SERVE") &&
                    NearActiveTime(wrong.response_time_ms, now - entered) && session.CandidateIndex == 0 &&
                    ui.trial.feedback.text == "Vamos observar mais uma vez.",
                    "Registra só o erro aceito, com tempo ativo e feedback preservado.");
                firstResponse = wrong.response_time_ms;
                Advance(now);
                break;
            case 3 when ready:
                Advance(now);
                break;
            case 4 when now - entered >= .30:
                firstSegment = now - entered;
                ui.trial.visitButton.onClick.Invoke();
                Check(session.Paused && ui.village.gameObject.activeInHierarchy,
                    "Visita à vila pausa a tentativa.");
                Advance(now);
                break;
            case 5 when now - entered >= 1.35:
                pauseDuration = now - entered;
                ui.village.actionButton.onClick.Invoke();
                var resumed = Read(sessionFile).trials.Single();
                CheckStimulus(app, resumed, 1);
                Check(!session.Paused && IsOpen(resumed) && resumed.trial_id == trialId &&
                    resumed.started_at_utc == trialStartedAt &&
                    resumed.attempts.Single().response_time_ms == firstResponse &&
                    Math.Abs(resumed.paused_duration_ms - pauseDuration * 1000) < 150,
                    "Retomada preserva ID, erro anterior e tempo de pausa separado.");
                Advance(now);
                break;
            case 6 when ready:
                Advance(now);
                break;
            case 7 when now - entered >= .30:
                bool answer = app.definition.GetTrial(session).structuralMatch;
                Respond(app, answer);
                app.trials.Answer(answer);
                var completed = Read(sessionFile).trials.Single();
                Check(completed.trial_id == trialId && completed.status == "completed" && completed.attempts.Count == 2 &&
                    completed.started_at_utc == trialStartedAt && IsUtc(completed.ended_at_utc) && completed.candidate_index == 0 &&
                    completed.attempts[0].response_time_ms == firstResponse && completed.attempts[1].attempt_index == 2 &&
                    completed.attempts[1].is_correct && completed.attempts[1].player_answer == (answer ? "SERVE" : "NAO_SERVE") &&
                    NearActiveTime(completed.attempts[1].response_time_ms, firstSegment + now - entered) &&
                    completed.attempts[1].response_time_ms < pauseDuration * 1000,
                    "Acerto conclui com segunda tentativa e soma os trechos ativos sem a pausa.");
                var scored = completed.attempts[1];
                Check(completed.attempts[0].points_earned == 0 && scored.streak_before == 0 &&
                    scored.streak_after == 1 && scored.base_points == 100 && scored.streak_multiplier == 1f &&
                    scored.points_earned == 100 && session.TotalPoints == 100 && session.Streak == 1,
                    "Acerto após pausa pontua uma vez; o evento duplicado não pontua.");
                Advance(now);
                break;
            case 8 when ready:
                var next = Read(sessionFile).trials.Last();
                CheckStimulus(app, next, 2);
                Check(next.trial_id != trialId && IsOpen(next), "Próxima apresentação abre outra ocorrência.");
                trialId = next.trial_id;
                trialStartedAt = next.started_at_utc;
                ui.trial.visitButton.onClick.Invoke();
                Advance(now);
                break;
            case 9 when now - entered >= .30:
                var files = SessionFiles(Application.persistentDataPath);
                Check(session.Streak == 1 && session.TotalPoints == 100,
                    "Pausar outra ocorrência preserva a pontuação da sessão.");
                app.Restart();
                Check(app.Session.Streak == 0 && app.Session.TotalPoints == 0,
                    "Reiniciar começa uma sessão com pontuação própria.");
                string oldFile = sessionFile;
                string saved = File.ReadAllText(oldFile);
                Check(!SessionFiles(Application.persistentDataPath).Except(files).Any(),
                    "Voltar ao menu após reiniciar não grava uma sessão vazia.");
                var ended = Read(oldFile);
                Check(ended.trials[0].status == "completed" && ended.trials[1].status == "interrupted" &&
                    ended.trials[1].trial_id == trialId && ended.trials[1].started_at_utc == trialStartedAt &&
                    IsUtc(ended.trials[1].ended_at_utc) && ended.trials[1].paused_duration_ms >= 250 && ended.trials[1].attempts.Count == 0 &&
                    app.Session.Screen == GameScreen.Menu, "Reinício interrompe o trial pausado e retorna ao menu.");
                ui.menu.startButton.onClick.Invoke();
                sessionFile = SessionFiles(Application.persistentDataPath).Except(files).Single();
                var restarted = Read(sessionFile);
                Check(restarted.session_id != ended.session_id && restarted.trials.Count == 0 &&
                    File.ReadAllText(oldFile) == saved, "Novo jogo cria outro arquivo e preserva a sessão anterior.");
                File.AppendAllText(PlayReport, $"Controlled session = {oldFile}\n");
                Advance(now);
                break;
            case 10 when session.Screen == GameScreen.Tutorial:
                AdvanceTutorial(app);
                break;
            case 10 when session.Screen == GameScreen.Village && !app.Village.Busy:
                Check(session.InitialTutorialHouseBuilt && Read(sessionFile).trials.Count == 0,
                    "Segunda execução conclui a primeira casa mantendo zero trials medidos antes da seleção.");
                app.StartBuilding(0);
                break;
            case 10 when ready:
                var focused = Read(sessionFile).trials.Single();
                trialId = focused.trial_id;
                trialStartedAt = focused.started_at_utc;
                trialFocused = false;
                app.trials.OnApplicationFocus(false);
                Respond(app, app.definition.GetTrial(session).structuralMatch);
                var unfocused = Read(sessionFile).trials.Single();
                Check(unfocused.trial_id == trialId && unfocused.status == "interrupted" &&
                    unfocused.started_at_utc == trialStartedAt && IsUtc(unfocused.ended_at_utc) &&
                    unfocused.attempts.Count == 0 && !ui.trial.servesButton.interactable &&
                    !app.trials.ResponseTimingOrigin.HasValue,
                    "Perda de foco simulada fecha e grava de imediato, sem aceitar a resposta.");
                Advance(now);
                break;
            case 11 when now - entered >= .25:
                Check(Read(sessionFile).trials.Count == 1 && !app.trials.ResponseTimingOrigin.HasValue,
                    "Enquanto fora de foco não há novo trial, nem origem do RT.");
                trialFocused = true;
                app.trials.OnApplicationFocus(true);
                Advance(now);
                break;
            case 12 when ready:
                var replay = Read(sessionFile).trials.Last();
                CheckStimulus(app, replay, 2);
                Check(replay.trial_id != trialId && IsOpen(replay) && replay.started_at_utc != trialStartedAt &&
                    replay.attempts.Count == 0 && session.CandidateIndex == 0 &&
                    session.Pieces(session.CurrentBuilding) == 0, "Retorno do foco reapresenta a peça sem progresso.");
                trialId = replay.trial_id;
                trialStartedAt = replay.started_at_utc;
                trialTimeOffset = TrialTimeoutConfig.DefaultInterruptionSeconds;
                Respond(app, app.definition.GetTrial(session).structuralMatch);
                var timedOut = Read(sessionFile).trials.Last();
                Check(timedOut.trial_id == trialId && timedOut.status == "interrupted" && timedOut.attempts.Count == 0 &&
                    timedOut.started_at_utc == trialStartedAt && IsUtc(timedOut.ended_at_utc) &&
                    !app.trials.ResponseTimingOrigin.HasValue && session.CandidateIndex == 0,
                    "Relógio acelerado atinge o limite padrão de 75 s e grava sem resposta ou progresso.");
                Advance(now);
                break;
            case 13 when ready:
                var afterTimeout = Read(sessionFile).trials.Last();
                CheckStimulus(app, afterTimeout, 3);
                Check(afterTimeout.trial_id != trialId && IsOpen(afterTimeout) && afterTimeout.started_at_utc != trialStartedAt &&
                    afterTimeout.attempts.Count == 0, "Depois dos 75 s, a peça retorna com ID novo.");
                SessionState.SetString(Key + "ClosingFile", sessionFile);
                Stop();
                break;
        }
    }

    static void AdvanceTutorial(GameApplication app)
    {
        var ui = app.ui;
        var tutorial = app.tutorial;
        tutorial.ApplyFastDurationsForTest(0.03f);
        if (ui.tutorialFirst.gameObject.activeInHierarchy)
        {
            if (tutorial.CurrentStage == TutorialController.Stage.NarrativeIntro &&
                ui.tutorialFirst.narrativeIntro != null && ui.tutorialFirst.narrativeIntro.advanceButton != null &&
                ui.tutorialFirst.narrativeIntro.advanceButton.IsInteractable())
                ui.tutorialFirst.narrativeIntro.advanceButton.onClick.Invoke();
            else if (tutorial.AdvanceUnlocked && ui.tutorialFirst.nextButton != null && ui.tutorialFirst.nextButton.IsInteractable())
                ui.tutorialFirst.nextButton.onClick.Invoke();
        }
        else if (ui.tutorialSecond.gameObject.activeInHierarchy)
        {
            if (tutorial.CurrentStage == TutorialController.Stage.GuidedCompatible &&
                tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                ui.tutorialSecond.servesButton != null && ui.tutorialSecond.servesButton.IsInteractable())
                ui.tutorialSecond.servesButton.onClick.Invoke();
            else if (tutorial.CurrentStage == TutorialController.Stage.GuidedIncompatible &&
                tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                ui.tutorialSecond.rejectsButton != null && ui.tutorialSecond.rejectsButton.IsInteractable())
                ui.tutorialSecond.rejectsButton.onClick.Invoke();
            else if (tutorial.CurrentStage == TutorialController.Stage.IndependentPractice &&
                ui.tutorialSecond.servesButton != null && ui.tutorialSecond.servesButton.IsInteractable() &&
                ui.tutorialSecond.rejectsButton != null && ui.tutorialSecond.rejectsButton.IsInteractable())
                (tutorial.IndependentPracticeExpectedServes ? ui.tutorialSecond.servesButton : ui.tutorialSecond.rejectsButton).onClick.Invoke();
        }
    }

    static void Respond(GameApplication app, bool serves)
    {
        var view = app.ui.trial;
        (serves ? view.servesButton : view.rejectsButton).onClick.Invoke();
    }

    static void CheckStimulus(GameApplication app, TelemetryTrialRecord record, int index)
    {
        var session = app.Session;
        if (app.SessionResolvedTrials != null)
        {
            var spec = app.SessionResolvedTrials[session.CurrentBuilding][session.CandidateIndex];
            var bank = app.definition.stimulusBank;
            bool uniqueInBank = false;
            if (bank != null && record.model_id >= 0 && record.model_id < bank.identities.Length)
            {
                string sid = bank.identities[record.model_id].stimulusId;
                bool expectMirrored = record.condition == "mirrored_rotated";
                var matches = bank.usableConfigurations
                    .Where(c => c.stimulusId == sid &&
                        c.isMirrored == expectMirrored &&
                        c.rotationAxisLabel == record.rotation_axis &&
                        Mathf.Abs(c.nominalAngleDeg - record.rotation_angle_degrees) < 0.5f)
                    .ToList();
                uniqueInBank = matches.Count == 1 &&
                    matches[0].configId == spec.PresentationConfigId &&
                    matches[0].refPresetIndex == spec.ReferencePresetIndex;
            }
            Check(Guid.TryParseExact(record.trial_id, "N", out _) && record.trial_index == index &&
                record.building_id == app.definition.buildings[session.CurrentBuilding].id &&
                record.candidate_index == session.CandidateIndex &&
                record.model_id == spec.LegacyModelIndex && record.rotation_angle_degrees == spec.NominalAngleDeg &&
                record.rotation_axis == spec.RotationAxisLabel && record.condition == (spec.StructuralMatch ? "rotated" : "mirrored_rotated") &&
                record.expected_answer == (session.IsCorrect(true) ? "SERVE" : "NAO_SERVE") &&
                uniqueInBank,
                $"Trial {index} corresponde univocamente à configuração real do banco e4-bank-1.0.0 via (model_id, condition, axis, angle).");
            return;
        }

        var stimulus = app.definition.GetTrial(session);
        var coordinates = stimulus.rotationAxis;
        var rotationAxis = new Vector3(coordinates.x, coordinates.y, coordinates.z);
        string axis = rotationAxis == Vector3.right ? "X" : rotationAxis == Vector3.up ? "Y" : "Z";
        Check(Guid.TryParseExact(record.trial_id, "N", out _) && record.trial_index == index &&
            record.building_id == app.definition.buildings[session.CurrentBuilding].id &&
            record.candidate_index == session.CandidateIndex &&
            record.model_id == stimulus.EffectiveModelId && record.rotation_angle_degrees == stimulus.rotation &&
            record.rotation_axis == axis && record.condition == (stimulus.structuralMatch ? "rotated" : "mirrored_rotated") &&
            record.expected_answer == (session.IsCorrect(true) ? "SERVE" : "NAO_SERVE"),
            $"Trial {index} corresponde à configuração real.");
    }

    static bool IsOpen(TelemetryTrialRecord trial) =>
        trial.status == "in_progress" && IsUtc(trial.started_at_utc) && trial.ended_at_utc == "";

    static bool IsUtc(string value) => DateTime.TryParseExact(value, "O", CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind, out var timestamp) && timestamp.Kind == DateTimeKind.Utc;

    static bool NearActiveTime(long recorded, double seconds) =>
        recorded >= seconds * 1000 - 25 && recorded <= seconds * 1000 + 300;

    static void Advance(double now)
    {
        stage++;
        entered = now;
    }

    static void Stop()
    {
        stage = -1;
        EditorApplication.isPlaying = false;
    }

    static void OnPlayModeChanged(PlayModeStateChange mode)
    {
        if (mode != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key + "Active", false))
            return;
        SessionState.SetBool(Key + "Active", false);
        PlayerSettings.runInBackground = SessionState.GetBool(Key + "Background", false);
        bool success = false;
        try
        {
            string file = SessionState.GetString(Key + "ClosingFile", "");
            var closed = string.IsNullOrEmpty(file) ? null : Read(file).trials;
            Check(closed?.Count == 3 && closed.All(trial => trial.status == "interrupted" && IsUtc(trial.ended_at_utc)),
                "Ao sair do Play Mode, o trial ativo termina como interrompido, com fim em UTC.");
            File.AppendAllText(PlayReport, $"Interrupted session = {file}\n");
            success = true;
        }
        catch (Exception error)
        {
            File.AppendAllText(PlayReport, $"FAIL {error}\n");
        }
        if (Application.isBatchMode)
            EditorApplication.Exit(success ? 0 : 1);
    }

    static string[] SessionFiles(string root)
    {
        string directory = Path.Combine(root, "Telemetry");
        return Directory.Exists(directory) ? Directory.GetFiles(directory, "session_*.json") : Array.Empty<string>();
    }

    static TelemetrySessionRecord Read(string file) => JsonUtility.FromJson<TelemetrySessionRecord>(File.ReadAllText(file));

    static void Check(bool condition, string text, string report = PlayReport)
    {
        if (!condition)
            throw new InvalidOperationException(text);
        File.AppendAllText(report, $"PASS {text}\n");
    }
}
