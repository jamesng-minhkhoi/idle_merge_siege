using System;
using System.Collections.Generic;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    public sealed class UnlockScreen : UiScreen
    {
        private const float CrateL = 70f;
        private const float CrateT = 330f;
        private const float CrateW = 220f;
        private const float CrateH = 230f;
        private const float StandX = CrateL + 0.405f * CrateW;
        private const float StandY = CrateT + 0.367f * CrateH;
        private const float EnterSeconds = 0.32f;

        private string _unlockId;
        private float _enterTimer;

        private readonly RectTransform _raysBox;
        private readonly RectTransform _showcaseRoot;
        private readonly Image _unitArt;
        private readonly RectTransform _unitBox;
        private readonly Image _pennantArt;
        private readonly RectTransform _pennantBox;
        private readonly GameObject _rankRow;
        private readonly Image[] _rankIcons = new Image[5];
        private readonly Text _titleText;
        private readonly Text _subText;

        public UiButton WelcomeButton { get; }

        public UnlockScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("UnlockScreen", parent, null, new Color32(0x6B, 0x55, 0x3A, 0xFF));
            RectTransform bgBlock = Kit.Block("Bg", Root, UiEdge.Middle);
            Kit.Img(bgBlock, "scene_tent", -18f, -78f, 396f, 858f, Shade.None, false);

            // Soft warm light burst behind the showcase item.
            float burstCy = StandY - 112f;
            Image rays = Kit.Img(bgBlock, "bit_unlock_rays", StandX - 180f, burstCy - 180f, 360f, 360f, Shade.None, false);
            rays.enabled = rays.sprite != null;
            _raysBox = (RectTransform)rays.transform.parent;

            // Crate standing on the tent table + contact shadow on crate lid.
            Kit.Img(bgBlock, "container_crate", CrateL, CrateT, CrateW, CrateH, Shade.Pop);
            Image standSh = Kit.Img(bgBlock, "bit_contact_shadow", StandX - 46f, StandY - 12f, 92f, 18f, Shade.None, false);
            standSh.enabled = standSh.sprite != null;

            _showcaseRoot = UiKit.Rect("Showcase", bgBlock);
            UiKit.Stretch(_showcaseRoot);

            _unitArt = Kit.Img(_showcaseRoot, "unit_E03", StandX - 108f, StandY - 217f, 216f, 236f, Shade.Hud, true);
            _unitBox = (RectTransform)_unitArt.transform.parent;

            _pennantArt = Kit.Img(_showcaseRoot, "pennant_ember", StandX - 66f, StandY - 180f, 132f, 164f, Shade.Hud, true);
            _pennantBox = (RectTransform)_pennantArt.transform.parent;
            _pennantBox.gameObject.SetActive(false);

            RectTransform rankRt = Kit.Box("RankRow", _showcaseRoot, StandX - 96f, StandY - 76f, 192f, 44f);
            var rhlg = rankRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            rhlg.childAlignment = TextAnchor.MiddleCenter;
            rhlg.spacing = 6f;
            rhlg.childControlWidth = true;
            rhlg.childControlHeight = true;
            rhlg.childForceExpandWidth = false;
            rhlg.childForceExpandHeight = false;
            for (int i = 0; i < _rankIcons.Length; i++)
            {
                RectTransform ir = UiKit.Rect("Star_" + i, rankRt);
                var le = ir.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 32f;
                le.preferredHeight = 32f;
                Image si = ir.gameObject.AddComponent<Image>();
                si.sprite = UiKit.Sprite("icon_star_full");
                si.preserveAspect = true;
                si.raycastTarget = false;
                _rankIcons[i] = si;
            }
            _rankRow = rankRt.gameObject;
            _rankRow.SetActive(false);

            // Linen name tag on table in front of crate.
            Kit.Img(bgBlock, "btn_tag_linen", 56f, 526f, 224f, 70f, Shade.Soft);
            Kit.Img(bgBlock, "tag_nail", 56f + 224f * 0.232f - 6f, 555f, 12f, 12f, Shade.Soft, true);
            float tx = 56f + 224f * 0.2713f + 4f;
            _titleText = Kit.Label(bgBlock, null, tx, 532f, 146f, 32f, 19f, true, Ink.Dark, TextAnchor.MiddleCenter, false);
            _subText = Kit.Label(bgBlock, null, tx, 562f, 146f, 24f, 12.5f, false, Ink.Dark, TextAnchor.MiddleCenter, false);

            // Main button.
            RectTransform bot = Kit.Block("Bottom", Root, UiEdge.Bottom);
            WelcomeButton = Kit.Main(bot, "unlock.welcome", 60f, 636f, 240f, 64f, OnWelcomePressed);
        }

        public override void Show(bool on)
        {
            base.Show(on);
            if (on)
            {
                AudioService.Instance?.PlaySfx(SfxCue.S08_Unlock);
                _enterTimer = Host.ReducedMotion ? EnterSeconds : 0f;
                _raysBox.localScale = Host.ReducedMotion ? Vector3.one : new Vector3(0.85f, 0.85f, 1f);
            }
        }

        public override void Refresh(string arg = null)
        {
            if (!string.IsNullOrEmpty(arg)) _unlockId = arg;

            GameSession session = Host.Session;
            if (session == null) return;

            UnlockNote note = FindUnlockNote(session, _unlockId);
            if (note != null) _unlockId = note.Id;

            _unitBox.gameObject.SetActive(false);
            _pennantBox.gameObject.SetActive(false);
            _rankRow.SetActive(false);

            if (note == null)
            {
                _titleText.text = string.Empty;
                _subText.text = string.Empty;
                return;
            }

            if (note.Kind == UnlockKind.Pack)
            {
                Faction pack = DetectPackFaction(note.Grant);
                Kit.SetPart(_pennantArt, ScoutScreen.PennantPart(pack));
                _pennantBox.gameObject.SetActive(true);
                _titleText.text = Kit.Loc.T("unlock.pack");
                _subText.text = Kit.Loc.T("faction." + pack);
            }
            else if (note.Kind == UnlockKind.Rank)
            {
                int count = Mathf.Clamp(note.Rank, 1, _rankIcons.Length);
                for (int i = 0; i < _rankIcons.Length; i++)
                {
                    _rankIcons[i].gameObject.SetActive(i < count);
                }
                _rankRow.SetActive(true);
                _titleText.text = Kit.Loc.T("unlock.rank", Kit.Loc.FormatNumber(note.Rank));
                _subText.text = Kit.Loc.T("fort.level", Kit.Loc.FormatNumber(note.Level));
            }
            else
            {
                UnitDef unit = FindUnitByGrant(session.Catalog, note.Grant);
                if (unit != null)
                {
                    Kit.SetPart(_unitArt, "unit_" + unit.Id);
                    _unitBox.gameObject.SetActive(true);
                    _titleText.text = Kit.Loc.T("unit." + unit.Id);
                    _subText.text = Kit.Loc.T("faction." + unit.Faction) + " \u00B7 " + Kit.Loc.T("role." + unit.Role);
                }
                else
                {
                    _titleText.text = note.Grant ?? string.Empty;
                    _subText.text = Kit.Loc.T("fort.level", Kit.Loc.FormatNumber(note.Level));
                }
            }
        }

        public override void Tick(float dt)
        {
            if (_enterTimer >= EnterSeconds) return;
            if (Host.ReducedMotion)
            {
                _enterTimer = EnterSeconds;
                _raysBox.localScale = Vector3.one;
                return;
            }
            _enterTimer = Mathf.Min(EnterSeconds, _enterTimer + dt);
            float p = _enterTimer / EnterSeconds;
            float ease = 1f - (1f - p) * (1f - p);
            float s = Mathf.Lerp(0.85f, 1f, ease);
            _raysBox.localScale = new Vector3(s, s, 1f);
        }

        private void OnWelcomePressed()
        {
            GameSession session = Host.Session;
            if (session != null && !string.IsNullOrEmpty(_unlockId))
            {
                session.MarkUnlockSeen(_unlockId);
            }
            Host.Save();
            Host.Back();
            Host.Refresh();
        }

        private static UnlockNote FindUnlockNote(GameSession session, string unlockId)
        {
            IReadOnlyList<UnlockNote> pending = session.PendingUnlocks();
            if (!string.IsNullOrEmpty(unlockId))
            {
                for (int i = 0; i < pending.Count; i++)
                {
                    if (string.Equals(pending[i].Id, unlockId, StringComparison.Ordinal)) return pending[i];
                }
                // Fallback to catalog definition if viewing an already-seen unlock.
                IReadOnlyList<EconomyUnlockDef> all = session.Catalog.Economy.Unlocks;
                for (int i = 0; i < all.Count; i++)
                {
                    EconomyUnlockDef def = all[i];
                    if (def == null) continue;
                    string id = GameSession.MakeUnlockId(def);
                    if (string.Equals(id, unlockId, StringComparison.Ordinal))
                    {
                        UnlockKind kind = UnlockKind.Squad;
                        int rank = 0;
                        if (!string.IsNullOrEmpty(def.Grant))
                        {
                            if (def.Grant.IndexOf("pack", StringComparison.OrdinalIgnoreCase) >= 0) kind = UnlockKind.Pack;
                            else if (def.Grant.Length >= 2 && (def.Grant[0] == 'T' || def.Grant[0] == 't') && char.IsDigit(def.Grant[1]))
                            {
                                int end = 1;
                                while (end < def.Grant.Length && char.IsDigit(def.Grant[end])) end++;
                                int.TryParse(def.Grant.Substring(1, end - 1), out rank);
                                kind = UnlockKind.Rank;
                            }
                        }
                        return new UnlockNote(id, def.Level, def.Grant, kind, rank);
                    }
                }
            }
            return pending.Count > 0 ? pending[0] : null;
        }

        private static Faction DetectPackFaction(string grant)
        {
            if (string.IsNullOrEmpty(grant)) return Faction.Ember;
            if (grant.IndexOf("Grove", StringComparison.OrdinalIgnoreCase) >= 0) return Faction.Grove;
            if (grant.IndexOf("Frost", StringComparison.OrdinalIgnoreCase) >= 0) return Faction.Frost;
            return Faction.Ember;
        }

        private static UnitDef FindUnitByGrant(ContentCatalog catalog, string grant)
        {
            if (catalog == null || string.IsNullOrEmpty(grant)) return null;
            UnitDef byId = catalog.GetUnit(grant);
            if (byId != null) return byId;
            for (int i = 0; i < catalog.Units.Count; i++)
            {
                UnitDef u = catalog.Units[i];
                if (string.Equals(u.Name, grant, StringComparison.OrdinalIgnoreCase)
                    || grant.IndexOf(u.Name, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return u;
                }
            }
            return null;
        }
    }
}
