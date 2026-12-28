using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MeuPequenoReino.Tests.PlayMode
{
    /// <summary>
    /// Focused regression coverage for PR #593 advisor review corrections:
    /// 1. Completed Observatory interaction bounds cover the full visible building (including upper tower)
    ///    without spilling outside the building or breaking unfinished plot markers.
    /// 2. Golden cursor restores immediately on the main menu after REINICIAR without requiring mouse movement.
    /// </summary>
    public sealed class Pr593RegressionTests
    {
        private bool loadedKingdom;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!loadedKingdom)
                yield break;

            loadedKingdom = false;
            var clean = SceneManager.CreateScene("Pr593RegressionCleanScene");
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != clean && sc.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(sc);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ConstructionReveal_KeepsReservedLotCenterFixedThroughoutGrowth()
        {
            GamePreferences.UseTestScope("MPR_C2C41_Reveal_");
            try
            {
                GamePreferences.SetReducedMotion(false);
                loadedKingdom = true;
                yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
                yield return null;
                yield return null;
                var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
                Assert.IsNotNull(app);
                yield return WaitForVillage(app);

                app.Session.TryCompleteInitialTutorialHouse();
                app.ShowVillage();
                yield return null;
                var forge = app.Village.buildings.Single(b => b.LotId == "g4-Forge");
                Assert.IsFalse(forge.Built);
                Assert.IsTrue(forge.plotArt.activeInHierarchy);
                var art = forge.completedArt.transform;
                Vector3 lotCenter = forge.transform.position;
                Vector3 authoredPosition = art.localPosition;
                Vector3 authoredScale = art.localScale;
                Vector3 localLotCenter = art.InverseTransformPoint(lotCenter);
                Assert.Greater(Vector3.Distance(art.position, lotCenter), 0.1f);

                Assert.IsTrue(app.Session.StartBuilding(forge.Index));
                for (int attempt = 0; attempt < 50 && !forge.Built; attempt++)
                    app.Session.ApplyCorrectAnswer();
                Assert.IsTrue(forge.Built);

                int animatedFrames = 0;
                var reveal = app.Village.Reveal(forge.Index);
                while (reveal.MoveNext())
                {
                    Assert.IsTrue(forge.completedArt.activeInHierarchy);
                    Assert.IsFalse(forge.plotArt.activeInHierarchy);
                    Assert.That(Vector3.Distance(art.TransformPoint(localLotCenter), lotCenter), Is.LessThan(0.0001f));
                    if ((art.localScale - authoredScale).sqrMagnitude > 0.001f)
                        animatedFrames++;
                    yield return reveal.Current;
                }
                Assert.Greater(animatedFrames, 0);
                Assert.AreEqual(authoredPosition, art.localPosition);
                Assert.AreEqual(authoredScale, art.localScale);

                // Restart/cancel must also restore the authored offset, even mid-animation.
                reveal = app.Village.Reveal(forge.Index);
                Assert.IsTrue(reveal.MoveNext());
                app.Village.ResetView();
                Assert.AreEqual(authoredPosition, art.localPosition);
                Assert.AreEqual(authoredScale, art.localScale);
                (reveal as System.IDisposable)?.Dispose();
            }
            finally
            {
                GamePreferences.ClearActiveScope();
                GamePreferences.UseTestScope(null);
            }
        }
        [UnityTest]
        public IEnumerator CompletedObservatory_ClickAreaCoversFullBuildingIncludingUpperTowerAndExcludesOutside()
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app, "GameApplication must exist.");
            yield return WaitForVillage(app);
            Assert.IsNotNull(app.Village, "VillageWorld must exist.");

            app.ShowVillage();
            yield return null;

            var observatory = app.Village.buildings.FirstOrDefault(b => b.definition != null && b.definition.opensObservatory);
            Assert.IsNotNull(observatory, "Observatory VillageBuilding must exist.");

            // Record unfinished marker size before completion
            var signRect = (RectTransform)observatory.button.transform;
            Vector2 unfinishedSize = signRect.sizeDelta;
            Assert.IsFalse(observatory.Built, "Observatory starts unbuilt in a fresh session.");
            Assert.IsTrue(observatory.plotIcon.enabled, "Unfinished Observatory displays silhouette plot marker.");

            // Complete the Observatory (and prerequisites) via official GameSession progression and refresh village
            CompleteAllBuildings(app);
            app.ShowVillage();
            yield return null;

            Assert.IsTrue(observatory.Built, "Observatory must be built.");
            Assert.IsTrue(observatory.button.gameObject.activeInHierarchy && observatory.button.interactable,
                "Completed Observatory button must remain active and interactable.");
            Assert.IsFalse(observatory.plotIcon.enabled, "Completed Observatory must not show a visible marker.");
            Assert.IsTrue(observatory.TryGetCompletedVisualBounds(out Bounds visualBounds),
                "Completed Observatory must expose valid visual sprite bounds.");

            // Verify enlarged hitbox covers vertical height of the tower (significantly larger than the ground lot marker)
            Assert.Greater(signRect.sizeDelta.y, unfinishedSize.y * 1.8f,
                "Completed Observatory hitbox height must expand beyond the small lot marker to cover the upper tower.");

            // Focus camera on Observatory center and validate real UI GraphicRaycaster hits across 6 building points
            var mapCamera = app.Village.cameraDrag.mapCamera;
            app.Village.cameraDrag.SetView(visualBounds.center, 5.5f);
            Canvas.ForceUpdateCanvases();
            yield return null;

            Vector3[] insidePoints =
            {
                // Upper tower (near dome top)
                new Vector3(visualBounds.center.x, Mathf.Lerp(visualBounds.min.y, visualBounds.max.y, 0.88f), 0f),
                // Middle of the tower
                new Vector3(visualBounds.center.x, visualBounds.center.y, 0f),
                // Lower building
                new Vector3(visualBounds.center.x, Mathf.Lerp(visualBounds.min.y, visualBounds.max.y, 0.22f), 0f),
                // Entrance
                new Vector3(visualBounds.center.x, Mathf.Lerp(visualBounds.min.y, visualBounds.max.y, 0.12f), 0f),
                // Left visible building region
                new Vector3(Mathf.Lerp(visualBounds.min.x, visualBounds.max.x, 0.18f), visualBounds.center.y, 0f),
                // Right visible building region
                new Vector3(Mathf.Lerp(visualBounds.min.x, visualBounds.max.x, 0.82f), visualBounds.center.y, 0f)
            };

            string[] insideLabels = { "Upper tower", "Middle", "Lower", "Entrance", "Left flank", "Right flank" };
            for (int i = 0; i < insidePoints.Length; i++)
            {
                bool hit = RaycastHitsObject(mapCamera.WorldToScreenPoint(insidePoints[i]), observatory.button.gameObject);
                Assert.IsTrue(hit, $"Completed Observatory raycast must hit at '{insideLabels[i]}' ({insidePoints[i]}).");
            }

            // Verify nearby locations OUTSIDE the Observatory bounds do NOT get intercepted
            Vector3[] outsidePoints =
            {
                new Vector3(visualBounds.center.x, visualBounds.max.y + 0.45f, 0f),
                new Vector3(visualBounds.center.x, visualBounds.min.y - 0.45f, 0f),
                new Vector3(visualBounds.min.x - 0.45f, visualBounds.center.y, 0f),
                new Vector3(visualBounds.max.x + 0.45f, visualBounds.center.y, 0f)
            };
            string[] outsideLabels = { "Above tower", "Below base", "Outside left", "Outside right" };
            for (int i = 0; i < outsidePoints.Length; i++)
            {
                bool hit = RaycastHitsObject(mapCamera.WorldToScreenPoint(outsidePoints[i]), observatory.button.gameObject);
                Assert.IsFalse(hit, $"Observatory hitbox must NOT intercept clicks '{outsideLabels[i]}' ({outsidePoints[i]}).");
            }

            // Actually click the upper tower via PointerClick and confirm Observatory screen opens!
            Vector3 upperTowerScreen = mapCamera.WorldToScreenPoint(insidePoints[0]);
            var clickData = new PointerEventData(EventSystem.current)
            {
                position = upperTowerScreen,
                button = PointerEventData.InputButton.Left
            };
            ExecuteEvents.Execute(observatory.button.gameObject, clickData, ExecuteEvents.pointerClickHandler);
            yield return null;

            Assert.AreEqual(GameScreen.Observatory, app.Session.Screen,
                "Clicking the upper Observatory tower must open the Observatory view.");

            // Return to completed village and verify Observatory remains clickable again
            app.ShowVillage();
            yield return null;
            Assert.IsTrue(RaycastHitsObject(mapCamera.WorldToScreenPoint(insidePoints[0]), observatory.button.gameObject),
                "Upper Observatory tower must remain clickable after returning to the completed village.");

            // Restart into a fresh session and confirm unfinished lot marker size is cleanly restored
            app.Restart();
            app.ShowVillage();
            yield return null;
            Assert.IsFalse(observatory.Built);
            Assert.LessOrEqual(Vector2.Distance(signRect.sizeDelta, unfinishedSize), 0.01f,
                "Resetting session must restore the compact unfinished lot marker size.");
        }

        [UnityTest]
        public IEnumerator GoldenCursor_RestoresImmediatelyAfterReiniciarWithoutMouseMovement()
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app);
            if (app.ui != null && app.ui.menu != null)
                app.ui.menu.ReadFocused = () => true;
            if (app.ui != null && app.ui.village != null && app.ui.village.cursorController != null)
                app.ui.village.cursorController.ReadFocused = () => true;
            yield return null;
            yield return null;
            yield return WaitForVillage(app);
            var menu = app.ui.menu;
            var villageHud = app.ui.village;
            Assert.IsNotNull(menu);
            Assert.IsNotNull(villageHud);
            Assert.IsNotNull(menu.ArrowCursor, "MenuView must have golden arrowCursor assigned.");
            Assert.IsNotNull(villageHud.cursorController, "VillageHUD must have VillageCursorController assigned.");

            // 1. Initial menu entry owns golden arrow cursor
            Assert.IsTrue(menu.gameObject.activeInHierarchy);
            Assert.AreSame(menu, VillageCursorController.ActiveCursorOwner, "Menu must own cursor on initial entry.");
            Assert.AreSame(menu.ArrowCursor, VillageCursorController.CurrentCursorTexture, "Menu must show golden arrow cursor initially.");

            // 2. Complete entire kingdom -> FinalVillage screen (with REINICIAR button visible)
            CompleteAllBuildings(app);
            app.ShowVillage();
            yield return null;

            Assert.AreEqual(GameScreen.FinalVillage, app.Session.Screen);
            Assert.IsTrue(villageHud.gameObject.activeInHierarchy);
            Assert.AreSame(villageHud.cursorController, VillageCursorController.ActiveCursorOwner,
                "VillageCursorController must own cursor while in FinalVillage.");
            Assert.AreSame(villageHud.cursorController.ArrowCursor, VillageCursorController.CurrentCursorTexture,
                "Village must display golden arrow cursor.");

            // 3. Trigger REINICIAR (app.Restart) with ZERO mouse movement!
            app.Restart();
            // Check IMMEDIATELY on the same frame (before any LateUpdate or mouse movement!)
            Assert.IsTrue(menu.gameObject.activeInHierarchy, "Menu must be active after REINICIAR.");
            Assert.IsFalse(villageHud.gameObject.activeInHierarchy, "VillageHUD must be inactive after REINICIAR.");
            Assert.AreSame(menu, VillageCursorController.ActiveCursorOwner,
                "MenuView must immediately own the golden cursor after REINICIAR (not cleared by outgoing Village OnDisable).");
            Assert.AreSame(menu.ArrowCursor, VillageCursorController.CurrentCursorTexture,
                "Golden arrow cursor must be restored immediately after REINICIAR without mouse movement.");

            // Confirm it remains intact across subsequent frames with stationary mouse
            yield return null;
            yield return null;
            Assert.AreSame(menu, VillageCursorController.ActiveCursorOwner);
            Assert.AreSame(menu.ArrowCursor, VillageCursorController.CurrentCursorTexture,
                "Golden cursor must persist across frames on the menu without requiring hover.");
        }

        private static IEnumerator WaitForVillage(GameApplication app, float timeoutSeconds = 8f)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (app != null && app.Village == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
        }

        private static void CompleteAllBuildings(GameApplication app)
        {
            int guard = 0;
            while (!app.Session.Complete && guard++ < 20)
            {
                for (int i = 0; i < app.definition.buildings.Length; i++)
                {
                    if (app.Session.IsBuilt(i) || !app.Session.IsUnlocked(i))
                        continue;
                    Assert.IsTrue(app.Session.StartBuilding(i));
                    int safety = 0;
                    while (!app.Session.IsBuilt(i) && safety++ < 50)
                        app.Session.ApplyCorrectAnswer();
                }
            }
            Assert.IsTrue(app.Session.Complete, "All buildings should be completed.");
        }

        private static bool RaycastHitsObject(Vector3 screenPos, GameObject expectedTarget)
        {
            var events = EventSystem.current;
            if (events == null)
                return false;
            var data = new PointerEventData(events) { position = screenPos };
            var hits = new List<RaycastResult>();
            events.RaycastAll(data, hits);
            for (int i = 0; i < hits.Count; i++)
            {
                if (hits[i].gameObject == expectedTarget || hits[i].gameObject.transform.IsChildOf(expectedTarget.transform))
                    return true;
            }
            return false;
        }
    }
}
