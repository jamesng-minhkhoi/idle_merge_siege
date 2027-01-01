using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Targeting trial (test build only): a small schematic card shown once on each of L1-L3. It is drawn from
    /// plain rectangles and adds no battle units. Acknowledging it unlocks the next action guide.
    /// </summary>
    public sealed class TargetingDemoCard
    {
        public const int LastLevel = 3;
        private const string SeenPrefix = "ftue.targeting.l";
        private const float ArrowSeconds = 0.6f;

        private static readonly Color32 Panel = new Color32(0x1C, 0x22, 0x1C, 0xF0);
        private static readonly Color32 Enemy = new Color32(0xB4, 0x55, 0x45, 0xFF);
        private static readonly Color32 EnemyDim = new Color32(0x6E, 0x48, 0x42, 0xFF);
        private static readonly Color32 Ally = new Color32(0x58, 0x9A, 0x62, 0xFF);

        private readonly RectTransform _root;
        private readonly RectTransform _diagram;
        private readonly Text _text;
        private RectTransform _arrow;
        private float _arrowLength;
        private float _clock;
        private int _level;

        public RectTransform Root { get { return _root; } }
        public Button DismissButton { get; }
        public bool IsVisible { get { return _root.gameObject.activeSelf; } }
        public int Level { get { return _level; } }

        public static string SeenKey(int level) { return SeenPrefix + level; }

        public static bool ShouldShow(GameSession session)
        {
            if (session == null || session.State != GameState.Draft || session.CurrentNode == null) return false;
            int level = session.CurrentNode.Level;
            bool seen;
            return level >= 1 && level <= LastLevel
                && !(session.TutorialState.TryGetValue(SeenKey(level), out seen) && seen);
        }

        public TargetingDemoCard(UiKit kit, RectTransform parent, System.Action dismiss)
        {
            _root = UiKit.Rect("TargetingDemo", parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 1f);
            _root.anchoredPosition = new Vector2(0f, -64f);
            _root.sizeDelta = new Vector2(336f, 112f);
            var bg = _root.gameObject.AddComponent<Image>();
            bg.color = Panel;
            // Tapping the card itself plays the arrow again.
            var replay = _root.gameObject.AddComponent<Button>();
            replay.transition = Selectable.Transition.None;
            replay.onClick.AddListener(() => _clock = 0f);

            _diagram = UiKit.Rect("Diagram", _root);
            UiKit.Place(_diagram, 8f, 8f, 96f, 96f);

            RectTransform textRt = UiKit.Rect("Text", _root);
            UiKit.Place(textRt, 112f, 6f, 216f, 66f);
            _text = kit.LabelIn(textRt, null, 13f, title: false, colour: PaintedUi.InkLight, align: TextAnchor.MiddleLeft, wrap: true, minSize: 9);

            UiButton ok = kit.Tag(_root, "tutorial.target_ok", 226f, 74f, 102f, 34f, dismiss, 13f);
            DismissButton = ok.Button;
            _kit = kit;
            _root.gameObject.SetActive(false);
        }

        private readonly UiKit _kit;

        public void Show(int level)
        {
            if (_level != level)
            {
                _level = level;
                _clock = 0f;
                _kit.SetKey(_text, "tutorial.target" + level);
                BuildDiagram(level);
            }
            _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
        }

        public void Tick(float dt, bool reducedMotion)
        {
            if (!IsVisible || _arrow == null) return;
            _clock += dt;
            float t = reducedMotion ? 1f : Mathf.Clamp01(_clock / ArrowSeconds);
            _arrow.sizeDelta = new Vector2(4f, _arrowLength * t);
        }

        // Three lanes; the enemy's rear row is on top, its front row below, the ranged troop at the bottom.
        private void BuildDiagram(int level)
        {
            for (int i = _diagram.childCount - 1; i >= 0; i--)
            {
                GameObject child = _diagram.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }

            Vector2 ally = Cell(1, 2);
            Vector2 target;
            if (level == 1)
            {
                target = Cell(1, 1); // nearest, same lane; the one behind is shielded
                Block(Cell(1, 0), EnemyDim, 20f, false);
                Block(Cell(0, 1), EnemyDim, 20f, false);
                Block(target, Enemy, 20f, true);
            }
            else if (level == 2)
            {
                target = Cell(0, 1); // neither is in the lane: both in front, the wide tank wins
                Block(Cell(2, 1), EnemyDim, 20f, false);
                Block(target, Enemy, 28f, true);
            }
            else
            {
                target = Cell(0, 0); // held target, although another enemy is now closer
                Block(Cell(1, 1), EnemyDim, 20f, false);
                Block(target, Enemy, 20f, true);
            }

            Vector2 way = target - ally;
            _arrowLength = way.magnitude - 25f; // from the troop's edge to the target's edge
            _arrow = Piece("Arrow", ally + way.normalized * 11f, new Vector2(4f, _arrowLength), PaintedUi.GoldStar);
            _arrow.pivot = new Vector2(0.5f, 0f);
            _arrow.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, way));
            ArrowHead(-40f);
            ArrowHead(40f);
            Block(ally, Ally, 20f, false);
        }

        // One stroke of the head; anchored to the arrow's far end, so it travels with the tip.
        private void ArrowHead(float angle)
        {
            RectTransform stroke = UiKit.Rect("Head", _arrow);
            stroke.anchorMin = stroke.anchorMax = stroke.pivot = new Vector2(0.5f, 1f);
            stroke.sizeDelta = new Vector2(4f, 10f);
            stroke.anchoredPosition = Vector2.zero;
            stroke.localRotation = Quaternion.Euler(0f, 0f, angle);
            var image = stroke.gameObject.AddComponent<Image>();
            image.color = PaintedUi.GoldStar;
            image.raycastTarget = false;
        }

        // Enemy rows are 32 apart; the ranged troop sits a little lower so the arrow has room.
        private static Vector2 Cell(int col, int row)
        {
            return new Vector2(16f + col * 32f, row == 2 ? -84f : -14f - row * 32f);
        }

        private void Block(Vector2 at, Color colour, float width, bool highlighted)
        {
            if (highlighted) Piece("Highlight", at, new Vector2(width + 6f, 26f), PaintedUi.GoldStar);
            Piece("Block", at, new Vector2(width, 20f), colour);
        }

        private RectTransform Piece(string name, Vector2 at, Vector2 size, Color colour)
        {
            RectTransform rt = UiKit.Rect(name, _diagram);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
            var image = rt.gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return rt;
        }
    }
}
