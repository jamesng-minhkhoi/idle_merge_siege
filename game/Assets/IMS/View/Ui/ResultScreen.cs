using System;
using IMS.App;
using IMS.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace IMS.View
{
    /// <summary>
    /// Win and loss result screens (result_win / result_loss).
    /// Win: stars pop in 0.18 s apart, *_captured fort part if available, coins line only when > 0, no Next on last fort.
    /// Loss: percent, 8-segment hub ring, current node's fort, Retry + Map. No line about lost stars.
    /// </summary>
    public sealed class ResultScreen : UiScreen
    {
        private const float StarStagger = 0.18f;
        private const float StarPopDuration = 0.24f;
        private const int SegmentCount = 8;

        private readonly RectTransform _winTop;
        private readonly RectTransform _winBottom;
        private readonly RectTransform _lossTop;
        private readonly RectTransform _lossBottom;

        private readonly RectTransform[] _starFullRects = new RectTransform[3];
        private readonly Image[] _starEmptyImgs = new Image[3];
        private readonly Image _winFortImg;
        private readonly RectTransform _winCoinsRow;
        private readonly Text _winCoinsText;

        private readonly Image[] _lossSegments = new Image[SegmentCount];
        private readonly Image _lossFortImg;
        private readonly Text _lossPercentText;

        private int _earnedStars;
        private float _starClock;
        private bool _animatingStars;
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

            Kit.Img(_winTop, "container_victory_banner", 26f, 22f, 308f, 362f, Shade.Pop, contain: false);

            // 3 stars (row centered at x=68..292, y=108, 46x46, gap 18)
            for (int i = 0; i < 3; i++)
            {
                float sx = 97f + i * 64f;
                Image emptyImg = Kit.Img(_winTop, "bit_star_empty", sx, 108f, 46f, 46f, Shade.None, contain: true);
                emptyImg.enabled = emptyImg.sprite != null;
                _starEmptyImgs[i] = emptyImg;

                Image fullImg = Kit.Img(_winTop, "icon_star_full", sx, 108f, 46f, 46f, Shade.Soft, contain: true);
                _starFullRects[i] = (RectTransform)fullImg.transform.parent;
            }

            RectTransform wfRt = Kit.Box("WinFort", _winTop, 136f, 162f, 88f, 77f);
            _winFortImg = wfRt.gameObject.AddComponent<Image>();
            _winFortImg.preserveAspect = true;
            _winFortImg.raycastTarget = false;

            Kit.Label(_winTop, "result.complete", 56f, 248f, 248f, 28f, 21f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            _winCoinsRow = Kit.Box("CoinsRow", _winTop, 80f, 280f, 200f, 30f);
            Kit.Img(_winCoinsRow, "icon_coin", 56f, 2f, 26f, 26f, Shade.Soft, contain: true);
            _winCoinsText = Kit.Label(_winCoinsRow, null, 88f, 0f, 96f, 30f, 22f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleLeft, wrap: false);

            NextButton = Kit.Main(_winBottom, "result.next", 60f, 636f, 240f, 64f, OnNextClicked);
            AgainButton = Kit.Tag(_winBottom, "result.again", 32f, 708f, 140f, 48f, OnAgainClicked, 13f);
            MapButton = Kit.Tag(_winBottom, "result.map", 188f, 708f, 140f, 48f, OnMapClicked, 13f);

            // ---- LOSS ----
            _lossTop = Kit.Block("LossTop", Root, UiEdge.Top);
            _lossBottom = Kit.Block("LossBottom", Root, UiEdge.Bottom);

            Kit.Img(_lossTop, "container_torn_pennant", 8f, 54f, 324f, 500f, Shade.Pop, contain: false);
            Kit.Label(_lossTop, "result.partial", 92f, 130f, 194f, 32f, 23f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

            // 8-segment seal ring with node's fort inside
            const float rx = 148f, ry = 184f, rs = 84f;
            Kit.Img(_lossTop, "container_seal_ring", rx, ry, rs, rs, Shade.Soft, contain: false);
            for (int i = 0; i < SegmentCount; i++)
            {
                _lossSegments[i] = Kit.Img(_lossTop, "seal_seg_" + i, rx, ry, rs, rs, Shade.None, contain: false);
            }

            RectTransform lfRt = Kit.Box("LossFort", _lossTop, rx + 22f, ry + 24f, 40f, 35f);
            _lossFortImg = lfRt.gameObject.AddComponent<Image>();
            _lossFortImg.preserveAspect = true;
            _lossFortImg.raycastTarget = false;

            _lossPercentText = Kit.Label(_lossTop, null, 96f, 282f, 188f, 28f, 18f, title: true, colour: Ink.Dark, align: TextAnchor.MiddleCenter, wrap: false);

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
                _winFortImg.sprite = LoadFortSprite(node.Fort, captured: true);

                int coins = session.LastCoinsPaid;
                bool showCoins = coins > 0;
                _winCoinsRow.gameObject.SetActive(showCoins);
                if (showCoins)
                {
                    _winCoinsText.text = "+" + Kit.Loc.FormatNumber(coins);
                }

                NodeDef nextNode = FindNextNode(session.Catalog, node);
                bool hasNext = nextNode != null;
                NextButton.gameObject.SetActive(hasNext);
                if (hasNext)
                {
                    NextButton.Interactable = session.Progress.IsNodeUnlocked(nextNode);
                }

                if (isNewResult)
                {
                    _starClock = 0f;
                    _animatingStars = !Host.ReducedMotion;
                }
                ApplyStarScales();
            }
            else
            {
                _animatingStars = false;
                _lossFortImg.sprite = LoadFortSprite(node.Fort, captured: false);
                _lossPercentText.text = Kit.Loc.T("result.broken", Kit.Loc.FormatNumber(result.Percent));

                int filledSegs = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(result.Percent / 100f) * SegmentCount), 0, SegmentCount);
                for (int i = 0; i < SegmentCount; i++)
                {
                    _lossSegments[i].gameObject.SetActive(i < filledSegs);
                }
            }
        }

        public override void Tick(float dt)
        {
            if (!_animatingStars || !_winTop.gameObject.activeSelf) return;
            _starClock += dt;
            ApplyStarScales();
            float totalDur = Mathf.Max(0, _earnedStars - 1) * StarStagger + StarPopDuration;
            if (_starClock >= totalDur)
            {
                _animatingStars = false;
            }
        }

        private void ApplyStarScales()
        {
            for (int i = 0; i < 3; i++)
            {
                bool earned = i < _earnedStars;
                _starFullRects[i].gameObject.SetActive(earned);
                if (!earned) continue;

                if (Host.ReducedMotion || !_animatingStars)
                {
                    _starFullRects[i].localScale = Vector3.one;
                    continue;
                }
                float local = (_starClock - i * StarStagger) / StarPopDuration;
                if (local <= 0f)
                {
                    _starFullRects[i].localScale = Vector3.zero;
                }
                else if (local >= 1f)
                {
                    _starFullRects[i].localScale = Vector3.one;
                }
                else
                {
                    float s = EaseOutBack(local);
                    _starFullRects[i].localScale = new Vector3(s, s, 1f);
                }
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

        private static Sprite LoadFortSprite(FortRule rule, bool captured)
        {
            string baseName = GetFortPart(rule);
            if (captured)
            {
                Sprite cap = Resources.Load<Sprite>("UI/" + baseName + "_captured");
                if (cap != null) return cap;
            }
            return UiKit.Sprite(baseName);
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
