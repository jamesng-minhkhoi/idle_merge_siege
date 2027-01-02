using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>What a card is about: one troop (UnitId) or one recruit pack (UnitId null).</summary>
    public struct UnitInfo
    {
        public string UnitId;
        public Faction Pack;
        public int Tier;
        /// <summary>Live health; -1 when the troop is not on a field.</summary>
        public int Hp;
        public int MaxHp;
        public int Shield;

        public static UnitInfo Unit(string id, int tier = 1, int hp = -1, int maxHp = -1, int shield = 0)
        {
            return new UnitInfo { UnitId = id, Tier = tier, Hp = hp, MaxHp = maxHp, Shield = shield };
        }

        public static UnitInfo PackOf(Faction faction)
        {
            return new UnitInfo { Pack = faction, Tier = 1, Hp = -1 };
        }
    }

    /// <summary>
    /// The one troop card. A preview lies over the screen without catching touches while a finger is held down;
    /// a pinned card catches every touch, and a touch outside it only closes it.
    /// </summary>
    public sealed class UnitInfoCard
    {
        private const float Width = 328f;
        private const float TextWidth = 304f;
        private const float InfoVisualScale = 0.85f;

        private readonly UiKit _kit;
        private readonly Func<GameSession> _session;
        private readonly Func<bool> _allowed;
        private readonly RectTransform _root;
        private readonly CanvasGroup _group;
        private readonly RectTransform _catcher;
        private readonly RectTransform _card;
        private readonly Image _portrait;
        private readonly Image _faction;
        private readonly RectTransform[] _stats = new RectTransform[3];
        private readonly Image _strongBg;
        private readonly Image _weakBg;

        private object _owner;
        private UnitInfo _info;

        public Text NameText { get; }
        public Text SubtitleText { get; }
        public Text HpText { get; }
        public Text AttackText { get; }
        public Text RangeText { get; }
        public Text ShieldText { get; }
        public Text SkillTitle { get; }
        public Text BodyText { get; }
        public Text DetailText { get; }
        public Text StrongText { get; }
        public Text WeakText { get; }
        public Text SameText { get; }
        public Text SynergyText { get; }
        public Text CloseHint { get; }
        public UiButton CloseButton { get; }

        /// <summary>Raised each time a card appears.</summary>
        public Action Opened;

        /// <summary>
        /// Where the card belongs on the screen in front: x = preferred top, y = lowest allowed bottom, both measured
        /// down from the top of the safe area. Null where no screen has a say.
        /// </summary>
        public Func<Vector2?> Band;

        private Vector2 _finger;

        public bool IsOpen { get { return _root.gameObject.activeSelf; } }
        public bool IsPinned { get; private set; }
        public object Owner { get { return IsOpen ? _owner : null; } }
        public UnitInfo Shown { get { return _info; } }
        public RectTransform CardRect { get { return _card; } }

        public UnitInfoCard(UiKit kit, RectTransform parent, Func<GameSession> session, Func<bool> allowed)
        {
            _kit = kit;
            _session = session;
            _allowed = allowed;
            _root = UiKit.Rect("UnitInfo", parent);
            UiKit.Stretch(_root);
            _group = _root.gameObject.AddComponent<CanvasGroup>();

            _catcher = UiKit.Rect("Outside", _root);
            UiKit.Stretch(_catcher);
            var veil = _catcher.gameObject.AddComponent<Image>();
            veil.color = new Color(0f, 0f, 0f, 0f);
            var outside = _catcher.gameObject.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.targetGraphic = veil;
            outside.onClick.AddListener(Close);

            _card = UiKit.Rect("Card", _root);
            var paper = _card.gameObject.AddComponent<Image>();
            SiegePlate.Apply(paper, SiegePlate.Paper);
            paper.raycastTarget = true;

            Image portraitBack = kit.Fill(_card, 12f, 10f, 52f, 52f, new Color32(228, 212, 182, 255));
            _portrait = Picture("Portrait", (RectTransform)portraitBack.transform);
            UiKit.Stretch(_portrait.rectTransform);
            NameText = kit.Label(_card, null, 72f, 10f, 208f, 28f, 18f, true, PaintedUi.InkDark, TextAnchor.MiddleLeft, false);
            _faction = Picture("Faction", _card);
            UiKit.Place(_faction.rectTransform, 72f, 41f, 18f, 18f);
            SubtitleText = kit.Label(_card, null, 94f, 40f, 222f, 20f, 13f, false, PaintedUi.InkDark, TextAnchor.MiddleLeft, false);

            CloseButton = kit.Tag(_card, null, 286f, 8f, 32f, 32f, Close, 20f);
            CloseButton.Label = kit.LabelIn(Full("X", CloseButton.Content), null, 20f, true, PaintedUi.InkLight);
            CloseButton.Label.text = "\u00D7";

            var values = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                Image tile = kit.Fill(_card, 12f + i * 103f, 68f, 98f, 28f, new Color32(233, 214, 174, 255));
                _stats[i] = (RectTransform)tile.transform;
                values[i] = kit.LabelIn(Full("Value", _stats[i]), null, 14f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);
            }
            HpText = values[0];
            AttackText = values[1];
            RangeText = values[2];

            ShieldText = Line(13f, true);
            SkillTitle = Line(13f, true);
            BodyText = Line(13f, false);
            DetailText = Line(12f, false);
            _strongBg = Pill(new Color32(214, 231, 200, 255));
            _weakBg = Pill(new Color32(238, 207, 196, 255));
            StrongText = kit.LabelIn(Full("Text", _strongBg.rectTransform), null, 12f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);
            WeakText = kit.LabelIn(Full("Text", _weakBg.rectTransform), null, 12f, true, PaintedUi.InkDark, TextAnchor.MiddleCenter, false);
            SameText = Line(11f, false);
            SynergyText = Line(11f, false);
            CloseHint = Line(10f, false);
            CloseHint.alignment = TextAnchor.MiddleCenter;

            _root.gameObject.SetActive(false);
        }

        /// <summary>A quick look while a finger is held; it ends with EndPreview by the same owner.</summary>
        public void Preview(UnitInfo info, Vector2 finger, object owner)
        {
            if (IsPinned) return;
            Open(info, finger, owner, false);
        }

        public void Pin(UnitInfo info, Vector2 finger)
        {
            Open(info, finger, null, true);
        }

        public void EndPreview(object owner)
        {
            if (IsOpen && !IsPinned && Equals(_owner, owner)) Close();
        }

        /// <summary>New health or shield for the card already showing.</summary>
        public void Update(UnitInfo info)
        {
            if (!IsOpen || (info.Hp == _info.Hp && info.MaxHp == _info.MaxHp && info.Shield == _info.Shield && info.Tier == _info.Tier)) return;
            _info = info;
            Place(Fill(), _finger);
        }

        public void Close()
        {
            _owner = null;
            IsPinned = false;
            _root.gameObject.SetActive(false);
        }

        private void Open(UnitInfo info, Vector2 finger, object owner, bool pinned)
        {
            GameSession session = _session();
            if (session == null || (_allowed != null && !_allowed())) return;
            _info = info;
            _owner = owner;
            IsPinned = pinned;
            _root.SetAsLastSibling();
            _root.gameObject.SetActive(true);
            _group.blocksRaycasts = pinned;
            _catcher.gameObject.SetActive(pinned);
            CloseButton.gameObject.SetActive(pinned);
            float height = Fill();
            Place(height, finger);
            Opened?.Invoke();
        }

        /// <summary>
        /// The card sits in the screen's own band (it grows upward, then shrinks, never past the bottom of the band).
        /// Without a band it takes the half of the screen the finger is not in.
        /// </summary>
        private void Place(float height, Vector2 finger)
        {
            _finger = finger;
            var canvas = _root.GetComponentInParent<Canvas>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, finger, canvas != null ? canvas.worldCamera : null, out Vector2 local);
            Rect area = _root.rect;
            float fromTop = area.height > 1f ? (area.yMax - local.y) / area.height : 0f;
            float scale = Mathf.Min(1f, (area.width - 8f) / Width);
            float top;
            Vector2? band = Band?.Invoke();
            if (band.HasValue)
            {
                float bottom = Mathf.Min(band.Value.y, area.height - 8f);
                scale = Mathf.Min(scale, (bottom - 8f) / height);
                float tall = height * scale;
                top = band.Value.x + tall <= bottom ? band.Value.x : bottom - tall;
                // A held preview moves off the finger when there is room above it.
                float at = fromTop * area.height;
                if (!IsPinned && at > top - 24f && at < top + tall + 24f && 8f + tall < at - 24f) top = 8f;
            }
            else
            {
                top = fromTop < 0.5f ? Mathf.Max(64f, area.height - height * scale - 84f) : 64f;
            }
            _card.anchorMin = _card.anchorMax = _card.pivot = new Vector2(0.5f, 1f);
            _card.sizeDelta = new Vector2(Width, height);
            _card.anchoredPosition = new Vector2(0f, -top);
            _card.localScale = Vector3.one * scale;
        }

        private float Fill()
        {
            GameSession session = _session();
            ContentCatalog catalog = session.Catalog;
            Localization loc = _kit.Loc;
            int level = session.CurrentNode != null ? session.CurrentNode.Level : 1;
            UnitDef unit = _info.UnitId != null ? catalog.GetUnit(_info.UnitId) : null;
            Faction faction = unit != null ? unit.Faction : _info.Pack;

            _faction.sprite = Ui3d.FactionBadge(faction);
            Sprite portrait = unit == null ? _faction.sprite
                : PaintedLook.World3D ? Ui3d.UnitPortrait(unit.Id) : PaintedUi.UnitPortraitSprite(unit.Id);
            _portrait.sprite = portrait;
            _portrait.enabled = portrait != null;

            foreach (RectTransform stat in _stats) stat.gameObject.SetActive(unit != null);
            float y = 68f;
            bool shield = unit != null && _info.Shield > 0;
            string detail = string.Empty;
            if (unit != null)
            {
                TierDef tier = catalog.GetTier(_info.Tier);
                NameText.text = loc.T("unit." + unit.Id);
                SubtitleText.text = loc.T("faction." + faction) + " \u00B7 " + loc.T("role." + unit.Role)
                    + " \u00B7 " + loc.T("common.rank", loc.FormatNumber(_info.Tier));
                int hp = tier != null ? FixedMath.SquadHp(unit, tier) : unit.BaseHp;
                int attack = tier != null ? FixedMath.SquadAttack(unit, tier) : unit.BaseAttack;
                HpText.text = loc.T("info.hp", _info.Hp >= 0
                    ? loc.FormatNumber(_info.Hp) + "/" + loc.FormatNumber(_info.MaxHp)
                    : loc.FormatNumber(hp));
                AttackText.text = loc.T("info.atk", loc.FormatNumber(attack));
                RangeText.text = loc.T("info.range", loc.FormatNumber(unit.Range));
                y = 100f;
                SkillTitle.text = loc.T("info.skill");
                BodyText.text = loc.T("ability." + unit.Id);
                detail = Detail(unit.Id, _info.Tier);
            }
            else
            {
                NameText.text = loc.T("faction." + faction);
                SubtitleText.text = loc.T("scout.pool");
                SkillTitle.text = loc.T("info.troops");
                var lines = new System.Text.StringBuilder();
                foreach (UnitDef member in catalog.Units)
                {
                    if (member.Faction != faction) continue;
                    if (lines.Length > 0) lines.Append('\n');
                    lines.Append(loc.T("unit." + member.Id)).Append(" \u00B7 ").Append(loc.T("role." + member.Role));
                    if (!UnlockRules.GetUnlockedUnits(level).Contains(member.Id)) lines.Append(" \u2013 ").Append(loc.T("info.later"));
                }
                BodyText.text = lines.ToString();
                if (!UnlockRules.IsPackUnlocked(faction, level))
                    detail = loc.T("scout.locked", loc.FormatNumber(UnlockRules.GetPackUnlockLevel(faction)));
            }

            ShieldText.gameObject.SetActive(shield);
            if (shield) { ShieldText.text = loc.T("info.shield", loc.FormatNumber(_info.Shield)); y = Stack(ShieldText, y); }
            y = Stack(SkillTitle, y);
            y = Stack(BodyText, y);
            DetailText.gameObject.SetActive(detail.Length > 0);
            DetailText.text = detail;
            if (detail.Length > 0) y = Stack(DetailText, y + 2f);

            // The matchup is always told from the shown troop's own attacks.
            Faction strong = faction, weak = faction;
            foreach (Faction other in new[] { Faction.Ember, Faction.Grove, Faction.Frost })
            {
                int permille = catalog.Affinity.GetPermille(faction, other);
                if (permille > catalog.Affinity.NeutralPermille) strong = other;
                else if (permille < catalog.Affinity.NeutralPermille) weak = other;
            }
            StrongText.text = Arrow("\u2191", "+") + " " + loc.T("info.strong", loc.T("faction." + strong));
            WeakText.text = Arrow("\u2193", "-") + " " + loc.T("info.weak", loc.T("faction." + weak));
            y += 4f;
            UiKit.Place(_strongBg.rectTransform, 12f, y, 150f, 26f);
            UiKit.Place(_weakBg.rectTransform, 166f, y, 150f, 26f);
            y += 28f;
            SameText.text = loc.T("info.same");
            y = Stack(SameText, y);

            bool synergy = level >= FieldSim.SynergyUnlockLevel;
            SynergyText.gameObject.SetActive(synergy);
            if (synergy) { SynergyText.text = loc.T("info.synergy"); y = Stack(SynergyText, y); }

            CloseHint.text = loc.T(IsPinned ? "info.close" : "info.release");
            y = Stack(CloseHint, y + 2f);
            return y + 8f;
        }

        private string Detail(string id, int tier)
        {
            Localization loc = _kit.Loc;
            switch (id)
            {
                case "E01":
                case "E02":
                case "E03":
                case "G01":
                case "G04":
                case "F01":
                    return loc.T("info.detail." + id);
                case "G03": return loc.T("info.detail.G03", loc.FormatNumber(2 * tier));
                case "F04": return loc.T("info.detail.F04", loc.FormatNumber(tier + 1));
                default: return string.Empty;
            }
        }

        private string Arrow(string glyph, string plain)
        {
            return StrongText.font != null && StrongText.font.HasCharacter(glyph[0]) ? glyph : plain;
        }

        private static float Stack(Text text, float y)
        {
            RectTransform rt = text.rectTransform;
            UiKit.Place(rt, 12f, y, TextWidth, 20f);
            float height = Mathf.Ceil(text.preferredHeight) + 2f;
            UiKit.Place(rt, 12f, y, TextWidth, height);
            return y + height;
        }

        private Text Line(float size, bool title)
        {
            Text text = _kit.Label(_card, null, 12f, 0f, TextWidth, 20f, size, title, PaintedUi.InkDark, TextAnchor.UpperLeft, true);
            text.resizeTextForBestFit = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private Image Pill(Color32 colour)
        {
            return _kit.Fill(_card, 12f, 0f, 150f, 26f, colour);
        }

        private static RectTransform Full(string name, RectTransform parent)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            UiKit.Stretch(rt);
            rt.offsetMin = new Vector2(4f, 2f);
            rt.offsetMax = new Vector2(-4f, -2f);
            return rt;
        }

        private static Image Picture(string name, RectTransform parent)
        {
            var image = UiKit.Rect(name, parent).gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        // --- wiring -------------------------------------------------------------------------------------------------

        /// <summary>Hold on the target shows a quick look; release closes it and the target's click is to be skipped.</summary>
        public static HoldInspect AddHold(GameObject target, Func<UnitInfoCard> card, Func<UnitInfo?> subject)
        {
            var hold = target.AddComponent<HoldInspect>();
            hold.Held = finger =>
            {
                UnitInfo? info = subject();
                if (info.HasValue) card()?.Preview(info.Value, finger, hold);
            };
            hold.Released = () => card()?.EndPreview(hold);
            return hold;
        }

        /// <summary>The small green "i". Tap pins the card, hold previews it.</summary>
        public static Button AddButton(UiKit kit, RectTransform parent, Func<UnitInfoCard> card, Func<UnitInfo?> subject)
        {
            RectTransform rt = UiKit.Rect("InfoButton", parent);
            rt.sizeDelta = new Vector2(22f, 22f);
            // The press area is invisible and keeps the full square (and each caller's padding around it); the
            // drawn octagon and letter are a smaller child that catches nothing.
            var press = rt.gameObject.AddComponent<Image>();
            press.color = new Color(0f, 0f, 0f, 0f);
            press.raycastPadding = new Vector4(-6f, -6f, -6f, -6f);
            RectTransform visual = UiKit.Rect("Visual", rt);
            UiKit.Stretch(visual);
            visual.localScale = new Vector3(InfoVisualScale, InfoVisualScale, 1f);
            var plate = visual.gameObject.AddComponent<Image>();
            SiegePlate.Apply(plate, SiegePlate.InfoPlate);
            plate.raycastTarget = false;
            Text mark = kit.LabelIn(Full("I", visual), null, 14f, true, SiegePlate.Cream);
            mark.rectTransform.offsetMin = mark.rectTransform.offsetMax = Vector2.zero;
            mark.raycastTarget = false;
            mark.text = "i";
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = plate;
            HoldInspect hold = AddHold(rt.gameObject, card, subject);
            button.onClick.AddListener(() =>
            {
                if (hold.Consumed) return;
                UnitInfo? info = subject();
                if (info.HasValue) card()?.Pin(info.Value, RectTransformUtility.WorldToScreenPoint(
                    rt.GetComponentInParent<Canvas>().worldCamera, rt.position));
            });
            return button;
        }
    }
}
