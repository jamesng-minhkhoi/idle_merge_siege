using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace IMS.Tests.PlayMode
{
    public sealed class GreyUiPlayModeTests
    {
        private GameObject _bootGo;

        [TearDown]
        public void TearDown()
        {
            if (_bootGo != null)
            {
                Object.DestroyImmediate(_bootGo);
                _bootGo = null;
            }
            Boot.ClearOverrides();
        }

        private Boot SpawnBoot(IFileSystem fs, IClock clock)
        {
            if (_bootGo != null)
            {
                Object.DestroyImmediate(_bootGo);
            }
            Boot.SetNextOverrides(fs, clock, usePlayerPrefs: false);
            _bootGo = new GameObject("TestBoot");
            return _bootGo.AddComponent<Boot>();
        }

        private static void DragCellViaPointer(Boot boot, CellRef from, CellRef to, int pointerId = 1)
        {
            Camera cam = boot.WorldCamera;
            Vector2 pFrom = cam.WorldToScreenPoint(boot.Board.GetPlayerCellPosition(from));
            Vector2 pMid = Vector2.Lerp(pFrom, (Vector2)cam.WorldToScreenPoint(boot.Board.GetPlayerCellPosition(to)), 0.5f);
            Vector2 pTo = cam.WorldToScreenPoint(boot.Board.GetPlayerCellPosition(to));

            BoardInputController input = boot.Router.BoardInput;
            input.HandlePointerDown(pointerId, pFrom);
            input.HandlePointerMove(pointerId, pMid);
            input.HandlePointerMove(pointerId, pTo);
            input.HandlePointerUp(pointerId, pTo);
        }

        private static void TapCellViaPointer(Boot boot, CellRef cell, int pointerId = 2)
        {
            Camera cam = boot.WorldCamera;
            Vector2 p = cam.WorldToScreenPoint(boot.Board.GetPlayerCellPosition(cell));
            BoardInputController input = boot.Router.BoardInput;
            input.HandlePointerDown(pointerId, p);
            input.HandlePointerUp(pointerId, p);
        }

        // L1-L3 open with the targeting card, which holds the board until its OK button is pressed.
        private static void DismissTargetingCard(Boot boot)
        {
            GameSession session = boot.Session;
            int level = session.CurrentNode.Level;
            TargetingDemoCard card = boot.Router.TargetingDemo;
            Assert.IsTrue(card.IsVisible, "Targeting card expected on level " + level);
            Assert.AreEqual(level, card.Level);
            Assert.IsTrue(card.DismissButton.isActiveAndEnabled && card.DismissButton.interactable);
            card.DismissButton.onClick.Invoke();
            Assert.IsFalse(card.IsVisible);
            Assert.IsTrue(session.TutorialState[TargetingDemoCard.SeenKey(level)]);
        }

        [UnityTest]
        public IEnumerator Boot_FirstLaunch_OpensL1Directly()
        {
            var fs = new InMemoryFileSystem();
            var clock = new ManualClock(1000L);
            Boot boot = SpawnBoot(fs, clock);
            yield return null;

            Assert.IsTrue(boot.IsReady);
            Assert.IsTrue(PaintedLook.World3D);
            Assert.IsFalse(boot.Board.IsPainted);
            Assert.IsFalse(boot.Router.DraftHud.CreditsPillRect.gameObject.activeInHierarchy);
            Assert.IsTrue(boot.Router.DraftHud.UndoButton.gameObject.activeInHierarchy);
            Assert.AreEqual(GameState.Draft, boot.Session.State);
            Assert.IsNotNull(boot.Session.CurrentNode);
            Assert.AreEqual("L001", boot.Session.CurrentNode.Id);
            Assert.AreEqual(2, boot.Session.CurrentDraft.Squads.Count);
            Assert.IsTrue(boot.Guide.ShouldShowGhostHand(boot.Session));
        }

        [UnityTest]
        public IEnumerator Input_SecondFingerIgnored_And_FocusLossCancelsDrag()
        {
            var fs = new InMemoryFileSystem();
            var clock = new ManualClock(1000L);
            Boot boot = SpawnBoot(fs, clock);
            yield return null;
            DismissTargetingCard(boot);

            Camera cam = boot.WorldCamera;
            Vector2 pR0 = cam.WorldToScreenPoint(boot.Board.GetPlayerCellPosition(CellRef.Reserve(0)));
            Vector2 pR1 = cam.WorldToScreenPoint(boot.Board.GetPlayerCellPosition(CellRef.Reserve(1)));
            BoardInputController input = boot.Router.BoardInput;

            input.HandlePointerDown(10, pR0);
            input.HandlePointerMove(10, Vector2.Lerp(pR0, pR1, 0.5f));
            Assert.IsTrue(input.IsDragging);

            // Second finger must not interrupt or hijack pointer 10.
            input.HandlePointerDown(11, pR1);
            input.HandlePointerUp(11, pR1);
            Assert.IsTrue(input.IsDragging);
            Assert.AreEqual(10, input.ActivePointerId);

            // Losing focus cancels active drag cleanly.
            input.HandleApplicationFocus(false);
            Assert.IsFalse(input.IsDragging);
            Assert.AreEqual(BoardInputController.NoPointer, input.ActivePointerId);
            Assert.AreEqual(2, boot.Session.CurrentDraft.Squads.Count);
        }

        [UnityTest]
        public IEnumerator ScriptedPlayer_FinishesL1ToL10_ViaPointerPath()
        {
            var fs = new InMemoryFileSystem();
            var clock = new ManualClock(1_700_000_000L);
            Boot boot = SpawnBoot(fs, clock);
            yield return null;

            bool usedTapMove = false;

            for (int level = 1; level <= 10; level++)
            {
                string nodeId = "L" + level.ToString("D3");
                if (boot.Session.State == GameState.Map)
                {
                    Assert.IsTrue(boot.Session.OpenScout(nodeId).Success);
                    boot.Router.RefreshAll();
                }

                if (boot.Session.State == GameState.Scout)
                {
                    Assert.AreEqual(nodeId, boot.Session.CurrentNode.Id);
                    // Choose advantage / preferred pack on L8 (Grove beats Frost) and L10 (Rune preference).
                    if (level == 8)
                    {
                        boot.Router.GetScoutPackButton((int)Faction.Grove).onClick.Invoke();
                    }
                    else if (level == 10)
                    {
                        Faction pref = SeedDeriver.GetRunePreferredFaction(boot.Session.CurrentNode.Seed);
                        boot.Router.GetScoutPackButton((int)pref).onClick.Invoke();
                    }
                    boot.Router.ScoutStartButton.onClick.Invoke();
                }

                Assert.AreEqual(GameState.Draft, boot.Session.State, "Expected Draft on " + nodeId);
                if (level <= TargetingDemoCard.LastLevel) DismissTargetingCard(boot);
                else Assert.IsFalse(boot.Router.TargetingDemo.IsVisible, nodeId);

                int attempt = 0;
                while (attempt < 4)
                {
                    attempt++;
                    // Buy all offers, preferring merge matches.
                    int buySafety = 0;
                    while (boot.Session.CurrentDraft.Credits > 0 && !boot.Session.CurrentDraft.ShopClosed && buySafety++ < 12)
                    {
                        int matchIdx = GuideController.FindMatchingOfferIndex(boot.Session.CurrentDraft, boot.Session.CurrentNode.MaxTier);
                        int pick = matchIdx >= 0 ? matchIdx : 0;
                        boot.Router.GetOfferButton(pick).onClick.Invoke();
                    }

                    // Merge identical pairs via real pointer drag path.
                    int mergeSafety = 0;
                    while (mergeSafety++ < 12)
                    {
                        bool merged = false;
                        IReadOnlyList<DraftSquad> squads = boot.Session.CurrentDraft.Squads;
                        for (int i = 0; i < squads.Count && !merged; i++)
                        {
                            if (squads[i].Tier >= boot.Session.CurrentNode.MaxTier) continue;
                            for (int j = i + 1; j < squads.Count; j++)
                            {
                                if (squads[j].Tier == squads[i].Tier && squads[j].UnitId == squads[i].UnitId)
                                {
                                    DragCellViaPointer(boot, squads[j].Cell, squads[i].Cell);
                                    merged = true;
                                    break;
                                }
                            }
                        }
                        if (!merged) break;
                    }

                    // Ensure reserve squads are moved to open board cells (use tap-then-tap once for coverage).
                    int moveSafety = 0;
                    while (moveSafety++ < 8)
                    {
                        DraftSquad resSquad = null;
                        for (int i = 0; i < boot.Session.CurrentDraft.Squads.Count; i++)
                        {
                            if (boot.Session.CurrentDraft.Squads[i].Cell.Kind == CellKind.Reserve)
                            {
                                resSquad = boot.Session.CurrentDraft.Squads[i];
                                break;
                            }
                        }
                        if (resSquad == null) break;

                        CellRef? emptyBoard = null;
                        IReadOnlyList<int> open = boot.Session.CurrentDraft.OpenSlots;
                        for (int i = 0; i < open.Count; i++)
                        {
                            CellRef candidate = CellRef.Board(open[i]);
                            if (boot.Session.CurrentDraft.GetSquadAt(candidate) == null)
                            {
                                emptyBoard = candidate;
                                break;
                            }
                        }
                        if (!emptyBoard.HasValue) break;

                        if (!usedTapMove)
                        {
                            TapCellViaPointer(boot, resSquad.Cell);
                            TapCellViaPointer(boot, emptyBoard.Value);
                            usedTapMove = true;
                        }
                        else
                        {
                            DragCellViaPointer(boot, resSquad.Cell, emptyBoard.Value);
                        }
                    }

                    boot.Router.DraftBattleButton.onClick.Invoke();
                    Assert.AreEqual(GameState.Field, boot.Session.State, "Expected Field on " + nodeId);

                    boot.Router.ForceFinishCurrentBattleInstant();
                    Assert.AreEqual(GameState.Result, boot.Session.State, "Expected Result on " + nodeId);

                    if (boot.Session.Progress.GetBestStars(nodeId) >= 2)
                    {
                        break;
                    }

                    boot.Router.ResultRetryButton.onClick.Invoke();
                    if (level == 8)
                    {
                        boot.Router.GetScoutPackButton((int)Faction.Grove).onClick.Invoke();
                    }
                    else if (level == 10)
                    {
                        Faction pref = SeedDeriver.GetRunePreferredFaction(boot.Session.CurrentNode.Seed);
                        boot.Router.GetScoutPackButton((int)pref).onClick.Invoke();
                    }
                    boot.Router.ScoutStartButton.onClick.Invoke();
                }

                Assert.GreaterOrEqual(boot.Session.Progress.GetBestStars(nodeId), 2, "Failed to clear " + nodeId);
                if (level < 10)
                {
                    boot.Router.ResultNextButton.onClick.Invoke();
                    // Something new is shown one page at a time before the next fort opens.
                    int unlockPages = 0;
                    while (boot.Router.TopPage == UiPage.Unlock)
                    {
                        Assert.Less(unlockPages++, 6, "Unlock pages never end after " + nodeId);
                        boot.Router.UnlockWelcomeButton.onClick.Invoke();
                    }
                }
            }

            Assert.IsTrue(usedTapMove);
        }

        [UnityTest]
        public IEnumerator KillAndRestore_InEveryState_ResumesExactly()
        {
            var fs = new InMemoryFileSystem();
            var clock = new ManualClock(1_700_000_000L);

            // 1. Draft
            Boot boot = SpawnBoot(fs, clock);
            yield return null;
            Assert.AreEqual(GameState.Draft, boot.Session.State);
            boot.SaveNow();

            boot = SpawnBoot(fs, clock);
            yield return null;
            Assert.AreEqual(GameState.Draft, boot.Session.State);
            Assert.AreEqual("L001", boot.Session.CurrentNode.Id);

            // 2. Field mid-tick
            DismissTargetingCard(boot);
            DragCellViaPointer(boot, CellRef.Reserve(1), CellRef.Reserve(0));
            DragCellViaPointer(boot, CellRef.Reserve(0), CellRef.Board(1));
            boot.Router.DraftBattleButton.onClick.Invoke();
            Assert.AreEqual(GameState.Field, boot.Session.State);
            boot.Router.Playback.StepOne(boot.Session, true, boot.SaveNow, boot.Router.RefreshAll);
            int savedFieldTick = boot.Session.CurrentFieldTick;
            boot.SaveNow();

            boot = SpawnBoot(fs, clock);
            yield return null;
            Assert.AreEqual(GameState.Field, boot.Session.State);
            Assert.AreEqual(savedFieldTick, boot.Session.CurrentFieldTick);

            // 3. Siege
            boot.Session.AdvanceFromField();
            Assert.AreEqual(GameState.Siege, boot.Session.State);
            boot.Router.Playback.BeginFromSession(boot.Session);
            boot.Router.Playback.StepOne(boot.Session, true, boot.SaveNow, boot.Router.RefreshAll);
            int savedSiegeBeat = boot.Session.CurrentSiegeBeat;
            boot.SaveNow();

            boot = SpawnBoot(fs, clock);
            yield return null;
            Assert.AreEqual(GameState.Siege, boot.Session.State);
            Assert.AreEqual(savedSiegeBeat, boot.Session.CurrentSiegeBeat);

            // 4. Result (coins not paid twice!)
            boot.Session.AdvanceFromSiege();
            int coinsAfterFirst = boot.Session.Progress.Coins;
            boot.SaveNow();

            boot = SpawnBoot(fs, clock);
            yield return null;
            Assert.AreEqual(GameState.Result, boot.Session.State);
            Assert.AreEqual(coinsAfterFirst, boot.Session.Progress.Coins);

            // 5. Map
            boot.Router.ResultMapButton.onClick.Invoke();
            Assert.AreEqual(GameState.Map, boot.Session.State);
            boot.SaveNow();

            boot = SpawnBoot(fs, clock);
            yield return null;
            Assert.AreEqual(GameState.Map, boot.Session.State);
            Assert.AreEqual(coinsAfterFirst, boot.Session.Progress.Coins);

            // 6. Scout
            Assert.IsTrue(boot.Session.OpenScout("L002").Success);
            boot.SaveNow();

            boot = SpawnBoot(fs, clock);
            yield return null;
            Assert.AreEqual(GameState.Scout, boot.Session.State);
            Assert.AreEqual("L002", boot.Session.CurrentNode.Id);
        }

        [UnityTest]
        public IEnumerator TextService_HasEveryKeyUsedInCode_And_FiresLanguageChanged()
        {
            var text = new TextService("en");
            FieldInfo[] fields = typeof(TextKeys).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            Assert.Greater(fields.Length, 0);

            for (int i = 0; i < fields.Length; i++)
            {
                if (!fields[i].IsLiteral || fields[i].FieldType != typeof(string)) continue;
                string key = (string)fields[i].GetValue(null);
                Assert.IsTrue(text.HasKey(key), "Missing key in en.csv: " + key);
                Assert.IsFalse(string.IsNullOrEmpty(text.Get(key)), "Empty value in en.csv for key: " + key);
            }

            bool fired = false;
            text.LanguageChanged += _ => fired = true;
            Assert.IsTrue(text.SetLanguage("en"));
            Assert.IsTrue(fired);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RepeatedBattles_20Times_NoObjectGrowth()
        {
            var fs = new InMemoryFileSystem();
            var clock = new ManualClock(1_700_000_000L);
            Boot boot = SpawnBoot(fs, clock);
            yield return null;

            int countAfterWarmup = 0;
            for (int battle = 1; battle <= 20; battle++)
            {
                if (battle == 1)
                {
                    DismissTargetingCard(boot);
                    DragCellViaPointer(boot, CellRef.Reserve(1), CellRef.Reserve(0));
                    DragCellViaPointer(boot, CellRef.Reserve(0), CellRef.Board(1));
                }
                else
                {
                    boot.Router.ResultRetryButton.onClick.Invoke();
                    boot.Router.ScoutStartButton.onClick.Invoke();
                    DragCellViaPointer(boot, CellRef.Reserve(1), CellRef.Reserve(0));
                    DragCellViaPointer(boot, CellRef.Reserve(0), CellRef.Board(1));
                }

                boot.Router.DraftBattleButton.onClick.Invoke();
                boot.Router.ForceFinishCurrentBattleInstant();
                Assert.AreEqual(GameState.Result, boot.Session.State);

                int totalTransforms = boot.GetComponentsInChildren<Transform>(true).Length;
                if (battle == 2)
                {
                    countAfterWarmup = totalTransforms;
                }
                if (battle == 20)
                {
                    Assert.LessOrEqual(totalTransforms, countAfterWarmup, "Objects grew over 20 battles: warmup=" + countAfterWarmup + ", final=" + totalTransforms);
                }
            }
        }
    }
}
