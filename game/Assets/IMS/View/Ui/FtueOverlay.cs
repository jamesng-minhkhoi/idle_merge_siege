using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Thin, still brass rims around what the current lesson is about, plus a one-line paper note for the screens with no
    /// tip strip of their own (map and scout). Nothing here takes a touch.
    /// </summary>
    public sealed class FtueOverlay
    {
        public static readonly Color32 BrassColour = new Color32(0xB8, 0x86, 0x3B, 0xFF);
        private const float Thickness = 2f;

        private readonly UiKit _kit;
        private readonly RectTransform _root;
        private readonly RectTransform[] _rims = new RectTransform[2];
        private readonly RectTransform _note;
        private readonly Text _noteText;
        private string _noteKey;

        public RectTransform Root { get { return _root; } }
        public RectTransform Note { get { return _note; } }
        public bool NoteVisible { get { return _note.gameObject.activeSelf; } }
        public string NoteKey { get { return NoteVisible ? _noteKey : null; } }
        public RectTransform Rim(int index) { return _rims[index]; }

        public static void Brass(GameObject target)
        {
            var outline = target.AddComponent<Outline>();
            outline.effectColor = BrassColour;
            outline.effectDistance = new Vector2(Thickness, -Thickness);
        }

        public FtueOverlay(UiKit kit, RectTransform parent)
        {
            _kit = kit;
            _root = UiKit.Rect("FtueOverlay", parent);
            UiKit.Stretch(_root);

            for (int i = 0; i < _rims.Length; i++)
            {
                RectTransform rim = UiKit.Rect("Rim" + i, _root);
                rim.anchorMin = rim.anchorMax = rim.pivot = new Vector2(0.5f, 0.5f);
                Edge(rim, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, Thickness));
                Edge(rim, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, Thickness));
                Edge(rim, Vector2.zero, new Vector2(0f, 1f), new Vector2(Thickness, 0f));
                Edge(rim, new Vector2(1f, 0f), Vector2.one, new Vector2(Thickness, 0f));
                rim.gameObject.SetActive(false);
                _rims[i] = rim;
            }

            _note = UiKit.Rect("FtueNote", _root);
            _note.anchorMin = _note.anchorMax = _note.pivot = new Vector2(0.5f, 1f);
            _note.sizeDelta = new Vector2(304f, 40f);
            var bg = _note.gameObject.AddComponent<Image>();
            SiegePlate.Apply(bg, SiegePlate.TipPlate);
            bg.raycastTarget = false;
            Brass(_note.gameObject);
            RectTransform text = UiKit.Rect("Text", _note);
            UiKit.Stretch(text);
            text.offsetMin = new Vector2(14f, 3f);
            text.offsetMax = new Vector2(-14f, -3f);
            _noteText = kit.LabelIn(text, null, 13f, title: false, colour: PaintedUi.InkDark, align: TextAnchor.MiddleCenter, wrap: true, minSize: 10);
            _note.gameObject.SetActive(false);
        }

        private static void Edge(RectTransform rim, Vector2 min, Vector2 max, Vector2 size)
        {
            RectTransform edge = UiKit.Rect("Edge", rim);
            edge.anchorMin = min;
            edge.anchorMax = max;
            edge.sizeDelta = size;
            edge.anchoredPosition = Vector2.zero;
            var image = edge.gameObject.AddComponent<Image>();
            image.color = BrassColour;
            image.raycastTarget = false;
        }

        /// <param name="center">Local point in the overlay.</param>
        public void ShowRim(int index, Vector2 center, Vector2 size)
        {
            _rims[index].localPosition = center;
            _rims[index].sizeDelta = size;
            _rims[index].gameObject.SetActive(true);
        }

        public void ShowRim(int index, RectTransform target)
        {
            if (target == null || !target.gameObject.activeInHierarchy) return;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 min = _root.InverseTransformPoint(corners[0]);
            Vector3 max = _root.InverseTransformPoint(corners[2]);
            ShowRim(index, (min + max) * 0.5f, new Vector2(max.x - min.x + 4f, max.y - min.y + 4f));
        }

        public void ShowNote(string key, float top)
        {
            if (_noteKey != key)
            {
                _noteKey = key;
                _kit.SetKey(_noteText, key);
            }
            _noteText.text = _kit.Loc.T(key);
            _note.anchoredPosition = new Vector2(0f, -top);
            _note.gameObject.SetActive(true);
        }

        public void Clear()
        {
            foreach (RectTransform rim in _rims) rim.gameObject.SetActive(false);
            _note.gameObject.SetActive(false);
        }
    }
}
