using System;
using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    public enum CellHighlight
    {
        None = 0,
        Closed = 1,
        Open = 2,
        Legal = 3,
        Match = 4,
        Selected = 5
    }

    public enum ProjectileKind
    {
        Arrow = 0,
        OrbEmber = 1,
        OrbFrost = 2,
        OrbGold = 3
    }

    public enum ParticleKind
    {
        Spark = 0,
        Leaf = 1,
        IceChip = 2,
        Dust = 3
    }

    public sealed class ActiveLineEffect
    {
        public LineRenderer Renderer;
        public float Remaining;
        public float Duration;
    }

    public sealed class ActiveProjectile
    {
        public GameObject Root;
        public MeshFilter Filter;
        public MeshRenderer Renderer;
        public Vector3 Start;
        public Vector3 End;
        public float ArcHeight;
        public float Elapsed;
        public float Duration;
        public bool Active;
    }

    public sealed class ActiveParticle
    {
        public GameObject Root;
        public MeshFilter Filter;
        public MeshRenderer Renderer;
        public Vector3 Position;
        public Vector3 Velocity;
        public float Gravity;
        public float Elapsed;
        public float Duration;
        public float StartScale;
        public bool Active;
    }

    public sealed class ActiveMergeSlide
    {
        public UnitVisual Visual;
        public Vector3 Start;
        public Vector3 End;
        public float Elapsed;
        public float Duration;
        public int TargetUnitId;
        public bool Active;
    }

    public sealed class BoardView3D
    {
        public const float CellSpacingX = 1.38f;
        public const float CellSpacingZ = 1.40f;
        public const float CellTileWidth = 1.24f;
        public const float CellTileDepth = 1.22f;
        public const float EnemyFrontZ = 1.45f;
        public const float EnemyRearZ = 2.85f;
        public const float PlayerFrontZ = -1.45f;
        public const float PlayerRearZ = -2.85f;
        public const float ReserveZ = -4.45f;
        public const float ReserveSpacingX = 1.60f;
        public const float FortZ = 4.65f;

        public const int MaxParticles = 40;
        public const int MaxProjectiles = 16;

        public static readonly Color SkyBgColor = new Color(0.84f, 0.90f, 0.94f, 1f);
        private static readonly Color WarmSunColor = new Color(1.00f, 0.96f, 0.88f, 1f);
        private static readonly Color ClosedTileTint = new Color(0.76f, 0.76f, 0.80f, 1f);
        private static readonly Color LegalTileTint = new Color(1.10f, 1.08f, 0.90f, 1f);
        private static readonly Color MatchTileTint = new Color(1.24f, 1.12f, 0.68f, 1f);
        private static readonly Color SelectedTileTint = new Color(0.95f, 0.90f, 0.74f, 1f);
        private static readonly Color CapturedFlagTint = new Color(0.96f, 0.91f, 0.74f, 1f);
        // Unchosen element gems stay vibrant and readable (>= 2:1 contrast vs dark recessed socket).
        private static readonly Color DimGemTint = new Color(0.84f, 0.84f, 0.86f, 1f);
        private static readonly float[] TileTurnDegrees = new float[] { -1.3f, 0.9f, -0.6f, 1.4f, 0.7f, -1.2f, 0.5f, -1.4f, 1.1f, -0.8f };
        private const float MaxHitTint = 0.12f;

        private readonly GameObject _root;
        private readonly GameObject _playfieldGroup;
        private readonly Camera _camera;
        private readonly Light _sun;
        private readonly IUnitVisualFactory _unitFactory;
        private readonly IFortVisualFactory _fortFactory;

        private readonly Dictionary<int, Renderer[]> _enemyTileRenderers = new Dictionary<int, Renderer[]>();
        private readonly Dictionary<CellRef, Renderer[]> _playerTileRenderers = new Dictionary<CellRef, Renderer[]>();
        private readonly Dictionary<CellRef, GameObject> _playerOpenTileGos = new Dictionary<CellRef, GameObject>();
        private readonly Dictionary<CellRef, GameObject> _playerLockedTileGos = new Dictionary<CellRef, GameObject>();
        private readonly Dictionary<CellRef, Renderer> _playerBorders = new Dictionary<CellRef, Renderer>();
        private GameObject _capturedFlagL;
        private GameObject _capturedFlagR;
        private Quaternion _capturedFlagLRestRot = Quaternion.identity;
        private Quaternion _capturedFlagRRestRot = Quaternion.identity;
        private bool _capturedFlagActive;

        private readonly Dictionary<string, List<UnitVisual>> _unitPoolByKey = new Dictionary<string, List<UnitVisual>>(StringComparer.Ordinal);
        private readonly List<UnitVisual> _activeUnits = new List<UnitVisual>();
        private readonly Dictionary<int, UnitVisual> _unitsById = new Dictionary<int, UnitVisual>();
        private readonly Dictionary<int, Vector3> _unitTargetPos = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, float> _unitShakeTimer = new Dictionary<int, float>();
        private readonly Dictionary<int, bool> _unitDead = new Dictionary<int, bool>();

        private readonly List<ActiveLineEffect> _linePool = new List<ActiveLineEffect>();
        private readonly ActiveProjectile[] _projectiles = new ActiveProjectile[MaxProjectiles];
        private readonly ActiveParticle[] _particles = new ActiveParticle[MaxParticles];
        private readonly List<ActiveMergeSlide> _mergeSlides = new List<ActiveMergeSlide>(4);

        private UnitVisual _dragGhost;
        private Vector3 _lastDragGhostPos;
        private bool _hasLastDragGhostPos;
        private FortVisual _fortVisual;
        private float _lastAspect = -1f;
        private const float BattleViewShift = 1.35f;
        private const float ResultViewShift = 2.6f; // on top of the battle shift: survivors stand below the banner
        private float _battleView;
        private float _battleViewTarget;
        private float _animClock;
        private int _aliveParticles;
        private bool _usesModelCells;

        public Camera Camera { get { return _camera; } }
        public FortVisual FortVisual { get { return _fortVisual; } }
        public int ActiveUnitCount { get { return _activeUnits.Count; } }
        public int PooledUnitCount
        {
            get
            {
                int total = 0;
                foreach (KeyValuePair<string, List<UnitVisual>> kv in _unitPoolByKey)
                {
                    total += kv.Value.Count;
                }
                return total;
            }
        }
        public int AliveParticleCount { get { return _aliveParticles; } }
        public int ActiveMergeCount { get { return _mergeSlides.Count; } }

        public BoardView3D(Transform parent, IUnitVisualFactory unitFactory = null, IFortVisualFactory fortFactory = null)
        {
            _unitFactory = unitFactory ?? new ModelUnitFactory();
            _fortFactory = fortFactory ?? new ModelFortFactory();

            _root = new GameObject("BoardWorld3D");
            _root.transform.SetParent(parent, false);

            // Orthographic camera pitched at 42 deg so back-row faces remain clearly visible.
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_root.transform, false);
            _camera = camGo.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = SkyBgColor;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 100f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            UpdateCameraFraming((float)Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height));

            // Single warm key light from upper left with soft shadow.
            var lightGo = new GameObject("DirectionalLight");
            lightGo.transform.SetParent(_root.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            _sun = lightGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = WarmSunColor;
            _sun.intensity = 1.15f;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.55f;

            _playfieldGroup = new GameObject("Playfield");
            _playfieldGroup.transform.SetParent(_root.transform, false);

            BuildGroundAndTiles();
            BuildEnvironmentProps();
            BuildLinePool(8);
            BuildProjectilePool();
            BuildParticlePool();
        }

        public bool IsPlayfieldVisible { get { return _playfieldGroup.activeSelf; } }

        /// <summary>Finishes a running camera glide at once (still pictures, tests).</summary>
        public void SnapCamera()
        {
            _battleView = _battleViewTarget;
            ApplyCamera();
        }

        public void SetPlayfieldVisible(bool visible)
        {
            _playfieldGroup.SetActive(visible);
        }

        public void UpdateCameraFraming(float aspect)
        {
            float safeAspect = Mathf.Clamp(aspect, 0.35f, 1.8f);
            if (Mathf.Abs(safeAspect - _lastAspect) < 0.001f)
            {
                return;
            }
            _lastAspect = safeAspect;
            ApplyCamera();
        }

        /// <summary>In battle there is no tray, so the scene glides down and the free room goes above the fort.</summary>
        public void SetBattleView(bool on, bool instant, bool result = false)
        {
            _battleViewTarget = !on ? 0f : result ? 2f : 1f;
            if (instant)
            {
                _battleView = _battleViewTarget;
                ApplyCamera();
            }
        }

        private void TickCamera(float dt)
        {
            if (Mathf.Approximately(_battleView, _battleViewTarget))
            {
                return;
            }
            _battleView = Mathf.MoveTowards(_battleView, _battleViewTarget, dt / 0.45f);
            ApplyCamera();
        }

        private void ApplyCamera()
        {
            float safeAspect = _lastAspect > 0f ? _lastAspect : 0.46f;
            // 50 degrees: a front-row figure must not hide the one behind it.
            Quaternion rot = Quaternion.Euler(50f, 0f, 0f);
            Vector3 target = new Vector3(0f, 0f, -0.10f);
            _camera.transform.rotation = rot;
            _camera.transform.position = target - (rot * Vector3.forward) * 26f
                + (rot * Vector3.up) * (BattleViewShift * Mathf.SmoothStep(0f, 1f, _battleView) + ResultViewShift * Mathf.SmoothStep(0f, 1f, _battleView - 1f));
            // Fills height between top bar and bottom tray on 9:19.5, 9:16, and 3:4.
            _camera.orthographicSize = Mathf.Max(6.85f, 3.20f / safeAspect);
        }

        public Vector3 GetEnemySlotPosition(int slot)
        {
            int row = BoardGeometry.RowOf(slot);
            int col = BoardGeometry.ColOf(slot);
            float x = (col - 1.5f) * CellSpacingX;
            float z = row == 0 ? EnemyFrontZ : EnemyRearZ;
            return new Vector3(x, 0f, z);
        }

        public Vector3 GetPlayerCellPosition(CellRef cell)
        {
            if (cell.Kind == CellKind.Board)
            {
                int row = BoardGeometry.RowOf(cell.Index);
                int col = BoardGeometry.ColOf(cell.Index);
                float x = (col - 1.5f) * CellSpacingX;
                float z = row == 0 ? PlayerFrontZ : PlayerRearZ;
                return new Vector3(x, 0f, z);
            }
            float rx = (cell.Index == 0 ? -0.5f : 0.5f) * ReserveSpacingX;
            return new Vector3(rx, 0f, ReserveZ);
        }

        public Vector3 GetFortPosition()
        {
            return new Vector3(0f, 0f, FortZ);
        }

        public Vector3 GetFortSpirePosition(int sealIndex)
        {
            if (sealIndex == 0)
            {
                return new Vector3(-1.76f, 2.24f, FortZ - 0.66f);
            }
            return new Vector3(1.76f, 2.24f, FortZ - 0.66f);
        }

        public Vector3 GetSiegeStandPosition(int survivorIndex, int survivorCount)
        {
            int count = Mathf.Max(1, survivorCount);
            int row = survivorIndex >= 4 ? 1 : 0;
            int colIdx = survivorIndex >= 4 ? (survivorIndex - 4) : survivorIndex;
            int rowCount = row == 0 ? Mathf.Min(4, count) : Mathf.Max(1, count - 4);
            float spacing = Mathf.Min(1.30f, 4.6f / Mathf.Max(1, rowCount));
            float x = (colIdx - (rowCount - 1) * 0.5f) * spacing;
            float z = FortZ - 1.85f - row * 1.42f;
            return new Vector3(x, 0f, z);
        }

        public bool ScreenPointToCell(Vector2 screenPos, out CellRef cell)
        {
            Ray ray = _camera.ScreenPointToRay(screenPos);
            var ground = new Plane(Vector3.up, Vector3.zero);
            float enter;
            if (!ground.Raycast(ray, out enter))
            {
                cell = default(CellRef);
                return false;
            }
            Vector3 hit = ray.GetPoint(enter);
            float halfW = CellSpacingX * 0.5f;
            float halfD = CellSpacingZ * 0.5f;

            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                CellRef c = CellRef.Board(s);
                Vector3 pos = GetPlayerCellPosition(c);
                if (Mathf.Abs(hit.x - pos.x) <= halfW && Mathf.Abs(hit.z - pos.z) <= halfD)
                {
                    cell = c;
                    return true;
                }
            }

            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                Vector3 pos = GetPlayerCellPosition(c);
                if (Mathf.Abs(hit.x - pos.x) <= halfW && Mathf.Abs(hit.z - pos.z) <= halfD)
                {
                    cell = c;
                    return true;
                }
            }

            cell = default(CellRef);
            return false;
        }

        public bool ScreenPointToUnitId(Vector2 screenPos, out int unitId)
        {
            Ray ray = _camera.ScreenPointToRay(screenPos);
            var plane = new Plane(Vector3.up, new Vector3(0f, 0.5f, 0f));
            float enter;
            if (!plane.Raycast(ray, out enter))
            {
                unitId = -1;
                return false;
            }
            Vector3 hit = ray.GetPoint(enter);
            float bestDistSq = 0.72f * 0.72f;
            int bestId = -1;
            for (int i = 0; i < _activeUnits.Count; i++)
            {
                UnitVisual v = _activeUnits[i];
                if (!v.Root.activeSelf || v.Dying)
                {
                    continue;
                }
                Vector3 p = v.Root.transform.position;
                float dx = hit.x - p.x;
                float dz = hit.z - p.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestId = v.VisualId;
                }
            }
            unitId = bestId;
            return bestId >= 0;
        }

        public Vector3 ScreenPointToBoardPlane(Vector2 screenPos, float heightOffset)
        {
            Ray ray = _camera.ScreenPointToRay(screenPos);
            var plane = new Plane(Vector3.up, new Vector3(0f, heightOffset, 0f));
            float enter;
            if (plane.Raycast(ray, out enter))
            {
                return ray.GetPoint(enter);
            }
            return new Vector3(0f, heightOffset, 0f);
        }

        public void SetPlayerCellHighlight(CellRef cell, CellHighlight highlight)
        {
            Renderer[] tiles;
            if (!_playerTileRenderers.TryGetValue(cell, out tiles))
            {
                return;
            }
            Renderer border;
            _playerBorders.TryGetValue(cell, out border);

            if (_usesModelCells)
            {
                GameObject openGo;
                GameObject lockedGo;
                bool hasLocked = _playerLockedTileGos.TryGetValue(cell, out lockedGo) && lockedGo != null;
                bool hasOpen = _playerOpenTileGos.TryGetValue(cell, out openGo) && openGo != null;

                if (highlight == CellHighlight.Closed && hasLocked)
                {
                    if (hasOpen) openGo.SetActive(false);
                    lockedGo.SetActive(true);
                    return;
                }

                if (hasLocked) lockedGo.SetActive(false);
                if (hasOpen) openGo.SetActive(true);

                switch (highlight)
                {
                    case CellHighlight.Closed:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, ClosedTileTint, 0f, 0.70f);
                        break;
                    case CellHighlight.Open:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, Color.white, 0f, 0f);
                        break;
                    case CellHighlight.Legal:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, LegalTileTint, 0.08f, 0f);
                        break;
                    case CellHighlight.Match:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, MatchTileTint, 0.16f, 0f);
                        break;
                    case CellHighlight.Selected:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, SelectedTileTint, 0.06f, 0f);
                        break;
                    default:
                        ToyMaterialLibrary.ApplyBlockToMany(tiles, Color.white, 0f, 0f);
                        break;
                }
                return;
            }

            if (tiles.Length == 0 || tiles[0] == null)
            {
                return;
            }
            Renderer tile = tiles[0];
            switch (highlight)
            {
                case CellHighlight.Closed:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.42f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.30f);
                    break;
                case CellHighlight.Open:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.74f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.45f);
                    break;
                case CellHighlight.Legal:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.90f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.18f);
                    break;
                case CellHighlight.Match:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.98f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.04f);
                    break;
                case CellHighlight.Selected:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.60f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.05f);
                    break;
                default:
                    tile.sharedMaterial = GreyMaterialFactory.GetLit(0.70f);
                    if (border != null) border.sharedMaterial = GreyMaterialFactory.GetUnlit(0.40f);
                    break;
            }
        }

        public void ResetPlayerHighlights(NodeDef node)
        {
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                bool open = node != null && BoardGeometry.IsSlotOpen(node.Level, node.Slots, s);
                SetPlayerCellHighlight(CellRef.Board(s), open ? CellHighlight.Open : CellHighlight.Closed);
            }
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                SetPlayerCellHighlight(CellRef.Reserve(r), CellHighlight.Open);
            }
        }

        /// <summary>During Field, Siege, and Result all 8 board cells are playable by rule, so none look locked.</summary>
        public void ResetPlayerHighlightsForBattle()
        {
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                SetPlayerCellHighlight(CellRef.Board(s), CellHighlight.Open);
            }
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                SetPlayerCellHighlight(CellRef.Reserve(r), CellHighlight.Open);
            }
        }

        public void SetFort(FortRule rule)
        {
            if (_fortVisual == null)
            {
                _fortVisual = _fortFactory.Create(_playfieldGroup.transform, rule);
                _fortVisual.Root.transform.position = GetFortPosition();
            }
            else
            {
                _fortFactory.Configure(_fortVisual, rule);
                _fortVisual.Root.transform.position = GetFortPosition();
            }
            EnsureCapturedFlags(_fortVisual);
            SetCapturedFlagVisible(_fortVisual, false);
            _fortVisual.Root.SetActive(true);
        }

        public void HideFort()
        {
            if (_fortVisual != null)
            {
                _fortVisual.Root.SetActive(false);
            }
        }

        public void SetFortPreferredFaction(Faction? preferred)
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            _fortVisual.PreferredFaction = preferred;

            if (_fortVisual.Rule == FortRule.RUNE)
            {
                bool isEmber = preferred == Faction.Ember;
                bool isGrove = preferred == Faction.Grove;
                bool isFrost = preferred == Faction.Frost;
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.GemEmberRenderers, isEmber ? Color.white : DimGemTint, isEmber ? 0.22f : 0f, isEmber ? 0f : 0.22f);
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.GemGroveRenderers, isGrove ? Color.white : DimGemTint, isGrove ? 0.22f : 0f, isGrove ? 0f : 0.22f);
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.GemFrostRenderers, isFrost ? Color.white : DimGemTint, isFrost ? 0.22f : 0f, isFrost ? 0f : 0.22f);
                if (_fortVisual.GemEmber != null) _fortVisual.GemEmber.localScale = Vector3.one * (isEmber ? 1.32f : 1.12f);
                if (_fortVisual.GemGrove != null) _fortVisual.GemGrove.localScale = Vector3.one * (isGrove ? 1.32f : 1.12f);
                if (_fortVisual.GemFrost != null) _fortVisual.GemFrost.localScale = Vector3.one * (isFrost ? 1.32f : 1.12f);
            }
            else if (_fortVisual.Rule == FortRule.CRYSTAL && _fortVisual.CrystalRenderers != null)
            {
                int activeIdx = preferred.HasValue ? (int)preferred.Value : -1;
                for (int i = 0; i < _fortVisual.CrystalRenderers.Length; i++)
                {
                    bool active = i == activeIdx;
                    ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.CrystalRenderers[i], active ? Color.white : DimGemTint, active ? 0.22f : 0f, active ? 0f : 0.22f);
                }
            }
        }

        public void TriggerSiegeContribution(int sealIndex, bool reducedMotion)
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            if (_fortVisual.Rule == FortRule.TWIN)
            {
                if (sealIndex == 0) _fortVisual.LeftSealPulseTimer = 0.26f;
                else _fortVisual.RightSealPulseTimer = 0.26f;
                if (!reducedMotion)
                {
                    SpawnBurst(GetFortSpirePosition(sealIndex), ParticleKind.Spark, 3);
                }
            }
            else
            {
                _fortVisual.SealPulseTimer = 0.26f;
                if (!reducedMotion)
                {
                    SpawnBurst(GetFortPosition() + new Vector3(0f, 2.2f, -0.7f), ParticleKind.Spark, 3);
                }
            }
        }

        public void TriggerSiegeRegrowth()
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            _fortVisual.RegrowthTimer = 0.35f;
            SpawnBurst(GetFortPosition() + new Vector3(0f, 2.5f, -0.7f), ParticleKind.Leaf, 4);
        }

        public void TriggerSiegeVictory(bool reducedMotion)
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            _fortVisual.DoorsOpening = true;
            _fortVisual.FlagCaptured = true;
            if (reducedMotion)
            {
                _fortVisual.DoorOpenAmount = 1f;
                ApplyFortDoors(_fortVisual, 1f);
            }
            SetCapturedFlagVisible(_fortVisual, true);
            if (_fortVisual.FlagRenderers != null)
            {
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.FlagRenderers, CapturedFlagTint, 0.12f, 0f);
            }
            if (!reducedMotion)
            {
                SpawnBurst(GetFortPosition() + new Vector3(0f, 1.5f, -0.5f), ParticleKind.Spark, 10);
            }
        }

        public void SetFortClosedForLoss()
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }
            _fortVisual.DoorsOpening = false;
            _fortVisual.DoorOpenAmount = 0f;
            _fortVisual.FlagCaptured = false;
            ApplyFortDoors(_fortVisual, 0f);
            SetCapturedFlagVisible(_fortVisual, false);
            if (_fortVisual.FlagRenderers != null)
            {
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.FlagRenderers, Color.white, 0f, 0f);
            }
        }

        private void EnsureCapturedFlags(FortVisual fv)
        {
            Transform left = fv != null && fv.UsesModel ? fv.Flag : null;
            Transform right = fv != null && fv.UsesModel ? fv.FlagR : null;
            Mesh mesh = ToyMaterialLibrary.GetPlayerBannerMesh(fv != null && fv.Rule == FortRule.GATE);
            _capturedFlagL = PlaceCapturedFlag(_capturedFlagL, "PlayerCapturedFlag_L", left, mesh, ref _capturedFlagLRestRot);
            _capturedFlagR = PlaceCapturedFlag(_capturedFlagR, "PlayerCapturedFlag_R", right, mesh, ref _capturedFlagRRestRot);
        }

        /// <summary>The two banners are made once and moved from fort to fort.</summary>
        private GameObject PlaceCapturedFlag(GameObject go, string name, Transform source, Mesh mesh, ref Quaternion restRot)
        {
            if (source == null || source.parent == null)
            {
                if (go != null)
                {
                    go.transform.SetParent(_root.transform, false);
                    go.SetActive(false);
                }
                return go;
            }
            if (go == null)
            {
                go = new GameObject(name);
                go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ToyMaterialLibrary.SharedMaterial;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.transform.SetParent(source.parent, false);
            go.transform.localPosition = source.localPosition;
            go.transform.localRotation = source.localRotation;
            go.transform.localScale = source.localScale;
            go.SetActive(false);
            restRot = source.localRotation;
            return go;
        }

        private void SetCapturedFlagVisible(FortVisual fv, bool visible)
        {
            _capturedFlagActive = visible;
            bool showCaptured = visible && (_capturedFlagL != null || _capturedFlagR != null);
            if (fv != null && fv.FlagRenderers != null)
            {
                for (int i = 0; i < fv.FlagRenderers.Length; i++)
                {
                    if (fv.FlagRenderers[i] != null)
                    {
                        fv.FlagRenderers[i].enabled = !showCaptured;
                    }
                }
            }
            if (_capturedFlagL != null) _capturedFlagL.SetActive(showCaptured && fv != null && fv.Flag != null);
            if (_capturedFlagR != null) _capturedFlagR.SetActive(showCaptured && fv != null && fv.FlagR != null);
        }

        public void ClearUnits()
        {
            for (int i = 0; i < _activeUnits.Count; i++)
            {
                ReturnUnitToPool(_activeUnits[i]);
            }
            _activeUnits.Clear();
            _unitsById.Clear();
            _unitTargetPos.Clear();
            _unitShakeTimer.Clear();
            _unitDead.Clear();
        }

        public UnitVisual ShowUnit(int id, UnitDef unit, int tier, TeamSide side, Vector3 worldPos, bool dead = false)
        {
            string desiredKey = unit != null ? unit.Id : "__grey__";
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                if (!string.Equals(v.ModelKey, desiredKey, StringComparison.Ordinal) && v.UsesModel)
                {
                    // Swap pooled model if unit ID changed under same squad ID.
                    _activeUnits.Remove(v);
                    ReturnUnitToPool(v);
                    v = RentUnit(desiredKey, unit, tier, side);
                    _activeUnits.Add(v);
                    _unitsById[id] = v;
                }
                else
                {
                    _unitFactory.Configure(v, unit, tier, side);
                }
            }
            else
            {
                v = RentUnit(desiredKey, unit, tier, side);
                _activeUnits.Add(v);
                _unitsById[id] = v;
            }

            v.VisualId = id;
            v.Root.SetActive(!dead);
            v.Root.transform.position = worldPos;
            _unitTargetPos[id] = worldPos;
            _unitDead[id] = dead;
            return v;
        }

        public bool TryGetUnitVisual(int id, out UnitVisual visual)
        {
            return _unitsById.TryGetValue(id, out visual);
        }

        public void SetUnitTargetPosition(int id, Vector3 worldPos, bool instant)
        {
            _unitTargetPos[id] = worldPos;
            UnitVisual v;
            if (instant && _unitsById.TryGetValue(id, out v))
            {
                v.Root.transform.position = worldPos;
            }
        }

        public void SetUnitAlive(int id, bool alive)
        {
            _unitDead[id] = !alive;
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                if (alive)
                {
                    v.Dying = false;
                    v.DeathTimer = 0f;
                    v.GreyAmount = 0f;
                    v.Root.SetActive(true);
                }
                else if (v.UsesModel && v.Root.activeSelf && !v.Dying)
                {
                    // Play defeated tip-over + grey + sink animation (no blood).
                    v.Dying = true;
                    v.DeathTimer = 0.48f;
                }
                else if (!v.UsesModel)
                {
                    v.Root.SetActive(false);
                }
            }
        }

        public void TriggerUnitShake(int id, bool reducedMotion)
        {
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                v.FlashTimer = 0.08f;
                if (!reducedMotion)
                {
                    v.SquashTimer = Mathf.Max(v.SquashTimer, 0.10f);
                }
            }
            if (reducedMotion)
            {
                return;
            }
            _unitShakeTimer[id] = 0.14f;
        }

        public void TriggerUnitHit(int targetId, Vector3 fromPos, bool reducedMotion)
        {
            UnitVisual v;
            if (!_unitsById.TryGetValue(targetId, out v))
            {
                return;
            }
            v.FlashTimer = 0.08f;
            if (!reducedMotion)
            {
                v.SquashTimer = Mathf.Max(v.SquashTimer, 0.11f);
                Vector3 dir = v.Root.transform.position - fromPos;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
                v.KnockbackDir = dir.normalized;
                v.KnockbackTimer = 0.16f;
                SpawnBurst(v.Root.transform.position + Vector3.up * 0.65f, ParticleKind.Spark, 2);
            }
        }

        public void TriggerUnitAttackLunge(int attackerId, Vector3 targetPos, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            UnitVisual v;
            if (!_unitsById.TryGetValue(attackerId, out v))
            {
                return;
            }
            Vector3 dir = targetPos - v.Root.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = v.Side == TeamSide.Player ? Vector3.forward : Vector3.back;
            v.LungeDir = dir.normalized;
            v.LungeTimer = 0.22f;
        }

        public void TriggerUnitHop(int id, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                v.HopTimer = 0.26f;
                SpawnBurst(v.Root.transform.position + Vector3.up * 0.05f, ParticleKind.Dust, 2);
            }
        }

        public void TriggerDropSquash(int id, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            UnitVisual v;
            if (_unitsById.TryGetValue(id, out v))
            {
                v.SquashTimer = 0.12f;
                SpawnBurst(v.Root.transform.position + Vector3.up * 0.05f, ParticleKind.Dust, 3);
            }
        }

        public void TriggerMergePop(int targetId, Vector3 fromPos, UnitDef unit, int newTier, bool reducedMotion)
        {
            UnitVisual v;
            if (_unitsById.TryGetValue(targetId, out v))
            {
                if (!reducedMotion)
                {
                    v.PopTimer = 0.22f;
                    Vector3 targetPos = v.Root.transform.position;
                    SpawnBurst(targetPos + Vector3.up * 0.7f, ParticleKind.Spark, 6);

                    if (unit != null)
                    {
                        UnitVisual slideVis = RentUnit(unit.Id, unit, Mathf.Max(1, newTier - 1), TeamSide.Player);
                        slideVis.Root.SetActive(true);
                        slideVis.Root.transform.position = fromPos;
                        _mergeSlides.Add(new ActiveMergeSlide
                        {
                            Visual = slideVis,
                            Start = fromPos,
                            End = targetPos,
                            Elapsed = 0f,
                            Duration = 0.18f,
                            TargetUnitId = targetId,
                            Active = true
                        });
                    }
                }
            }
        }

        public void TriggerHealEffect(Vector3 targetPos, bool reducedMotion)
        {
            int count = reducedMotion ? 1 : 4;
            SpawnRisingChips(targetPos + Vector3.up * 0.55f, ParticleKind.Leaf, count);
        }

        public void TriggerShieldEffect(Vector3 targetPos, bool reducedMotion)
        {
            int count = reducedMotion ? 1 : 3;
            SpawnRisingChips(targetPos + Vector3.up * 0.65f, ParticleKind.IceChip, count);
        }

        public void ShowDragGhost(UnitDef unit, int tier, Vector3 worldPos)
        {
            string desiredKey = unit != null ? unit.Id : "__grey__";
            if (_dragGhost == null || (!string.Equals(_dragGhost.ModelKey, desiredKey, StringComparison.Ordinal) && _dragGhost.UsesModel))
            {
                if (_dragGhost != null)
                {
                    UnityEngine.Object.Destroy(_dragGhost.Root);
                }
                _dragGhost = _unitFactory.Create(_playfieldGroup.transform, unit, tier, TeamSide.Player);
                _dragGhost.Root.name = "DragGhost";
            }
            else
            {
                _unitFactory.Configure(_dragGhost, unit, tier, TeamSide.Player);
            }

            if (_hasLastDragGhostPos)
            {
                Vector3 delta = worldPos - _lastDragGhostPos;
                _dragGhost.DragTiltZ = Mathf.Clamp(-delta.x * 160f, -18f, 18f);
                _dragGhost.DragTiltX = Mathf.Clamp(delta.z * 120f, -14f, 14f);
            }
            _lastDragGhostPos = worldPos;
            _hasLastDragGhostPos = true;

            _dragGhost.Lifted = true;
            _dragGhost.Root.SetActive(true);
            _dragGhost.Root.transform.position = worldPos;
            if (_dragGhost.ModelRoot != null)
            {
                _dragGhost.ModelRoot.localRotation = Quaternion.Euler(_dragGhost.DragTiltX, 0f, _dragGhost.DragTiltZ);
            }
        }

        public void HideDragGhost()
        {
            _hasLastDragGhostPos = false;
            if (_dragGhost != null)
            {
                _dragGhost.Lifted = false;
                _dragGhost.Root.SetActive(false);
            }
        }

        public void SpawnProjectile(Vector3 start, Vector3 end, ProjectileKind kind, float duration = 0.28f)
        {
            ActiveProjectile slot = null;
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (!_projectiles[i].Active)
                {
                    slot = _projectiles[i];
                    break;
                }
            }
            if (slot == null)
            {
                slot = _projectiles[0];
            }

            slot.Filter.sharedMesh = GetProjectileMesh(kind);
            slot.Start = start + Vector3.up * 0.72f;
            slot.End = end + Vector3.up * 0.65f;
            slot.ArcHeight = kind == ProjectileKind.Arrow ? 0.55f : 0.28f;
            slot.Elapsed = 0f;
            slot.Duration = Mathf.Max(0.08f, duration);
            slot.Active = true;
            slot.Root.transform.position = slot.Start;
            slot.Root.SetActive(true);
        }

        public void SpawnLine(Vector3 start, Vector3 end, bool bright, float duration = 0.30f)
        {
            // Prefer crisp 3D projectile orbs/bolts over black lines.
            SpawnProjectile(start, end, bright ? ProjectileKind.OrbGold : ProjectileKind.OrbEmber, Mathf.Clamp(duration, 0.14f, 0.32f));
        }

        public void SpawnBurst(Vector3 origin, ParticleKind kind, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ActiveParticle p = GetFreeParticle();
                if (p == null)
                {
                    return;
                }
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.4f, 0.4f);
                float speed = kind == ParticleKind.Dust ? 0.9f : UnityEngine.Random.Range(1.2f, 2.4f);
                p.Filter.sharedMesh = GetParticleMesh(kind);
                p.Position = origin;
                p.Velocity = new Vector3(Mathf.Cos(angle) * speed, kind == ParticleKind.Dust ? 0.65f : UnityEngine.Random.Range(1.4f, 2.8f), Mathf.Sin(angle) * speed);
                p.Gravity = kind == ParticleKind.Dust ? 1.2f : 5.5f;
                p.Elapsed = 0f;
                p.Duration = kind == ParticleKind.Dust ? 0.32f : 0.42f;
                p.StartScale = kind == ParticleKind.Spark ? 1.0f : 0.9f;
                p.Active = true;
                p.Root.transform.position = origin;
                p.Root.transform.localScale = Vector3.one * p.StartScale;
                p.Root.SetActive(true);
                _aliveParticles++;
            }
        }

        private void SpawnRisingChips(Vector3 origin, ParticleKind kind, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ActiveParticle p = GetFreeParticle();
                if (p == null)
                {
                    return;
                }
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f;
                p.Filter.sharedMesh = GetParticleMesh(kind);
                p.Position = origin + new Vector3(Mathf.Cos(angle) * 0.24f, i * 0.08f, Mathf.Sin(angle) * 0.24f);
                p.Velocity = new Vector3(Mathf.Cos(angle) * 0.18f, 1.35f, Mathf.Sin(angle) * 0.18f);
                p.Gravity = -0.25f;
                p.Elapsed = 0f;
                p.Duration = 0.52f;
                p.StartScale = 1.15f;
                p.Active = true;
                p.Root.transform.position = p.Position;
                p.Root.transform.localScale = Vector3.one * p.StartScale;
                p.Root.SetActive(true);
                _aliveParticles++;
            }
        }

        public void ClearLines()
        {
            for (int i = 0; i < _linePool.Count; i++)
            {
                _linePool[i].Renderer.enabled = false;
                _linePool[i].Remaining = 0f;
            }
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (_projectiles[i] != null && _projectiles[i].Active)
                {
                    _projectiles[i].Active = false;
                    _projectiles[i].Root.SetActive(false);
                }
            }
            for (int i = 0; i < MaxParticles; i++)
            {
                if (_particles[i] != null && _particles[i].Active)
                {
                    _particles[i].Active = false;
                    _particles[i].Root.SetActive(false);
                }
            }
            _aliveParticles = 0;
            for (int i = _mergeSlides.Count - 1; i >= 0; i--)
            {
                ReturnUnitToPool(_mergeSlides[i].Visual);
            }
            _mergeSlides.Clear();
        }

        public void TickAnimations(float dt, bool reducedMotion)
        {
            TickCamera(dt);
            _animClock += dt;

            for (int i = 0; i < _activeUnits.Count; i++)
            {
                UnitVisual v = _activeUnits[i];
                if (!v.Root.activeSelf)
                {
                    continue;
                }
                int id = v.VisualId;

                Vector3 target;
                if (_unitTargetPos.TryGetValue(id, out target))
                {
                    if (reducedMotion)
                    {
                        v.Root.transform.position = target;
                    }
                    else
                    {
                        v.Root.transform.position = Vector3.Lerp(v.Root.transform.position, target, Mathf.Clamp01(dt * 12f));
                    }
                }

                if (v.UsesModel)
                {
                    TickModelUnitAnimation(v, dt, reducedMotion);
                }
                else
                {
                    float shake;
                    if (_unitShakeTimer.TryGetValue(id, out shake) && shake > 0f)
                    {
                        shake -= dt;
                        _unitShakeTimer[id] = shake;
                        float offset = (!reducedMotion && shake > 0f) ? Mathf.Sin(shake * 55f) * 0.09f : 0f;
                        v.Body.transform.localPosition = new Vector3(offset, v.Body.transform.localPosition.y, 0f);
                    }
                }
            }

            TickMergeSlides(dt);
            TickFortAnimation(dt, reducedMotion);
            TickProjectiles(dt);
            TickParticles(dt);

            for (int i = 0; i < _linePool.Count; i++)
            {
                ActiveLineEffect fx = _linePool[i];
                if (!fx.Renderer.enabled)
                {
                    continue;
                }
                fx.Remaining -= dt;
                if (fx.Remaining <= 0f)
                {
                    fx.Renderer.enabled = false;
                }
            }
        }

        private void TickModelUnitAnimation(UnitVisual v, float dt, bool reducedMotion)
        {
            Transform mr = v.ModelRoot;
            if (mr == null)
            {
                return;
            }

            float baseYaw = v.Side == TeamSide.Player ? 0f : 180f;
            float baseScale = v.BaseScale;

            // Hit feedback: warm tint of at most 0.12 (never whitening / see-through).
            float hitTint = 0f;
            if (v.FlashTimer > 0f)
            {
                v.FlashTimer = Mathf.Max(0f, v.FlashTimer - dt);
                hitTint = MaxHitTint * (v.FlashTimer / 0.08f);
            }

            // Dying sequence: grey out, tip over, sink gently (no blood).
            if (v.Dying)
            {
                v.DeathTimer -= dt;
                float prog = 1f - Mathf.Clamp01(v.DeathTimer / 0.48f);
                v.GreyAmount = prog;
                if (reducedMotion)
                {
                    mr.localPosition = Vector3.zero;
                    mr.localRotation = Quaternion.Euler(0f, baseYaw, 0f);
                }
                else
                {
                    float tip = Mathf.SmoothStep(0f, 82f, prog);
                    float sink = -0.45f * prog * prog;
                    mr.localPosition = new Vector3(0f, sink, 0f);
                    mr.localRotation = Quaternion.Euler(-tip, baseYaw, 0f);
                }
                ApplyUnitShaderState(v, hitTint, v.GreyAmount);
                if (v.DeathTimer <= 0f)
                {
                    v.Dying = false;
                    v.Root.SetActive(false);
                }
                return;
            }

            ApplyUnitShaderState(v, hitTint, v.GreyAmount);

            if (reducedMotion)
            {
                mr.localPosition = Vector3.zero;
                mr.localRotation = Quaternion.Euler(0f, baseYaw, 0f);
                mr.localScale = Vector3.one * baseScale;
                if (v.BodyPart != null) v.BodyPart.localScale = v.BodyRestScale;
                if (v.HeadPart != null) v.HeadPart.localRotation = v.HeadRestRot;
                if (v.ArmRPart != null) v.ArmRPart.localRotation = v.ArmRRestRot;
                if (v.CapePart != null) v.CapePart.localRotation = v.CapeRestRot;
                if (v.WingsPart != null) v.WingsPart.localRotation = v.WingsRestRot;
                return;
            }

            Vector3 localOffset = Vector3.zero;
            Vector3 scaleMul = Vector3.one;
            float pitchOffset = 0f;
            float armSwing = 0f;

            // Drop squash (120 ms)
            if (v.SquashTimer > 0f)
            {
                v.SquashTimer = Mathf.Max(0f, v.SquashTimer - dt);
                float t = v.SquashTimer / 0.12f;
                float s = Mathf.Sin(t * Mathf.PI);
                scaleMul.x *= 1f + 0.16f * s;
                scaleMul.z *= 1f + 0.16f * s;
                scaleMul.y *= 1f - 0.20f * s;
            }

            // Merge pop (220 ms)
            if (v.PopTimer > 0f)
            {
                v.PopTimer = Mathf.Max(0f, v.PopTimer - dt);
                float t = v.PopTimer / 0.22f;
                float pop = Mathf.Sin(t * Mathf.PI) * 0.28f;
                scaleMul *= 1f + pop;
            }

            // Step hop (260 ms)
            if (v.HopTimer > 0f)
            {
                v.HopTimer = Mathf.Max(0f, v.HopTimer - dt);
                float t = 1f - (v.HopTimer / 0.26f);
                localOffset.y += Mathf.Sin(t * Mathf.PI) * 0.36f;
            }

            // Melee lunge + arm swing (220 ms)
            if (v.LungeTimer > 0f)
            {
                v.LungeTimer = Mathf.Max(0f, v.LungeTimer - dt);
                float t = 1f - (v.LungeTimer / 0.22f);
                float curve = Mathf.Sin(t * Mathf.PI);
                localOffset += v.LungeDir * (0.36f * curve);
                pitchOffset += 12f * curve;
                armSwing = -68f * curve;
            }

            // Small hit knock-back (160 ms)
            if (v.KnockbackTimer > 0f)
            {
                v.KnockbackTimer = Mathf.Max(0f, v.KnockbackTimer - dt);
                float t = v.KnockbackTimer / 0.16f;
                localOffset += v.KnockbackDir * (0.18f * t);
                pitchOffset -= 10f * t;
            }

            // Idle breathing, head sway, cape/wings flutter (phase by ID).
            float phase = v.VisualId * 1.37f;
            float breath = Mathf.Sin(_animClock * 2.7f + phase);
            float sway = Mathf.Sin(_animClock * 1.6f + phase * 0.8f);

            mr.localPosition = localOffset;
            mr.localRotation = Quaternion.Euler(pitchOffset, baseYaw, 0f);
            mr.localScale = scaleMul * baseScale;

            if (v.BodyPart != null)
            {
                v.BodyPart.localScale = new Vector3(
                    v.BodyRestScale.x * (1f - breath * 0.014f),
                    v.BodyRestScale.y * (1f + breath * 0.026f),
                    v.BodyRestScale.z * (1f - breath * 0.014f));
            }
            if (v.HeadPart != null)
            {
                v.HeadPart.localRotation = v.HeadRestRot * Quaternion.Euler(breath * 2.5f, sway * 4.5f, 0f);
            }
            if (v.ArmRPart != null)
            {
                v.ArmRPart.localRotation = v.ArmRRestRot * Quaternion.Euler(armSwing, 0f, 0f);
            }
            if (v.CapePart != null)
            {
                v.CapePart.localRotation = v.CapeRestRot * Quaternion.Euler(sway * 5.0f, 0f, 0f);
            }
            if (v.WingsPart != null)
            {
                float flap = Mathf.Sin(_animClock * 9.5f + phase) * 14f;
                v.WingsPart.localRotation = v.WingsRestRot * Quaternion.Euler(flap * 0.4f, 0f, flap * 0.35f);
            }
        }

        private void ApplyUnitShaderState(UnitVisual v, float hitTint, float grey)
        {
            if (Mathf.Abs(hitTint - v.LastAppliedFlash) < 0.005f
                && Mathf.Abs(grey - v.LastAppliedGrey) < 0.005f)
            {
                return;
            }
            v.LastAppliedFlash = hitTint;
            v.LastAppliedGrey = grey;

            // Warm subtle hit tint (<= 0.12 per channel), zero white flash.
            Color bodyTint = hitTint > 0.001f
                ? new Color(1.0f + hitTint, 1.0f - hitTint * 0.5f, 1.0f - hitTint, 1f)
                : Color.white;
            ToyMaterialLibrary.ApplyBlockToMany(v.AllRenderers, bodyTint, 0f, grey);
            if (v.Tier >= 4 && v.BaseRenderers != null)
            {
                ToyMaterialLibrary.ApplyBlockToMany(v.BaseRenderers, v.BaseTierTint, 0f, grey);
            }
            if (v.TeamRingRenderer != null)
            {
                ToyMaterialLibrary.ApplyBlock(v.TeamRingRenderer, v.BaseTierTint, 0f, grey);
            }
        }

        private void TickMergeSlides(float dt)
        {
            for (int i = _mergeSlides.Count - 1; i >= 0; i--)
            {
                ActiveMergeSlide ms = _mergeSlides[i];
                ms.Elapsed += dt;
                float t = Mathf.Clamp01(ms.Elapsed / ms.Duration);
                float ease = 1f - (1f - t) * (1f - t);
                ms.Visual.Root.transform.position = Vector3.Lerp(ms.Start, ms.End, ease) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.25f);
                if (ms.Visual.ModelRoot != null)
                {
                    ms.Visual.ModelRoot.localScale = Vector3.one * (1f - t * 0.35f);
                }
                if (t >= 1f)
                {
                    ReturnUnitToPool(ms.Visual);
                    _mergeSlides.RemoveAt(i);
                }
            }
        }

        private void TickFortAnimation(float dt, bool reducedMotion)
        {
            if (_fortVisual == null || !_fortVisual.UsesModel)
            {
                return;
            }

            // Gentle flag sway when not reduced motion.
            if (!reducedMotion)
            {
                float wave = Mathf.Sin(_animClock * 2.8f) * 8f;
                if (_fortVisual.Flag != null)
                {
                    _fortVisual.Flag.localRotation = _fortVisual.FlagRestRot * Quaternion.Euler(0f, wave, 0f);
                }
                if (_fortVisual.FlagR != null)
                {
                    _fortVisual.FlagR.localRotation = _fortVisual.FlagRRestRot * Quaternion.Euler(0f, -wave, 0f);
                }
                if (_capturedFlagActive)
                {
                    if (_capturedFlagL != null)
                    {
                        _capturedFlagL.transform.localRotation = _capturedFlagLRestRot * Quaternion.Euler(0f, wave, 0f);
                    }
                    if (_capturedFlagR != null)
                    {
                        _capturedFlagR.transform.localRotation = _capturedFlagRRestRot * Quaternion.Euler(0f, -wave, 0f);
                    }
                }
            }

            // Double doors swing open smoothly at siege end.
            if (_fortVisual.DoorsOpening && _fortVisual.DoorOpenAmount < 1f)
            {
                _fortVisual.DoorOpenAmount = Mathf.MoveTowards(_fortVisual.DoorOpenAmount, 1f, dt * 1.9f);
                ApplyFortDoors(_fortVisual, _fortVisual.DoorOpenAmount);
            }

            // Seal pulses on contribution.
            if (_fortVisual.SealPulseTimer > 0f)
            {
                _fortVisual.SealPulseTimer = Mathf.Max(0f, _fortVisual.SealPulseTimer - dt);
                float p = Mathf.Sin((_fortVisual.SealPulseTimer / 0.26f) * Mathf.PI);
                if (_fortVisual.Seal != null)
                {
                    _fortVisual.Seal.localScale = _fortVisual.SealRestScale * (1f + (reducedMotion ? 0f : 0.22f * p));
                }
                if (_fortVisual.Core != null)
                {
                    _fortVisual.Core.localScale = _fortVisual.CoreRestScale * (1f + (reducedMotion ? 0f : 0.20f * p));
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.SealRenderers, Color.white, p * 0.45f, 0f);
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.CoreRenderers, Color.white, p * 0.45f, 0f);
            }

            if (_fortVisual.LeftSealPulseTimer > 0f)
            {
                _fortVisual.LeftSealPulseTimer = Mathf.Max(0f, _fortVisual.LeftSealPulseTimer - dt);
                float p = Mathf.Sin((_fortVisual.LeftSealPulseTimer / 0.26f) * Mathf.PI);
                if (_fortVisual.SealL != null)
                {
                    _fortVisual.SealL.localScale = _fortVisual.SealLRestScale * (1f + (reducedMotion ? 0f : 0.22f * p));
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.SealLRenderers, Color.white, p * 0.45f, 0f);
            }

            if (_fortVisual.RightSealPulseTimer > 0f)
            {
                _fortVisual.RightSealPulseTimer = Mathf.Max(0f, _fortVisual.RightSealPulseTimer - dt);
                float p = Mathf.Sin((_fortVisual.RightSealPulseTimer / 0.26f) * Mathf.PI);
                if (_fortVisual.SealR != null)
                {
                    _fortVisual.SealR.localScale = _fortVisual.SealRRestScale * (1f + (reducedMotion ? 0f : 0.22f * p));
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.SealRRenderers, Color.white, p * 0.45f, 0f);
            }

            // Living fortress core regrowth pulse.
            if (_fortVisual.RegrowthTimer > 0f)
            {
                _fortVisual.RegrowthTimer = Mathf.Max(0f, _fortVisual.RegrowthTimer - dt);
                float p = Mathf.Sin((_fortVisual.RegrowthTimer / 0.35f) * Mathf.PI);
                if (_fortVisual.Core != null && !reducedMotion)
                {
                    _fortVisual.Core.localScale = _fortVisual.CoreRestScale * (1f + 0.30f * p);
                }
                ToyMaterialLibrary.ApplyBlockToMany(_fortVisual.CoreRenderers, new Color(0.75f, 1.0f, 0.72f, 1f), p * 0.35f, 0f);
            }

            // Crystal Sanctuary active crystal gentle bob.
            if (_fortVisual.Rule == FortRule.CRYSTAL && _fortVisual.Crystals != null && !reducedMotion)
            {
                int activeIdx = _fortVisual.PreferredFaction.HasValue ? (int)_fortVisual.PreferredFaction.Value : -1;
                for (int i = 0; i < _fortVisual.Crystals.Length; i++)
                {
                    Transform c = _fortVisual.Crystals[i];
                    if (c == null) continue;
                    float lift = i == activeIdx ? (0.16f + Mathf.Sin(_animClock * 4f) * 0.06f) : 0f;
                    c.localPosition = _fortVisual.CrystalRestPositions[i] + new Vector3(0f, lift, 0f);
                }
            }
        }

        private static void ApplyFortDoors(FortVisual fv, float openAmount)
        {
            float eased = openAmount * openAmount * (3f - 2f * openAmount);
            if (fv.DoorLeft != null)
            {
                fv.DoorLeft.localRotation = fv.DoorLeftRestRot * Quaternion.Euler(0f, 78f * eased, 0f);
            }
            if (fv.DoorRight != null)
            {
                fv.DoorRight.localRotation = fv.DoorRightRestRot * Quaternion.Euler(0f, -78f * eased, 0f);
            }
        }

        private void TickProjectiles(float dt)
        {
            for (int i = 0; i < MaxProjectiles; i++)
            {
                ActiveProjectile p = _projectiles[i];
                if (!p.Active)
                {
                    continue;
                }
                p.Elapsed += dt;
                float t = Mathf.Clamp01(p.Elapsed / p.Duration);
                Vector3 pos = Vector3.Lerp(p.Start, p.End, t);
                pos.y += Mathf.Sin(t * Mathf.PI) * p.ArcHeight;
                Vector3 dir = pos - p.Root.transform.position;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    p.Root.transform.rotation = Quaternion.LookRotation(dir.normalized);
                }
                p.Root.transform.position = pos;
                if (t >= 1f)
                {
                    p.Active = false;
                    p.Root.SetActive(false);
                }
            }
        }

        private void TickParticles(float dt)
        {
            for (int i = 0; i < MaxParticles; i++)
            {
                ActiveParticle p = _particles[i];
                if (!p.Active)
                {
                    continue;
                }
                p.Elapsed += dt;
                if (p.Elapsed >= p.Duration)
                {
                    p.Active = false;
                    p.Root.SetActive(false);
                    _aliveParticles = Mathf.Max(0, _aliveParticles - 1);
                    continue;
                }
                float t = p.Elapsed / p.Duration;
                p.Velocity.y -= p.Gravity * dt;
                p.Position += p.Velocity * dt;
                p.Root.transform.position = p.Position;
                p.Root.transform.localScale = Vector3.one * (p.StartScale * (1f - t * t));
            }
        }

        public void Dispose()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
        }

        private UnitVisual RentUnit(string modelKey, UnitDef unit, int tier, TeamSide side)
        {
            List<UnitVisual> list;
            if (_unitPoolByKey.TryGetValue(modelKey, out list) && list.Count > 0)
            {
                int last = list.Count - 1;
                UnitVisual v = list[last];
                list.RemoveAt(last);
                _unitFactory.Configure(v, unit, tier, side);
                return v;
            }
            return _unitFactory.Create(_playfieldGroup.transform, unit, tier, side);
        }

        private void ReturnUnitToPool(UnitVisual v)
        {
            if (v == null)
            {
                return;
            }
            v.ResetTransientAnimations();
            v.Root.SetActive(false);
            string key = string.IsNullOrEmpty(v.ModelKey) ? "__grey__" : v.ModelKey;
            List<UnitVisual> list;
            if (!_unitPoolByKey.TryGetValue(key, out list))
            {
                list = new List<UnitVisual>(4);
                _unitPoolByKey[key] = list;
            }
            list.Add(v);
        }

        private ActiveParticle GetFreeParticle()
        {
            if (_aliveParticles >= MaxParticles)
            {
                return null;
            }
            for (int i = 0; i < MaxParticles; i++)
            {
                if (!_particles[i].Active)
                {
                    return _particles[i];
                }
            }
            return null;
        }

        private static Mesh GetProjectileMesh(ProjectileKind kind)
        {
            switch (kind)
            {
                case ProjectileKind.Arrow: return ToyMaterialLibrary.ArrowMesh;
                case ProjectileKind.OrbFrost: return ToyMaterialLibrary.OrbFrostMesh;
                case ProjectileKind.OrbGold: return ToyMaterialLibrary.OrbGoldMesh;
                default: return ToyMaterialLibrary.OrbEmberMesh;
            }
        }

        private static Mesh GetParticleMesh(ParticleKind kind)
        {
            switch (kind)
            {
                case ParticleKind.Leaf: return ToyMaterialLibrary.LeafMesh;
                case ParticleKind.IceChip: return ToyMaterialLibrary.IceChipMesh;
                case ParticleKind.Dust: return ToyMaterialLibrary.DustMesh;
                default: return ToyMaterialLibrary.SparkMesh;
            }
        }

        private void BuildGroundAndTiles()
        {
            GameObject cellAPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_A");
            GameObject cellBPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_B");
            GameObject cellCPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_C");
            GameObject cellDPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_D");
            GameObject cellEPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_E");
            GameObject cellLockedPrefab = Resources.Load<GameObject>("Models/IMS_Env_GroundCell_Locked");
            _usesModelCells = cellAPrefab != null && cellBPrefab != null;

            GameObject[] cellVariants = new GameObject[]
            {
                cellAPrefab,
                cellBPrefab,
                cellCPrefab != null ? cellCPrefab : cellAPrefab,
                cellDPrefab != null ? cellDPrefab : cellBPrefab,
                cellEPrefab != null ? cellEPrefab : cellAPrefab
            };

            GameObject grassPrefab = Resources.Load<GameObject>("Models/IMS_Env_GrassGround");
            if (grassPrefab != null)
            {
                // Seamless meadow skirt so no board edge is ever visible on 9:19.5, 9:16, or 3:4.
                var meadowGo = new GameObject("MeadowSkirt");
                meadowGo.transform.SetParent(_playfieldGroup.transform, false);
                meadowGo.transform.position = new Vector3(0f, -0.32f, 0f);
                MeshFilter mf = meadowGo.AddComponent<MeshFilter>();
                mf.sharedMesh = ToyMaterialLibrary.MeadowPlaneMesh;
                MeshRenderer mr = meadowGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ToyMaterialLibrary.SharedMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                GameObject grassGo = UnityEngine.Object.Instantiate(grassPrefab, _playfieldGroup.transform, false);
                grassGo.name = "GrassGround";
                grassGo.transform.position = new Vector3(0f, -0.09f, 0.25f);
                grassGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                grassGo.transform.localScale = new Vector3(1.18f, 1.0f, 1.24f);
                SetupStaticPropRenderers(grassGo, castShadow: false);
            }
            else
            {
                // Fallback flat divider strip when env models are absent.
                GameObject divider = GameObject.CreatePrimitive(PrimitiveType.Cube);
                divider.name = "CenterDivider";
                UnityEngine.Object.Destroy(divider.GetComponent<Collider>());
                divider.transform.SetParent(_playfieldGroup.transform, false);
                divider.transform.position = new Vector3(0f, -0.02f, 0f);
                divider.transform.localScale = new Vector3(CellSpacingX * 4.2f, 0.04f, 0.14f);
                divider.GetComponent<Renderer>().sharedMaterial = GreyMaterialFactory.GetUnlit(0.35f);
            }

            // Enemy 2x4 board (fixed deterministic variant + slight turn up to 1.5 deg)
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                Vector3 pos = GetEnemySlotPosition(s);
                int row = BoardGeometry.RowOf(s);
                int col = BoardGeometry.ColOf(s);
                int varIdx = (row * 3 + col * 2 + 1) % cellVariants.Length;
                float turnDeg = TileTurnDegrees[(s + 2) % TileTurnDegrees.Length];
                Renderer border;
                GameObject tileGo;
                Renderer[] rends = CreateTile("EnemyCell_" + s, pos, cellVariants[varIdx], turnDeg, 0.56f, 0.30f, out border, out tileGo);
                _enemyTileRenderers[s] = rends;
            }

            // Player 2x4 board (mirrored across z = 0 so front rows 0..3 face each other)
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                CellRef c = CellRef.Board(s);
                Vector3 pos = GetPlayerCellPosition(c);
                int row = BoardGeometry.RowOf(s);
                int col = BoardGeometry.ColOf(s);
                int varIdx = (row * 3 + col * 2) % cellVariants.Length;
                float turnDeg = TileTurnDegrees[s % TileTurnDegrees.Length];
                Renderer border;
                GameObject tileGo;
                Renderer[] rends = CreateTile("PlayerCell_" + s, pos, cellVariants[varIdx], turnDeg, 0.74f, 0.45f, out border, out tileGo);
                _playerTileRenderers[c] = rends;
                _playerOpenTileGos[c] = tileGo;
                _playerBorders[c] = border;

                if (_usesModelCells && cellLockedPrefab != null)
                {
                    GameObject lockedGo = UnityEngine.Object.Instantiate(cellLockedPrefab, _playfieldGroup.transform, false);
                    lockedGo.name = "PlayerCellLocked_" + s;
                    lockedGo.transform.position = new Vector3(pos.x, -0.09f, pos.z);
                    lockedGo.transform.rotation = Quaternion.Euler(0f, turnDeg, 0f);
                    lockedGo.transform.localScale = new Vector3(1.30f, 0.65f, 1.26f);
                    SetupStaticPropRenderers(lockedGo, castShadow: false);
                    lockedGo.SetActive(false);
                    _playerLockedTileGos[c] = lockedGo;
                }
            }

            // Reserve 2 cells below player board
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                Vector3 pos = GetPlayerCellPosition(c);
                int varIdx = r == 0 ? 0 : 3;
                float turnDeg = TileTurnDegrees[(8 + r) % TileTurnDegrees.Length];
                Renderer border;
                GameObject tileGo;
                Renderer[] rends = CreateTile("ReserveCell_" + r, pos, cellVariants[varIdx], turnDeg, 0.68f, 0.25f, out border, out tileGo);
                _playerTileRenderers[c] = rends;
                _playerOpenTileGos[c] = tileGo;
                _playerBorders[c] = border;
            }
        }

        private void BuildEnvironmentProps()
        {
            GameObject wallPrefab = Resources.Load<GameObject>("Models/IMS_Env_Wall");
            GameObject pinePrefab = Resources.Load<GameObject>("Models/IMS_Env_PineTree");
            GameObject bushPrefab = Resources.Load<GameObject>("Models/IMS_Env_Bush");
            GameObject rocksPrefab = Resources.Load<GameObject>("Models/IMS_Env_Rocks");
            GameObject brazierPrefab = Resources.Load<GameObject>("Models/IMS_Env_Brazier");
            GameObject bannerPrefab = Resources.Load<GameObject>("Models/IMS_Env_Banner");
            GameObject supplyCartPrefab = Resources.Load<GameObject>("Models/IMS_Env_SupplyCart");
            GameObject supplyCratesPrefab = Resources.Load<GameObject>("Models/IMS_Env_SupplyCrates");
            GameObject tentPegsPrefab = Resources.Load<GameObject>("Models/IMS_Env_TentPegs");

            if (wallPrefab != null)
            {
                SpawnProp(wallPrefab, "Wall_L0", new Vector3(-3.82f, -0.08f, FortZ), 180f, 1.0f);
                SpawnProp(wallPrefab, "Wall_R0", new Vector3(3.82f, -0.08f, FortZ), 180f, 1.0f);
                SpawnProp(wallPrefab, "Wall_L1", new Vector3(-5.82f, -0.08f, FortZ), 180f, 1.0f);
                SpawnProp(wallPrefab, "Wall_R1", new Vector3(5.82f, -0.08f, FortZ), 180f, 1.0f);
            }

            if (pinePrefab != null)
            {
                // Side pines strictly outside |x| >= 3.85 so no cell is ever covered.
                SpawnProp(pinePrefab, "Pine_L0", new Vector3(-4.05f, -0.08f, 3.00f), 15f, 1.25f);
                SpawnProp(pinePrefab, "Pine_R0", new Vector3(4.05f, -0.08f, 3.00f), -25f, 1.25f);
                SpawnProp(pinePrefab, "Pine_L1", new Vector3(-4.15f, -0.08f, -1.80f), 42f, 1.15f);
                SpawnProp(pinePrefab, "Pine_R1", new Vector3(4.15f, -0.08f, -1.80f), -35f, 1.15f);
                SpawnProp(pinePrefab, "Pine_L2", new Vector3(-3.95f, -0.08f, -4.35f), 18f, 1.20f);
                SpawnProp(pinePrefab, "Pine_R2", new Vector3(3.95f, -0.08f, -4.35f), -12f, 1.20f);
                SpawnProp(pinePrefab, "Pine_BackL", new Vector3(-5.20f, -0.08f, 6.20f), 30f, 1.35f);
                SpawnProp(pinePrefab, "Pine_BackR", new Vector3(5.20f, -0.08f, 6.20f), -40f, 1.35f);
            }

            if (bannerPrefab != null)
            {
                SpawnProp(bannerPrefab, "Banner_L", new Vector3(-3.42f, -0.08f, 0.0f), 180f, 1.0f);
                SpawnProp(bannerPrefab, "Banner_R", new Vector3(3.42f, -0.08f, 0.0f), 180f, 1.0f);
            }

            if (brazierPrefab != null)
            {
                // Sit beside the gatehouse doorway plinths, well behind enemy rear row.
                SpawnProp(brazierPrefab, "Brazier_L", new Vector3(-1.16f, 0.14f, FortZ - 0.78f), 0f, 0.92f);
                SpawnProp(brazierPrefab, "Brazier_R", new Vector3(1.16f, 0.14f, FortZ - 0.78f), 0f, 0.92f);
            }

            if (bushPrefab != null)
            {
                SpawnProp(bushPrefab, "Bush_L0", new Vector3(-3.45f, -0.08f, 1.95f), 20f, 0.95f);
                SpawnProp(bushPrefab, "Bush_R0", new Vector3(3.45f, -0.08f, 1.95f), -30f, 0.95f);
                SpawnProp(bushPrefab, "Bush_L1", new Vector3(-3.55f, -0.08f, -3.20f), 50f, 0.90f);
                SpawnProp(bushPrefab, "Bush_R1", new Vector3(3.55f, -0.08f, -3.20f), -45f, 0.90f);
            }

            if (rocksPrefab != null)
            {
                SpawnProp(rocksPrefab, "Rocks_L0", new Vector3(-3.50f, -0.08f, -0.85f), 12f, 0.85f);
                SpawnProp(rocksPrefab, "Rocks_R0", new Vector3(3.50f, -0.08f, -0.85f), -18f, 0.85f);
                SpawnProp(rocksPrefab, "Rocks_L1", new Vector3(-3.40f, -0.08f, 3.60f), 40f, 0.85f);
                SpawnProp(rocksPrefab, "Rocks_R1", new Vector3(3.40f, -0.08f, 3.60f), -25f, 0.85f);
            }

            // Low camp foreground props flanking the worn earth road below the reserve bench (outside |x| 2.4).
            if (supplyCartPrefab != null)
            {
                SpawnProp(supplyCartPrefab, "SupplyCart_L", new Vector3(-2.78f, -0.08f, -5.65f), 28f, 0.90f);
            }
            if (supplyCratesPrefab != null)
            {
                SpawnProp(supplyCratesPrefab, "SupplyCrates_R", new Vector3(2.76f, -0.08f, -5.60f), -22f, 0.92f);
            }
            if (tentPegsPrefab != null)
            {
                SpawnProp(tentPegsPrefab, "TentPegs_L", new Vector3(-2.55f, -0.08f, -6.35f), -15f, 1.0f);
                SpawnProp(tentPegsPrefab, "TentPegs_R", new Vector3(2.56f, -0.08f, -6.38f), 165f, 1.0f);
            }
        }

        private void SpawnProp(GameObject prefab, string name, Vector3 pos, float yawDeg, float scale)
        {
            GameObject go = UnityEngine.Object.Instantiate(prefab, _playfieldGroup.transform, false);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            go.transform.localScale = Vector3.one * scale;
            SetupStaticPropRenderers(go, castShadow: true);
        }

        private static void SetupStaticPropRenderers(GameObject go, bool castShadow)
        {
            Collider[] cols = go.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                UnityEngine.Object.Destroy(cols[i]);
            }
            Material sharedMat = ToyMaterialLibrary.SharedMaterial;
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                Renderer r = rends[i];
                r.sharedMaterial = sharedMat;
                r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        private Renderer[] CreateTile(string name, Vector3 pos, GameObject cellPrefab, float yawDeg, float fillGrey, float borderGrey, out Renderer borderRenderer, out GameObject tileRoot)
        {
            if (cellPrefab != null)
            {
                GameObject tileGo = UnityEngine.Object.Instantiate(cellPrefab, _playfieldGroup.transform, false);
                tileGo.name = name;
                tileGo.transform.position = new Vector3(pos.x, -0.09f, pos.z);
                tileGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
                tileGo.transform.localScale = new Vector3(1.30f, 0.60f, 1.26f);
                SetupStaticPropRenderers(tileGo, castShadow: false);
                borderRenderer = null;
                tileRoot = tileGo;
                return tileGo.GetComponentsInChildren<Renderer>(true);
            }

            GameObject borderGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            borderGo.name = name + "_Border";
            UnityEngine.Object.Destroy(borderGo.GetComponent<Collider>());
            borderGo.transform.SetParent(_playfieldGroup.transform, false);
            borderGo.transform.position = new Vector3(pos.x, -0.05f, pos.z);
            borderGo.transform.localScale = new Vector3(CellTileWidth + 0.08f, 0.06f, CellTileDepth + 0.08f);
            borderRenderer = borderGo.GetComponent<Renderer>();
            borderRenderer.sharedMaterial = GreyMaterialFactory.GetUnlit(borderGrey);

            GameObject fallbackGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fallbackGo.name = name;
            UnityEngine.Object.Destroy(fallbackGo.GetComponent<Collider>());
            fallbackGo.transform.SetParent(_playfieldGroup.transform, false);
            fallbackGo.transform.position = new Vector3(pos.x, -0.02f, pos.z);
            fallbackGo.transform.localScale = new Vector3(CellTileWidth, 0.06f, CellTileDepth);
            Renderer tileRenderer = fallbackGo.GetComponent<Renderer>();
            tileRenderer.sharedMaterial = GreyMaterialFactory.GetLit(fillGrey);
            tileRoot = fallbackGo;
            return new Renderer[] { tileRenderer };
        }

        private void BuildLinePool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("LineFx_" + i);
                go.transform.SetParent(_playfieldGroup.transform, false);
                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;
                lr.sharedMaterial = GreyMaterialFactory.GetUnlit(0.15f);
                _linePool.Add(new ActiveLineEffect { Renderer = lr });
            }
        }

        private void BuildProjectilePool()
        {
            Material mat = ToyMaterialLibrary.SharedMaterial;
            for (int i = 0; i < MaxProjectiles; i++)
            {
                var go = new GameObject("Projectile_" + i);
                go.transform.SetParent(_playfieldGroup.transform, false);
                go.SetActive(false);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _projectiles[i] = new ActiveProjectile { Root = go, Filter = mf, Renderer = mr };
            }
        }

        private void BuildParticlePool()
        {
            Material mat = ToyMaterialLibrary.SharedMaterial;
            for (int i = 0; i < MaxParticles; i++)
            {
                var go = new GameObject("Particle_" + i);
                go.transform.SetParent(_playfieldGroup.transform, false);
                go.SetActive(false);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _particles[i] = new ActiveParticle { Root = go, Filter = mf, Renderer = mr };
            }
        }
    }
}
