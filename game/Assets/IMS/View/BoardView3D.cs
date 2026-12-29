using System;
using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;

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

    public sealed class ActiveLineEffect
    {
        public LineRenderer Renderer;
        public float Remaining;
        public float Duration;
    }

    public sealed class BoardView3D
    {
        public const float CellSpacingX = 1.38f;
        public const float CellSpacingZ = 1.35f;
        public const float CellTileWidth = 1.24f;
        public const float CellTileDepth = 1.20f;
        public const float EnemyFrontZ = 1.45f;
        public const float EnemyRearZ = 2.80f;
        public const float PlayerFrontZ = -1.45f;
        public const float PlayerRearZ = -2.80f;
        public const float ReserveZ = -4.45f;
        public const float ReserveSpacingX = 1.60f;
        public const float FortZ = 4.40f;

        private readonly GameObject _root;
        private readonly GameObject _playfieldGroup;
        private readonly Camera _camera;
        private readonly Light _sun;
        private readonly IUnitVisualFactory _unitFactory;
        private readonly IFortVisualFactory _fortFactory;

        private readonly Dictionary<int, Renderer> _enemyTiles = new Dictionary<int, Renderer>();
        private readonly Dictionary<CellRef, Renderer> _playerTiles = new Dictionary<CellRef, Renderer>();
        private readonly Dictionary<CellRef, Renderer> _playerBorders = new Dictionary<CellRef, Renderer>();

        private readonly List<UnitVisual> _unitPool = new List<UnitVisual>();
        private readonly List<UnitVisual> _activeUnits = new List<UnitVisual>();
        private readonly Dictionary<int, UnitVisual> _unitsById = new Dictionary<int, UnitVisual>();
        private readonly Dictionary<int, Vector3> _unitTargetPos = new Dictionary<int, Vector3>();
        private readonly Dictionary<int, float> _unitShakeTimer = new Dictionary<int, float>();
        private readonly Dictionary<int, bool> _unitDead = new Dictionary<int, bool>();

        private UnitVisual _dragGhost;
        private FortVisual _fortVisual;
        private readonly List<ActiveLineEffect> _linePool = new List<ActiveLineEffect>();

        private float _lastAspect = -1f;

        public Camera Camera { get { return _camera; } }
        public FortVisual FortVisual { get { return _fortVisual; } }
        public int ActiveUnitCount { get { return _activeUnits.Count; } }
        public int PooledUnitCount { get { return _unitPool.Count; } }

        public BoardView3D(Transform parent, IUnitVisualFactory unitFactory = null, IFortVisualFactory fortFactory = null)
        {
            _unitFactory = unitFactory ?? new GreyUnitVisualFactory();
            _fortFactory = fortFactory ?? new GreyFortVisualFactory();

            _root = new GameObject("BoardWorld3D");
            _root.transform.SetParent(parent, false);

            // Camera (single orthographic camera at ~35 deg pitch)
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(_root.transform, false);
            _camera = camGo.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = GreyPalette.Bg;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = 100f;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            UpdateCameraFraming((float)Mathf.Max(1, Screen.width) / Mathf.Max(1, Screen.height));

            // One shadowed directional light
            var lightGo = new GameObject("DirectionalLight");
            lightGo.transform.SetParent(_root.transform, false);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            _sun = lightGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = Color.white;
            _sun.intensity = 1.05f;
            _sun.shadows = LightShadows.Hard;

            _playfieldGroup = new GameObject("Playfield");
            _playfieldGroup.transform.SetParent(_root.transform, false);

            BuildGroundAndTiles();
            BuildLinePool(12);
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
            Quaternion rot = Quaternion.Euler(35f, 0f, 0f);
            Vector3 target = new Vector3(0f, 0f, -0.70f);
            _camera.transform.rotation = rot;
            _camera.transform.position = target - (rot * Vector3.forward) * 24f;
            // Ensure horizontal width of ~6.1 units fits even on narrow phones (360x780).
            _camera.orthographicSize = Mathf.Max(6.45f, 3.05f / safeAspect);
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
                return new Vector3(-1.35f, 1.0f, FortZ);
            }
            return new Vector3(1.35f, 1.0f, FortZ);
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
            Renderer tile;
            if (!_playerTiles.TryGetValue(cell, out tile))
            {
                return;
            }
            Renderer border;
            _playerBorders.TryGetValue(cell, out border);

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
            _fortVisual.Root.SetActive(true);
        }

        public void HideFort()
        {
            if (_fortVisual != null)
            {
                _fortVisual.Root.SetActive(false);
            }
        }

        public void ClearUnits()
        {
            for (int i = 0; i < _activeUnits.Count; i++)
            {
                UnitVisual v = _activeUnits[i];
                v.Root.SetActive(false);
                _unitPool.Add(v);
            }
            _activeUnits.Clear();
            _unitsById.Clear();
            _unitTargetPos.Clear();
            _unitShakeTimer.Clear();
            _unitDead.Clear();
        }

        public UnitVisual ShowUnit(int id, UnitDef unit, int tier, TeamSide side, Vector3 worldPos, bool dead = false)
        {
            UnitVisual v;
            if (!_unitsById.TryGetValue(id, out v))
            {
                if (_unitPool.Count > 0)
                {
                    int last = _unitPool.Count - 1;
                    v = _unitPool[last];
                    _unitPool.RemoveAt(last);
                    _unitFactory.Configure(v, unit, tier, side);
                }
                else
                {
                    v = _unitFactory.Create(_playfieldGroup.transform, unit, tier, side);
                }
                _activeUnits.Add(v);
                _unitsById[id] = v;
            }
            else
            {
                _unitFactory.Configure(v, unit, tier, side);
            }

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
                v.Root.SetActive(alive);
            }
        }

        public void TriggerUnitShake(int id, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return;
            }
            _unitShakeTimer[id] = 0.16f;
        }

        public void ShowDragGhost(UnitDef unit, int tier, Vector3 worldPos)
        {
            if (_dragGhost == null)
            {
                _dragGhost = _unitFactory.Create(_playfieldGroup.transform, unit, tier, TeamSide.Player);
                _dragGhost.Root.name = "DragGhost";
            }
            else
            {
                _unitFactory.Configure(_dragGhost, unit, tier, TeamSide.Player);
            }
            _dragGhost.Root.SetActive(true);
            _dragGhost.Root.transform.position = worldPos;
        }

        public void HideDragGhost()
        {
            if (_dragGhost != null)
            {
                _dragGhost.Root.SetActive(false);
            }
        }

        public void SpawnLine(Vector3 start, Vector3 end, bool bright, float duration = 0.30f)
        {
            ActiveLineEffect effect = null;
            for (int i = 0; i < _linePool.Count; i++)
            {
                if (!_linePool[i].Renderer.enabled)
                {
                    effect = _linePool[i];
                    break;
                }
            }
            if (effect == null)
            {
                effect = _linePool[0];
            }

            effect.Renderer.sharedMaterial = GreyMaterialFactory.GetUnlit(bright ? 0.96f : 0.12f);
            effect.Renderer.startWidth = bright ? 0.08f : 0.10f;
            effect.Renderer.endWidth = bright ? 0.05f : 0.05f;
            effect.Renderer.SetPosition(0, start + Vector3.up * 0.55f);
            effect.Renderer.SetPosition(1, end + Vector3.up * 0.55f);
            effect.Renderer.enabled = true;
            effect.Duration = Mathf.Max(0.05f, duration);
            effect.Remaining = effect.Duration;
        }

        public void ClearLines()
        {
            for (int i = 0; i < _linePool.Count; i++)
            {
                _linePool[i].Renderer.enabled = false;
                _linePool[i].Remaining = 0f;
            }
        }

        public void TickAnimations(float dt, bool reducedMotion)
        {
            foreach (KeyValuePair<int, UnitVisual> kv in _unitsById)
            {
                int id = kv.Key;
                UnitVisual v = kv.Value;
                if (!v.Root.activeSelf)
                {
                    continue;
                }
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

                float shake;
                if (_unitShakeTimer.TryGetValue(id, out shake) && shake > 0f)
                {
                    shake -= dt;
                    _unitShakeTimer[id] = shake;
                    if (shake > 0f)
                    {
                        float offset = Mathf.Sin(shake * 55f) * 0.09f;
                        v.Body.transform.localPosition = new Vector3(offset, v.Body.transform.localPosition.y, 0f);
                    }
                    else
                    {
                        v.Body.transform.localPosition = new Vector3(0f, v.Body.transform.localPosition.y, 0f);
                    }
                }
            }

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

        public void Dispose()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
        }

        private void BuildGroundAndTiles()
        {
            // Divider strip at z = 0
            GameObject divider = GameObject.CreatePrimitive(PrimitiveType.Cube);
            divider.name = "CenterDivider";
            UnityEngine.Object.Destroy(divider.GetComponent<Collider>());
            divider.transform.SetParent(_playfieldGroup.transform, false);
            divider.transform.position = new Vector3(0f, -0.02f, 0f);
            divider.transform.localScale = new Vector3(CellSpacingX * 4.2f, 0.04f, 0.14f);
            divider.GetComponent<Renderer>().sharedMaterial = GreyMaterialFactory.GetUnlit(0.35f);

            // Enemy 2x4 board
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                Vector3 pos = GetEnemySlotPosition(s);
                Renderer border;
                Renderer tile = CreateTile("EnemyCell_" + s, pos, 0.56f, 0.30f, out border);
                _enemyTiles[s] = tile;
            }

            // Player 2x4 board (mirrored across z = 0 so front rows 0..3 face each other)
            for (int s = 0; s < BoardGeometry.BoardSlotCount; s++)
            {
                CellRef c = CellRef.Board(s);
                Vector3 pos = GetPlayerCellPosition(c);
                Renderer border;
                Renderer tile = CreateTile("PlayerCell_" + s, pos, 0.74f, 0.45f, out border);
                _playerTiles[c] = tile;
                _playerBorders[c] = border;
            }

            // Reserve 2 cells below player board
            for (int r = 0; r < BoardGeometry.ReserveSlotCount; r++)
            {
                CellRef c = CellRef.Reserve(r);
                Vector3 pos = GetPlayerCellPosition(c);
                Renderer border;
                Renderer tile = CreateTile("ReserveCell_" + r, pos, 0.68f, 0.25f, out border);
                _playerTiles[c] = tile;
                _playerBorders[c] = border;
            }
        }

        private Renderer CreateTile(string name, Vector3 pos, float fillGrey, float borderGrey, out Renderer borderRenderer)
        {
            GameObject borderGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            borderGo.name = name + "_Border";
            UnityEngine.Object.Destroy(borderGo.GetComponent<Collider>());
            borderGo.transform.SetParent(_playfieldGroup.transform, false);
            borderGo.transform.position = new Vector3(pos.x, -0.05f, pos.z);
            borderGo.transform.localScale = new Vector3(CellTileWidth + 0.08f, 0.06f, CellTileDepth + 0.08f);
            borderRenderer = borderGo.GetComponent<Renderer>();
            borderRenderer.sharedMaterial = GreyMaterialFactory.GetUnlit(borderGrey);

            GameObject tileGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tileGo.name = name;
            UnityEngine.Object.Destroy(tileGo.GetComponent<Collider>());
            tileGo.transform.SetParent(_playfieldGroup.transform, false);
            tileGo.transform.position = new Vector3(pos.x, -0.02f, pos.z);
            tileGo.transform.localScale = new Vector3(CellTileWidth, 0.06f, CellTileDepth);
            Renderer tileRenderer = tileGo.GetComponent<Renderer>();
            tileRenderer.sharedMaterial = GreyMaterialFactory.GetLit(fillGrey);
            return tileRenderer;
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
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.enabled = false;
                lr.sharedMaterial = GreyMaterialFactory.GetUnlit(0.15f);
                _linePool.Add(new ActiveLineEffect { Renderer = lr });
            }
        }
    }
}
