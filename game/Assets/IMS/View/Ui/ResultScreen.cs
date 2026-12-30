using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Win and loss result screens (result_win / result_loss).
    /// Win: stars pop in 0.2 s apart, *_captured fort part if available, coins line only when > 0, no Next on last fort.
    /// Loss: percent, 8-segment hub ring, current node's fort, Retry + Map. No line about lost stars.
    /// </summary>
    public sealed class ResultScreen : UiScreen
    {
        private const float StarStagger = 0.2f;
        private const float StarPopDuration = 0.24f;
        private const int SegmentCount = 8;

        private readonly RectTransform _winTop;
        private readonly RectTransform _winBottom;
        private readonly RectTransform _lossTop;
        private readonly RectTransform _lossBottom;

        private readonly RectTransform[] _starFullRects = new RectTransform[3];
        private readonly Image[] _starEmptyImgs = new Image[3];
        private readonly Image _winFortImg;
        private readonly RawImage _openDoor;
        private readonly RectTransform _leftFlag;
        private readonly RectTransform _rightFlag;
        private readonly RectTransform _winCoinsRow;
        private readonly Text _winCoinsText;

        private readonly Image[] _lossSegments = new Image[SegmentCount];
        private readonly Image _lossFortImg;
        private readonly Text _lossPercentText;

        private int _earnedStars;
        private float _starClock;
        private readonly RectTransform[] _sparks = new RectTransform[15];
        private readonly RectTransform[] _paper = new RectTransform[40];
        private readonly RectTransform _rays;
        private readonly string[] _coinSteps = new string[43];
        private int _coins;
        private string _coinLanguage;
        private BattleResult _lastResult;

        public Action Next;
        public Action Again;
        public Action Retry;
        public Action Map;

        public UiButton NextButton { get; private set; }
        public UiButton AgainButton { get; private set; }
        public UiButton RetryButton { get; private set; }
        public UiButton MapButton { get; private set; }
        public UiButton LossMapButton { get; private set; }

        public ResultScreen(UiKit kit, IUiHost host, RectTransform parent) : base(kit, host)
        {
            Root = Kit.Screen("ResultScreen", parent, null, Ink.Veil);

            // ---- WIN ----
            _winTop = Kit.Block("WinTop", Root, UiEdge.Top);
            _winBottom = Kit.Block("WinBottom", Root, UiEdge.Bottom);

            Kit.Img(_winTop, "container_victory_banner", 26f, 8f, 308f, 442f, Shade.Pop, contain: false);

            Texture2D atlas = Resources.Load<Texture2D>("Fx/fx_atlas");
            Sprite ray = Cell(atlas, 8);
            Sprite spark = Cell(atlas, 3);
            Sprite paper = Cell(atlas, 14);
            _rays = Kit.Box("Rays", _winTop, 180f, 220f, 0f, 0f);
            for (int i = 0; i < 12; i++)
            {
                Image beam = Kit.Fill(_rays, -18f, 0f, 36f, 104f, new Color32(255, 194, 56, 155));
                beam.sprite = ray;
                beam.rectTransform.pivot = new Vector2(0.5f, 1f);
                beam.rectTransform.anchoredPosition = Vector2.zero;
                beam.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
            }
            for (int i = 0; i < _paper.Length; i++)
            {
                Color tint = i % 3 == 0 ? Ink.Teal : i % 3 == 1 ? Ink.Linen : Ink.ChalkGold;
                Image piece = Kit.Fill(_winTop, 0f, 0f, 8f, 12f, tint);
                piece.sprite = paper;
                _paper[i] = piece.rectTransform;
            }
            for (int i = 0; i < _sparks.Length; i++)
            {
                Image flash = Kit.Fill(_winTop, 0f, 0f, 11f, 11f, Ink.Linen);
                flash.sprite = spark;
                _sparks[i] = flash.rectTransform;
            }

            for (int i = 0; i < 3; i++)
            {
                float sx = 93f + i * 64f;
                Image emptyImg = Kit.Img(_winTop, "bit_star_empty", sx - 5f, 103f, 56f, 56f, Shade.None, contain: true);
                emptyImg.enabled = emptyImg.sprite != null;
                _starEmptyImgs[i] = emptyImg;

                Image fullImg = Kit.Img(_winTop, "icon_star_full", sx, 108f, 46f, 46f, Shade.Soft, contain: true);
                _starFullRects[i] = (RectTransform)fullImg.transform.parent;
            }

            RectTransform wfRt = Kit.Box("WinFort", _winTop, 109.6f, 158.4f, 140.8f, 123.2f);
            _winFortImg = wfRt.gameObject.AddComponent<Image>();
            _winFortImg.preserveAspect = true;
            _winFortImg.raycastTarget = false;
            // Reuse the open arch from the 640 x 560 captured gate.
            _openDoor = UiKit.Rect("OpenDoor", wfRt).gameObject.AddComponent<RawImage>();
            _openDoor.texture = UiKit.Sprite("fort_gate_captured").texture;
            _openDoor.uvRect = new Rect(251f / 640f, 88f / 560f, 150f / 640f, 166f / 560f);
            _openDoor.raycastTarget = false;
            _leftFlag = LinenFlag(wfRt);
            _rightFlag = LinenFlag(wfRt);

            Kit.Label(_winTop, "result.complete", 56f, 284f, 248f, 28f, 21f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            _winCoinsRow = Kit.Box("CoinsRow", _winTop, 80f, 316f, 200f, 30f);
            Kit.Img(_winCoinsRow, "icon_coin", 56f, 2f, 26f, 26f, Shade.Soft, contain: true);
            _winCoinsText = Kit.Label(_winCoinsRow, null, 88f, 0f, 96f, 30f, 22f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleLeft, wrap: false);

            NextButton = Kit.Main(_winBottom, "result.next", 60f, 636f, 240f, 64f, OnNextClicked);
            AgainButton = Kit.Tag(_winBottom, "result.again", 32f, 708f, 140f, 48f, OnAgainClicked, 13f);
            MapButton = Kit.Tag(_winBottom, "result.map", 188f, 708f, 140f, 48f, OnMapClicked, 13f);

            // ---- LOSS ----
            _lossTop = Kit.Block("LossTop", Root, UiEdge.Top);
            _lossBottom = Kit.Block("LossBottom", Root, UiEdge.Bottom);

            RectTransform pennant = Kit.Box("Pennant", _lossTop, 0f, 0f, 360f, 358f);
            pennant.gameObject.AddComponent<RectMask2D>();
            Kit.Img(pennant, "container_torn_pennant", 8f, 54f, 324f, 500f, Shade.Pop, contain: false);
            Kit.Label(_lossTop, "result.partial", 82f, 115f, 216f, 40f, 28f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            // 8-segment seal ring with node's fort inside
            const float rx = 148f, ry = 196f, rs = 84f;
            Kit.Img(_lossTop, "container_seal_ring", rx, ry, rs, rs, Shade.Soft, contain: false);
            for (int i = 0; i < SegmentCount; i++)
            {
                _lossSegments[i] = Kit.Img(_lossTop, "seal_seg_" + i, rx, ry, rs, rs, Shade.None, contain: false);
            }

            RectTransform lfRt = Kit.Box("LossFort", _lossTop, rx + 22f, ry + 24f, 40f, 35f);
            _lossFortImg = lfRt.gameObject.AddComponent<Image>();
            _lossFortImg.preserveAspect = true;
            _lossFortImg.raycastTarget = false;

            _lossPercentText = Kit.Label(_lossTop, null, 96f, 155f, 188f, 24f, 15f, title: false, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            RetryButton = Kit.Main(_lossBottom, "result.retry", 60f, 636f, 240f, 64f, OnRetryClicked);
            LossMapButton = Kit.Tag(_lossBottom, "result.map", 110f, 708f, 140f, 48f, OnMapClicked, 13f);
        }

        public override void Refresh(string arg = null)
        {
            GameSession session = Host.Session;
            NodeDef node = session != null ? session.CurrentNode : null;
            BattleResult result = session != null ? session.LastBattleResult : null;
            if (node == null || result == null) return;

            bool won = result.Stars >= 2;
            _winTop.gameObject.SetActive(won);
            _winBottom.gameObject.SetActive(won);
            _lossTop.gameObject.SetActive(!won);
            _lossBottom.gameObject.SetActive(!won);

            bool isNewResult = !ReferenceEquals(_lastResult, result);
            _lastResult = result;

            if (won)
            {
                _earnedStars = Mathf.Clamp(result.Stars, 0, 3);
                ShowCapturedFort(node.Fort);

                int coins = session.LastCoinsPaid;
                bool showCoins = coins > 0;
                _winCoinsRow.gameObject.SetActive(showCoins);
                if (showCoins && (_coins != coins || _coinLanguage != Kit.Loc.Current))
                {
                    _coins = coins;
                    _coinLanguage = Kit.Loc.Current;
                    for (int i = 0; i < _coinSteps.Length; i++)
                        _coinSteps[i] = "+" + Kit.Loc.FormatNumber((long)coins * i / (_coinSteps.Length - 1));
                }

                NodeDef nextNode = FindNextNode(session.Catalog, node);
                bool hasNext = nextNode != null;
                NextButton.gameObject.SetActive(hasNext);
                if (hasNext)
                {
                    NextButton.Interactable = session.Progress.IsNodeUnlocked(nextNode);
                }

                if (isNewResult) _starClock = 0f;
                AnimateWin();
            }
            else
            {
                _lossFortImg.sprite = UiKit.Sprite(GetFortPart(node.Fort));
                _lossPercentText.text = Kit.Loc.T("result.broken", Kit.Loc.FormatNumber(result.Percent));

                int filledSegs = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(result.Percent / 100f) * SegmentCount), 0, SegmentCount);
                for (int i = 0; i < SegmentCount; i++)
                {
                    _lossSegments[i].gameObject.SetActive(i < filledSegs);
                }
            }
        }

        private static Sprite Cell(Texture2D atlas, int index)
        {
            if (atlas == null) return UiKit.Sprite(index == 8 ? "bit_unlock_rays" : "icon_star_full");
            float size = atlas.width / 4f;
            Rect rect = new Rect(index % 4 * size, (3 - index / 4) * size, size, size);
            return Sprite.Create(atlas, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        public override void Tick(float dt)
        {
            if (!_winTop.gameObject.activeSelf) return;
            if (_starClock < 2.5f)
            {
                _starClock += dt;
                AnimateWin();
            }
            if (!Host.ReducedMotion) _rays.Rotate(0f, 0f, 9f * dt);
        }

        private void AnimateWin()
        {
            if (Host.ReducedMotion) _starClock = 2.5f;
            if (_starClock == 0f || Host.ReducedMotion) _rays.localRotation = Quaternion.identity;

            if (_winCoinsRow.gameObject.activeSelf)
                _winCoinsText.text = _coinSteps[(int)(Mathf.Clamp01(_starClock / 0.7f) * (_coinSteps.Length - 1))];

            for (int i = 0; i < 3; i++)
            {
                float age = _starClock - i * StarStagger;
                bool visible = i < _earnedStars && age >= 0f;
                _starFullRects[i].gameObject.SetActive(visible);
                float scale = 1.7f - 0.7f * EaseOutBack(age / StarPopDuration);
                _starFullRects[i].localScale = Vector3.one * scale;
                float t = (age - 0.09f) / 0.3f;
                for (int j = 0; j < 5; j++)
                {
                    RectTransform spark = _sparks[i * 5 + j];
                    bool lit = visible && t >= 0f && t < 1f;
                    spark.gameObject.SetActive(lit);
                    if (!lit) continue;
                    float angle = (j * 72f + 18f) * Mathf.Deg2Rad;
                    spark.anchoredPosition = new Vector2(120f + i * 64f, -131f)
                        + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (18f + 24f * t);
                    spark.localScale = Vector3.one * (1f - t);
                }
            }

            for (int i = 0; i < _paper.Length; i++)
            {
                RectTransform piece = _paper[i];
                float delay = (i * 17 % 40) * 0.02f;
                float t = (_starClock - delay) / (2.5f - delay - (i % 8) * 0.09f);
                piece.gameObject.SetActive(t >= 0f && t < 1f && _starClock < 2.5f);
                if (!piece.gameObject.activeSelf) continue;
                float x = 12f + i * 83 % 336 + 16f * Mathf.Sin(i + 9f * t);
                piece.anchoredPosition = new Vector2(x, 10f - (Root.rect.height + 20f) * t);
                piece.localRotation = Quaternion.Euler(0f, 0f, i * 47f + t * 540f);
                piece.localScale = new Vector3(Mathf.Cos(i + t * 14f), 1f, 1f);
            }
        }

        private void OnNextClicked()
        {
            if (Next != null)
            {
                Next.Invoke();
                return;
            }
            GameSession s = Host.Session;
            if (s == null || s.CurrentNode == null) return;
            NodeDef next = FindNextNode(s.Catalog, s.CurrentNode);
            if (next == null) return;
            if (s.OpenScout(next.Id).Success)
            {
                Host.Save();
                Host.Refresh();
            }
        }

        private void OnAgainClicked()
        {
            if (Again != null)
            {
                Again.Invoke();
                return;
            }
            GameSession s = Host.Session;
            if (s == null) return;
            if (s.RetryCurrentNode().Success)
            {
                Host.Save();
                Host.Refresh();
            }
        }

        private void OnRetryClicked()
        {
            if (Retry != null)
            {
                Retry.Invoke();
                return;
            }
            GameSession s = Host.Session;
            if (s == null) return;
            if (s.RetryCurrentNode().Success)
            {
                Host.Save();
                Host.Refresh();
            }
        }

        private void OnMapClicked()
        {
            if (Map != null)
            {
                Map.Invoke();
                return;
            }
            GameSession s = Host.Session;
            if (s == null) return;
            s.ReturnToMap();
            Host.Save();
            Host.Refresh();
        }

        private RectTransform LinenFlag(RectTransform parent)
        {
            RectTransform flag = UiKit.Rect("LinenFlag", parent);
            Kit.Fill(flag, 0f, -2f, 1.4f, 16f, Ink.Bronze);
            Kit.Fill(flag, 1f, 0f, 14f, 9f, Ink.Linen);
            Kit.Fill(flag, 3f, 0f, 2f, 9f, Ink.Teal);
            return flag;
        }

        private void ShowCapturedFort(FortRule rule)
        {
            bool gate = rule == FortRule.GATE;
            _winFortImg.sprite = UiKit.Sprite(gate ? "fort_gate_captured" : GetFortPart(rule));
            _openDoor.enabled = !gate;
            _rightFlag.gameObject.SetActive(gate || rule == FortRule.TWIN || rule == FortRule.CRYSTAL);
            switch (rule)
            {
                case FortRule.TWIN:
                    UiKit.Place(_openDoor.rectTransform, 60f, 84f, 24f, 25f);
                    UiKit.Place(_leftFlag, 41f, 13f, 16f, 16f);
                    UiKit.Place(_rightFlag, 96f, 12f, 16f, 16f);
                    break;
                case FortRule.CRYSTAL:
                    UiKit.Place(_openDoor.rectTransform, 54f, 74f, 34f, 23f);
                    UiKit.Place(_leftFlag, 23f, 34f, 16f, 16f);
                    UiKit.Place(_rightFlag, 114f, 28f, 16f, 16f);
                    break;
                case FortRule.RUNE:
                    UiKit.Place(_openDoor.rectTransform, 59f, 82f, 25f, 26f);
                    UiKit.Place(_leftFlag, 69f, 15f, 16f, 16f);
                    break;
                case FortRule.LIVING:
                    UiKit.Place(_openDoor.rectTransform, 54f, 70f, 34f, 36f);
                    UiKit.Place(_leftFlag, 70f, 5f, 16f, 16f);
                    break;
                default:
                    UiKit.Place(_leftFlag, 31f, 24f, 16f, 16f);
                    UiKit.Place(_rightFlag, 108f, 19f, 16f, 16f);
                    break;
            }
        }

        private static string GetFortPart(FortRule rule)
        {
            switch (rule)
            {
                case FortRule.RUNE: return "fort_rune_citadel";
                case FortRule.TWIN: return "fort_twin_spires";
                case FortRule.LIVING: return "fort_living_fortress";
                case FortRule.CRYSTAL: return "fort_crystal_sanctuary";
                default: return "fort_gate";
            }
        }

        private static NodeDef FindNextNode(ContentCatalog catalog, NodeDef current)
        {
            if (catalog == null || current == null) return null;
            for (int i = 0; i < catalog.Nodes.Count; i++)
            {
                if (catalog.Nodes[i].Level == current.Level + 1)
                {
                    return catalog.Nodes[i];
                }
            }
            return null;
        }

        private static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
