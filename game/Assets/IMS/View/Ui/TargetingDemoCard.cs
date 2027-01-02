using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// The three ranged-targeting rules, one light paper card at a time, first shown when a ranged troop really stands on
    /// the board. It covers only its own patch of the fort: merging, buying and Fight all keep working under it.
    /// The save keys are those of the earlier L1–L3 cards, so whoever confirmed a rule there never reads it again.
    /// </summary>
    public sealed class TargetingDemoCard
    {
        public const int RuleCount = 3;
        public const int FirstLevel = 6;
        public const int LastLevel = 13;
        public const float Height = 140f;
        private const string SeenPrefix = "ftue.targeting.l";

        private readonly RectTransform _root;
        private readonly RectTransform _diagram;
        private readonly Text _badge;
        private readonly Text _text;
        private readonly Text _label;
        private readonly UiKit _kit;
        private int _rule;

        public RectTransform Root { get { return _root; } }
        public Button DismissButton { get; }
        public bool IsVisible { get { return _root.gameObject.activeSelf; } }
        public int Rule { get { return _rule; } }

        public static string SeenKey(int rule) { return SeenPrefix + rule; }

        /// <summary>The rule to teach in this draft now, or 0.</summary>
        public static int NextRule(GameSession session)
        {
            if (session == null || session.State != GameState.Draft || session.CurrentDraft == null) return 0;
            NodeDef node = session.CurrentNode;
            if (node == null || node.Level < FirstLevel || node.Level > LastLevel || !FtueGuide.Teaches(session, node)) return 0;

            bool ranged = false;
            foreach (DraftSquad s in session.CurrentDraft.Squads)
                ranged |= s.Cell.Kind == CellKind.Board && FtueGuide.IsRanged(session.Catalog, s.UnitId);
            if (!ranged) return 0;

            for (int rule = 1; rule <= RuleCount; rule++)
                if (!FtueGuide.Seen(session, SeenKey(rule))) return rule;
            return 0;
        }

        public TargetingDemoCard(UiKit kit, RectTransform parent, System.Action dismiss)
        {
            _kit = kit;
            _root = UiKit.Rect("TargetingDemo", parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 1f);
            _root.sizeDelta = new Vector2(312f, Height);
            var bg = _root.gameObject.AddComponent<Image>();
            SiegePlate.Apply(bg, SiegePlate.TipPlate);
            FtueOverlay.Brass(_root.gameObject);

            RectTransform badge = UiKit.Rect("Badge", _root);
            UiKit.Place(badge, 10f, 10f, 26f, 22f);
            SiegePlate.Apply(badge.gameObject.AddComponent<Image>(), SiegePlate.BadgePlate);
            RectTransform badgeText = UiKit.Rect("Number", badge);
            UiKit.Stretch(badgeText);
            _badge = kit.LabelIn(badgeText, null, 12f, title: true, colour: SiegePlate.Cream, align: TextAnchor.MiddleCenter, wrap: false, minSize: 9);

            RectTransform text = UiKit.Rect("Text", _root);
            UiKit.Place(text, 42f, 6f, 260f, 46f);
            _text = kit.LabelIn(text, null, 14f, title: true, colour: PaintedUi.InkDark, align: TextAnchor.MiddleLeft, wrap: true, minSize: 10);

            _diagram = UiKit.Rect("Diagram", _root);
            UiKit.Place(_diagram, 10f, 58f, 96f, 72f);
            var box = _diagram.gameObject.AddComponent<Image>();
            box.sprite = SiegePlate.Tile;
            box.type = Image.Type.Sliced;
            box.pixelsPerUnitMultiplier = 2f;
            box.raycastTarget = false;

            RectTransform label = UiKit.Rect("Label", _root);
            UiKit.Place(label, 112f, 58f, 86f, 72f);
            _label = kit.LabelIn(label, null, 12f, title: false, colour: PaintedUi.InkDark, align: TextAnchor.MiddleLeft, wrap: true, minSize: 9);

            UiButton ok = kit.Tag(_root, "tutorial.target_ok", 200f, 82f, 102f, 44f, dismiss, 13f);
            SiegePlate.Action(ok);
            DismissButton = ok.Button;
            _root.gameObject.SetActive(false);
        }

        /// <param name="top">Distance from the top of the safe area.</param>
        public void Show(int rule, float top)
        {
            _root.anchoredPosition = new Vector2(0f, -top);
            if (_rule != rule)
            {
                _rule = rule;
                _badge.text = rule.ToString();
                _kit.SetKey(_text, "ftue.rule" + rule);
                _kit.SetKey(_label, rule == 1 ? "ftue.near" : rule == 2 ? "ftue.lane" : "ftue.held");
                BuildDiagram(rule);
            }
            _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
        }

        // Enemies above, the Fire Mage below; the brass frame marks whom the mage picks.
        private void BuildDiagram(int rule)
        {
            for (int i = _diagram.childCount - 1; i >= 0; i--)
            {
                GameObject child = _diagram.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }

            if (rule == 1)
            {
                Portrait("G01", 48f, 22f, true);
                Portrait("G02", 78f, 12f, false);
            }
            else if (rule == 2)
            {
                Portrait("G01", 48f, 16f, true);
                Portrait("G02", 18f, 16f, false);
            }
            else
            {
                Portrait("G01", 20f, 14f, true);
                Portrait("G02", 52f, 34f, false);
            }
            Portrait("E03", 48f, 55f, false);
        }

        private void Portrait(string unitId, float x, float y, bool chosen)
        {
            RectTransform rt = UiKit.Rect(unitId, _diagram);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(28f, 28f);
            rt.anchoredPosition = new Vector2(x, -y);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Ui3d.UnitPortrait(unitId);
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (chosen) FtueOverlay.Brass(rt.gameObject);
        }
    }
}
