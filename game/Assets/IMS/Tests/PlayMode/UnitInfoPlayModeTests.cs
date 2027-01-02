using System.Collections;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace IMS.Tests.PlayMode
{
    /// <summary>The troop card, driven by a finger on a virtual touch screen. Run apply_unit_info_strings.py first.</summary>
    public class UnitInfoPlayModeTests : TouchPlayer
    {
        [UnityTest]
        public IEnumerator Shop_RerollUnderAHold_ReleaseDoesNotBuy()
        {
            yield return OpenDraft(11);
            Vector2 at = At(Router.DraftHud.GetOfferButton(0).Button);
            int credits = Session.CurrentDraft.Credits;
            int squads = Session.CurrentDraft.Squads.Count;
            var offers = new List<string>(Session.CurrentDraft.Offers);

            _touches++;
            Send(TouchPhase.Began, at, Vector2.zero);
            yield return LongPress();
            Router.DraftHud.Reroll();
            yield return null;
            Assume.That(string.Join(",", Session.CurrentDraft.Offers), Is.Not.EqualTo(string.Join(",", offers)), "no reroll on this shop");
            Assert.IsFalse(Card.IsOpen);
            Send(TouchPhase.Ended, at, Vector2.zero);
            yield return Wait(0.2f);
            Assert.AreEqual(credits, Session.CurrentDraft.Credits);
            Assert.AreEqual(squads, Session.CurrentDraft.Squads.Count);
        }

        [UnityTest]
        public IEnumerator Shop_SecondFingerAndFocusLoss_NeverBuy()
        {
            yield return OpenDraft(11);
            Button offer = Router.DraftHud.GetOfferButton(0).Button;
            Vector2 first = At(offer);
            Vector2 second = At(Router.DraftHud.GetOfferButton(1).Button);
            int credits = Session.CurrentDraft.Credits;

            int a = ++_touches;
            Send(TouchPhase.Began, first, Vector2.zero);
            yield return LongPress();
            int b = ++_touches;
            Send(TouchPhase.Began, second, Vector2.zero);
            yield return null;
            Send(TouchPhase.Ended, second, Vector2.zero);
            yield return null;
            _touches = a;
            Send(TouchPhase.Ended, first, Vector2.zero);
            yield return Wait(0.2f);
            _touches = b;
            Assert.AreEqual(credits, Session.CurrentDraft.Credits, "second finger");

            _touches++;
            Send(TouchPhase.Began, first, Vector2.zero);
            yield return LongPress();
            offer.gameObject.SendMessage("OnApplicationFocus", false);
            Assert.IsFalse(Card.IsOpen);
            Send(TouchPhase.Ended, first, Vector2.zero);
            yield return Wait(0.2f);
            Assert.AreEqual(credits, Session.CurrentDraft.Credits, "focus lost");
        }

        [UnityTest]
        public IEnumerator Shop_HintShowsOnce_AndPinnedCardLeavesShopClear()
        {
            yield return OpenDraft(11);
            string hint = Boot.Instance.Localization.T("info.hint");
            Text tip = Router.DraftHud.TipStripRect.GetComponentInChildren<Text>(true);
            Assert.AreEqual(hint, tip.text);

            yield return Tap(At(Router.DraftHud.GetOfferInfoButton(0)));
            var card = new Vector3[4];
            var offer = new Vector3[4];
            Card.CardRect.GetWorldCorners(card);
            ((RectTransform)Router.DraftHud.GetOfferButton(0).transform).GetWorldCorners(offer);
            Assert.Greater(card[0].y, offer[1].y, "the card stays above the shop");
            Router.HandleBackButton();
            Router.Refresh();
            yield return null;
            Assert.AreNotEqual(hint, tip.text, "the hint is read once");
        }

        [UnityTest]
        public IEnumerator Card_ShowsTheExactRuleLine()
        {
            yield return OpenScout(11);
            Localization loc = Boot.Instance.Localization;
            Vector2 finger = new Vector2(Size.x * 0.5f, Size.y * 0.5f);

            Card.Pin(UnitInfo.Unit("F01"), finger);
            AssertDetail(loc.T("info.detail.F01"));
            StringAssert.Contains("+2", Card.DetailText.text);

            // F04 fills up to its rank + 1.
            for (int tier = 1; tier <= 3; tier++)
            {
                Card.Pin(UnitInfo.Unit("F04", tier), finger);
                AssertDetail(loc.T("info.detail.F04", loc.FormatNumber(tier + 1)));
                StringAssert.Contains(loc.FormatNumber(tier + 1), Card.DetailText.text);
            }

            Card.Pin(UnitInfo.PackOf(Faction.Frost), finger);
            int unlock = UnlockRules.GetPackUnlockLevel(Faction.Frost);
            AssertDetail(loc.T("scout.locked", loc.FormatNumber(unlock)));
            StringAssert.Contains(loc.FormatNumber(unlock), Card.DetailText.text);
        }

        private static void AssertDetail(string expected)
        {
            Assert.IsTrue(Card.DetailText.isActiveAndEnabled);
            Assert.IsNotEmpty(expected);
            Assert.AreEqual(expected, Card.DetailText.text);
        }

        [UnityTest]
        public IEnumerator InfoMark_IsReadableOnItsOwnPlate()
        {
            yield return OpenDraft(11);
            Button info = Router.DraftHud.GetOfferInfoButton(0);
            var plate = (Image)info.targetGraphic;

            // Drawn smaller than it is pressed: the root keeps its square and the shop's padding.
            var root = (RectTransform)info.transform;
            var press = info.GetComponent<Image>();
            Assert.AreEqual(new Vector2(22f, 22f), root.rect.size);
            Assert.AreEqual(Vector3.one, root.localScale);
            Assert.AreEqual(new Vector4(-12f, -11f, -4f, -11f), press.raycastPadding);
            Assert.IsTrue(press.raycastTarget);
            Assert.AreEqual(0f, press.color.a);
            Assert.AreNotSame(press, plate);
            Assert.IsFalse(plate.raycastTarget);
            Assert.AreEqual(0.85f, plate.rectTransform.localScale.x, 0.001f);
            Assert.AreEqual(0.85f, plate.rectTransform.localScale.y, 0.001f);

            Sprite sprite = plate.sprite;
            Assert.AreEqual("pill_dark_info", sprite.name);
            // The fill, read from the middle of the drawn plate.
            RenderTexture target = RenderTexture.GetTemporary(sprite.texture.width, sprite.texture.height);
            Graphics.Blit(sprite.texture, target);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            var copy = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(target.width / 2, target.height / 2, 1, 1), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(target);
            float ink = Luminance(info.GetComponentInChildren<Text>().color), back = Luminance(copy.GetPixel(0, 0) * plate.color);
            Object.Destroy(copy);
            Assert.GreaterOrEqual((Mathf.Max(ink, back) + 0.05f) / (Mathf.Min(ink, back) + 0.05f), 4.5f);
        }

        private static float Luminance(Color c)
        {
            Color l = c.linear;
            return 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b;
        }

        [UnityTest]
        public IEnumerator Shop_HintStartsOnFort5_NotInTheGuidedForts()
        {
            string hint = Boot.Instance.Localization.T("info.hint");
            yield return OpenDraft(3);
            Assert.AreNotEqual(hint, Router.DraftHud.TipStripRect.GetComponentInChildren<Text>(true).text, "fort 3 keeps its lesson");
            Session.ReturnToMap();
            yield return OpenDraft(5);
            Assert.AreEqual(hint, Router.DraftHud.TipStripRect.GetComponentInChildren<Text>(true).text, "first eligible shop");
        }

        [UnityTest]
        public IEnumerator Scout_PinnedCardLeavesPacksAndMarchClear()
        {
            yield return OpenScout(11);
            yield return Tap(At(Router.ScoutScreen.GetPackInfoButton(0)));
            var card = new Vector3[4];
            var pack = new Vector3[4];
            Card.CardRect.GetWorldCorners(card);
            ((RectTransform)Router.ScoutScreen.EmberPackButton.transform).GetWorldCorners(pack);
            Assert.Greater(card[0].y, pack[1].y);
        }

        [UnityTest]
        public IEnumerator Board_DragBeforeTheHold_NeverOpensTheCard()
        {
            yield return OpenDraft(11);
            if (Session.CurrentDraft.Squads.Count == 0) yield return Tap(At(Router.DraftHud.GetOfferButton(0).Button));
            DraftSquad squad = Session.CurrentDraft.Squads[0];
            Vector2 from = Boot.Instance.WorldCamera.WorldToScreenPoint(Boot.Instance.Board.GetPlayerCellPosition(squad.Cell));
            Vector2 to = from + new Vector2(0f, -80f);

            _touches++;
            Send(TouchPhase.Began, from, Vector2.zero);
            yield return null;
            Send(TouchPhase.Moved, to, to - from);
            yield return LongPress();
            Assert.IsTrue(Router.BoardInput.IsDragging);
            Assert.IsFalse(Card.IsOpen);
            Send(TouchPhase.Ended, to, Vector2.zero);
            yield return null;
            yield return null;
            Assert.IsFalse(Card.IsOpen);
        }

        [UnityTest]
        public IEnumerator Scout_HeldPack_KeepsTheSelection()
        {
            yield return OpenScout(11);
            var before = new List<Faction>(Session.SelectedPacks);
            yield return Hold(At(Router.ScoutScreen.GrovePackButton.Button), () => Assert.AreEqual(Faction.Grove, Card.Shown.Pack));
            CollectionAssert.AreEqual(before, Session.SelectedPacks);
        }

        private static GameRouter Router { get { return Boot.Instance.Router; } }
        private static UnitInfoCard Card { get { return Router.UnitInfoView; } }
        private static GameSession Session { get { return Boot.Instance.Session; } }

        [UnityTest]
        public IEnumerator Shop_HoldReads_TapOnINeverBuys_TapOnCardBuysOne()
        {
            yield return OpenDraft(11);
            Button offer = Router.DraftHud.GetOfferButton(0).Button;
            int squads = Session.CurrentDraft.Squads.Count;
            int credits = Session.CurrentDraft.Credits;

            yield return Hold(At(offer), () =>
            {
                Assert.IsTrue(Card.IsOpen, "hold shows the card");
                Assert.IsFalse(Card.IsPinned);
            });
            Assert.IsFalse(Card.IsOpen, "release closes it");
            Assert.AreEqual(credits, Session.CurrentDraft.Credits, "a held card is not bought");

            yield return Tap(At(Router.DraftHud.GetOfferInfoButton(0)));
            Assert.IsTrue(Card.IsPinned);
            yield return Tap(new Vector2(10f, 20f));
            Assert.IsFalse(Card.IsOpen, "an outside tap closes");
            Assert.AreEqual(credits, Session.CurrentDraft.Credits);
            Assert.AreEqual(squads, Session.CurrentDraft.Squads.Count);

            yield return Tap(At(offer));
            Assert.AreEqual(credits - 1, Session.CurrentDraft.Credits, "a plain tap still buys exactly one");
        }

        [UnityTest]
        public IEnumerator Shop_OfferReplacedUnderAHold_ReleaseDoesNotBuy()
        {
            yield return OpenDraft(11);
            Button offer = Router.DraftHud.GetOfferButton(0).Button;
            Vector2 at = At(offer);
            yield return Tap(At(Router.DraftHud.GetOfferButton(1).Button));
            int credits = Session.CurrentDraft.Credits;

            _touches++;
            Send(TouchPhase.Began, at, Vector2.zero);
            yield return LongPress();
            Router.DraftHud.UndoRecruit();
            yield return null;
            Assert.IsFalse(Card.IsOpen, "undo drops the old look");
            Send(TouchPhase.Ended, at, Vector2.zero);
            yield return Wait(0.2f);
            Assert.AreEqual(credits + 1, Session.CurrentDraft.Credits, "only the undo happened");
        }

        [UnityTest]
        public IEnumerator Board_HoldShowsRankAndHealth_AndNeverMerges()
        {
            yield return OpenDraft(11);
            if (Session.CurrentDraft.Squads.Count == 0) yield return Tap(At(Router.DraftHud.GetOfferButton(0).Button));
            DraftSquad squad = Session.CurrentDraft.Squads[0];
            UnitDef unit = Session.Catalog.GetUnit(squad.UnitId);
            Vector3 world = Boot.Instance.Board.GetPlayerCellPosition(squad.Cell);
            Vector2 at = Boot.Instance.WorldCamera.WorldToScreenPoint(world);
            CellRef cell = squad.Cell;

            yield return Hold(at, () =>
            {
                Assert.IsTrue(Card.IsOpen);
                Assert.AreEqual(squad.UnitId, Card.Shown.UnitId);
                Assert.AreEqual(squad.Tier, Card.Shown.Tier);
                Assert.AreEqual(FixedMath.SquadHp(unit, Session.Catalog.GetTier(squad.Tier)), Card.Shown.MaxHp);
            });
            Assert.IsFalse(Card.IsOpen);
            Assert.IsNull(Router.BoardInput.SelectedCell, "a held troop is not selected");
            Assert.AreEqual(cell, Session.CurrentDraft.Squads[0].Cell);
        }

        [UnityTest]
        public IEnumerator Scout_LockedPackReads_NeverSelects_AndFortIsNotTroopMatchup()
        {
            yield return OpenScout(11);
            var before = new List<Faction>(Session.SelectedPacks);

            yield return Tap(At(Router.ScoutScreen.GetPackInfoButton(2)));
            Assert.IsTrue(Card.IsPinned, "a locked pack can be read");
            Assert.AreEqual(Faction.Frost, Card.Shown.Pack);
            Router.HandleBackButton();
            CollectionAssert.AreEqual(before, Session.SelectedPacks);

            yield return Hold(At(Router.ScoutScreen.FrostPackButton.Button), () => Assert.IsTrue(Card.IsOpen));
            CollectionAssert.AreEqual(before, Session.SelectedPacks);

            // Ice Knight is Frost: its own card names Ember (x1.25) and Grove (x0.80), whatever the fort prefers.
            NodeDef node = Session.CurrentNode;
            for (int i = 0; i < node.Enemies.Count; i++)
            {
                if (node.Enemies[i].UnitId != "F01") continue;
                yield return Tap(At(Router.ScoutScreen.GetEnemyButton(node.Enemies[i].Slot)));
                Assert.IsTrue(Card.IsPinned);
                StringAssert.Contains(Boot.Instance.Localization.T("faction.Ember"), Card.StrongText.text);
                StringAssert.Contains(Boot.Instance.Localization.T("faction.Grove"), Card.WeakText.text);
                Router.HandleBackButton();
            }
            if (node.Fort == FortRule.RUNE || node.Fort == FortRule.CRYSTAL)
                Assert.AreEqual(Boot.Instance.Localization.T("info.fort_prefers"), Router.ScoutScreen.FortPreferenceLabel.text);
            Assert.AreEqual(1000, Session.Catalog.Affinity.GetPermille(Faction.Frost, Faction.Frost));
            Assert.AreEqual(1250, Session.Catalog.Affinity.GetPermille(Faction.Ember, Faction.Grove));
            Assert.AreEqual(1250, Session.Catalog.Affinity.GetPermille(Faction.Grove, Faction.Frost));
        }

        // --- helpers ------------------------------------------------------------------------------------------------

        private IEnumerator Hold(Vector2 at, System.Action whileHeld)
        {
            _touches++;
            Send(TouchPhase.Began, at, Vector2.zero);
            yield return LongPress();
            AssertCardOnScreen();
            whileHeld();
            Send(TouchPhase.Ended, at, Vector2.zero);
            yield return null;
            yield return null;
        }

        // Past the hold time on both clocks: the board counts game time, interface holds count unscaled time.
        private static IEnumerator LongPress()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Wait(0.6f);
        }

        private void AssertCardOnScreen()
        {
            if (!Card.IsOpen) return;
            var corners = new Vector3[4];
            Card.CardRect.GetWorldCorners(corners);
            Camera cam = Card.CardRect.GetComponentInParent<Canvas>().worldCamera;
            foreach (Vector3 corner in corners)
            {
                Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, corner);
                Assert.That(p.x, Is.InRange(-1f, Size.x + 1f), "card leaves the screen sideways");
                Assert.That(p.y, Is.InRange(-1f, Size.y + 1f), "card leaves the screen");
            }
        }

        private static Vector2 At(Button b)
        {
            Assert.IsTrue(CanTouch(b, out Vector2 at), "covered: " + b.name);
            return at;
        }

        private static IEnumerator OpenScout(int level)
        {
            // Every earlier fort cleared.
            foreach (NodeDef n in Session.Catalog.Nodes)
                if (n.Level < level) Session.Progress.BestStars[n.Id] = 3;
            Session.ReturnToMap();
            Assert.IsTrue(Session.OpenScout("L" + level.ToString("000")).Success);
            Router.Refresh();
            yield return null;
            yield return null;
        }

        private static IEnumerator OpenDraft(int level)
        {
            yield return OpenScout(level);
            Assert.IsTrue(Session.EnterDraft().Success);
            Router.Refresh();
            yield return null;
            yield return null;
        }
    }

    /// <summary>The same flows on a 320-wide phone.</summary>
    public sealed class UnitInfoNarrowPlayModeTests : UnitInfoPlayModeTests
    {
        protected override Vector2Int Size { get { return new Vector2Int(320, 690); } }
    }
}
