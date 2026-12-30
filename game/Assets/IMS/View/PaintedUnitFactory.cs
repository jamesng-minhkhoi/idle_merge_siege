using System;
using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    /// <summary>
    /// Creates camera-facing painted miniature quads for units (no perspective warp,
    /// pivot at base centre, premultiplied alpha, soft contact shadow, no mirroring).
    /// Missing unit pictures fall back to the 3D ModelUnitFactory with one warning per id.
    /// </summary>
    public sealed class PaintedUnitFactory : IUnitVisualFactory
    {
        public static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        public static readonly int TintId = Shader.PropertyToID("_Tint");
        public static readonly int FlashId = Shader.PropertyToID("_Flash");
        public static readonly int GreyId = Shader.PropertyToID("_Grey");
        public static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        public static readonly int ColorId = Shader.PropertyToID("_Color");
        public static readonly int SoftnessId = Shader.PropertyToID("_Softness");
        public static readonly int ModeId = Shader.PropertyToID("_Mode");

        private static Material _sharedUnitMaterial;
        private static Material _sharedShadowMaterial;
        private static Mesh _unitQuadMesh;
        private static Mesh _shadowQuadMesh;
        private static MaterialPropertyBlock _scratchBlock;

        private readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private readonly HashSet<string> _warnedMissing = new HashSet<string>(StringComparer.Ordinal);
        private readonly ModelUnitFactory _fallback = new ModelUnitFactory();

        private Quaternion _cameraRotation = Quaternion.Euler(50f, 0f, 0f);
        private Vector3 _cameraUp = Quaternion.Euler(50f, 0f, 0f) * Vector3.up;
        private float _unitWidthForRank1 = 1.15f;

        public Quaternion CameraRotation { get { return _cameraRotation; } }
        public Vector3 CameraUp { get { return _cameraUp; } }

        public static string GetUnitResourcePath(UnitDef unit, int tier)
        {
            if (unit == null || string.IsNullOrEmpty(unit.Id))
            {
                return null;
            }
            int clampedTier = Mathf.Clamp(tier, 1, 3);
            return "Painted/Units/" + unit.Id.ToLowerInvariant() + "_" + clampedTier;
        }

        public void SetCameraBasis(Quaternion cameraRotation, Vector3 cameraUp)
        {
            _cameraRotation = cameraRotation;
            _cameraUp = cameraUp;
        }

        public void SetTileWorldWidth(float tileWorldWidth)
        {
            if (tileWorldWidth > 0.01f)
            {
                _unitWidthForRank1 = tileWorldWidth * 0.95f;
            }
        }

        /// <summary>The stone base is 0.61 of every picture (game/Tools/place_troop.py), so the base covers 0.80 of a tile, as in the approved picture.</summary>
        public const float PictureToTile = 1.31f;

        public float ComputeScaleForTier(int tier, float tileWorldWidthOverride = -1f)
        {
            float baseW = tileWorldWidthOverride > 0.01f ? (tileWorldWidthOverride * PictureToTile) : _unitWidthForRank1;
            float r1 = ModelUnitFactory.RankScale(1);
            float rTier = ModelUnitFactory.RankScale(Mathf.Clamp(tier, 1, 5));
            return baseW * (rTier / r1);
        }

        public bool TryLoadTexture(UnitDef unit, int tier, out Texture2D tex)
        {
            tex = LoadUnitTexture(unit, tier);
            return tex != null;
        }

        public UnitVisual Create(Transform parent, UnitDef unit, int tier, TeamSide side)
        {
            Texture2D tex = LoadUnitTexture(unit, tier);
            if (tex == null)
            {
                if (unit != null && !string.IsNullOrEmpty(unit.Id) && _warnedMissing.Add(unit.Id))
                {
                    Debug.LogWarning("[PaintedUnitFactory] Missing painted picture for unit '" + unit.Id + "'; falling back to 3D model.");
                }
                return _fallback.Create(parent, unit, tier, side);
            }

            var root = new GameObject("UnitVisual");
            root.transform.SetParent(parent, false);

            // Model root holds camera-facing orientation so motion/scale work around base centre.
            var modelGo = new GameObject("Model");
            modelGo.transform.SetParent(root.transform, false);
            modelGo.transform.localPosition = Vector3.zero;
            modelGo.transform.localRotation = _cameraRotation;
            modelGo.transform.localScale = Vector3.one;

            // Body quad: square, pivot at bottom centre (0, 0, 0).
            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(modelGo.transform, false);
            bodyGo.transform.localPosition = Vector3.zero;
            bodyGo.transform.localRotation = Quaternion.identity;
            bodyGo.transform.localScale = Vector3.one;
            MeshFilter bodyMf = bodyGo.AddComponent<MeshFilter>();
            bodyMf.sharedMesh = GetUnitQuadMesh();
            MeshRenderer bodyMr = bodyGo.AddComponent<MeshRenderer>();
            bodyMr.sharedMaterial = GetUnitMaterial();
            bodyMr.shadowCastingMode = ShadowCastingMode.Off;
            bodyMr.receiveShadows = false;
            bodyMr.lightProbeUsage = LightProbeUsage.Off;
            bodyMr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            bodyMr.sortingOrder = -400;

            // Soft contact shadow sitting directly under the base.
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(root.transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            shadowGo.transform.localRotation = _cameraRotation;
            shadowGo.transform.localScale = Vector3.one;
            MeshFilter shadowMf = shadowGo.AddComponent<MeshFilter>();
            shadowMf.sharedMesh = GetShadowQuadMesh();
            MeshRenderer shadowMr = shadowGo.AddComponent<MeshRenderer>();
            shadowMr.sharedMaterial = GetShadowMaterial();
            shadowMr.shadowCastingMode = ShadowCastingMode.Off;
            shadowMr.receiveShadows = false;
            shadowMr.lightProbeUsage = LightProbeUsage.Off;
            shadowMr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            shadowMr.sortingOrder = -850;

            var visual = new UnitVisual(root, bodyGo, shadowGo, bodyMr, shadowMr)
            {
                UsesModel = true,
                UsesPainted = true,
                ModelKey = unit.Id,
                ModelRoot = modelGo.transform,
                BasePart = shadowGo.transform,
                BodyPart = bodyGo.transform,
                PaintedShadowRenderer = shadowMr,
                PaintedTexture = tex,
                AllRenderers = new Renderer[] { bodyMr },
                BaseRenderers = new Renderer[0],
                BodyRestPos = Vector3.zero,
                BodyRestRot = Quaternion.identity,
                BodyRestScale = Vector3.one
            };

            Configure(visual, unit, tier, side);
            return visual;
        }

        public void Configure(UnitVisual visual, UnitDef unit, int tier, TeamSide side)
        {
            if (visual == null)
            {
                return;
            }
            if (!visual.UsesPainted)
            {
                _fallback.Configure(visual, unit, tier, side);
                return;
            }

            int clampedTier = Mathf.Clamp(tier, 1, 5);
            visual.UnitDef = unit;
            visual.Tier = clampedTier;
            visual.Side = side;

            Texture2D tex = LoadUnitTexture(unit, clampedTier);
            if (tex != null)
            {
                visual.PaintedTexture = tex;
            }

            float scale = ComputeScaleForTier(clampedTier, visual.PaintedBaseTileWidth);
            visual.BaseScale = scale;
            visual.BaseTierTint = Color.white;

            if (visual.ModelRoot != null)
            {
                // Same facing for both sides: never mirror the painted pictures.
                visual.ModelRoot.localRotation = _cameraRotation;
                visual.ModelRoot.localScale = Vector3.one * scale;
            }
            if (visual.BasePart != null)
            {
                visual.BasePart.localRotation = _cameraRotation;
                visual.BasePart.localScale = Vector3.one * scale;
            }

            ApplyBlock(visual.BodyRenderer, visual.PaintedTexture, Color.white, 0f, 0f, 1f);
            visual.LabelAnchorOffset = _cameraUp * (0.98f * scale);
            visual.FootAnchorOffset = _cameraUp * (0.045f * scale);
            visual.Root.name = unit != null ? ("Unit_" + side + "_" + unit.Id + "_T" + clampedTier) : "Unit";
            visual.ResetTransientAnimations();
            if (visual.ModelRoot != null)
            {
                visual.ModelRoot.localRotation = _cameraRotation;
                visual.ModelRoot.localScale = Vector3.one * scale;
            }
        }

        public static void ApplyBlock(Renderer r, Texture2D tex, Color tint, float flash, float grey, float alpha)
        {
            if (r == null)
            {
                return;
            }
            if (_scratchBlock == null)
            {
                _scratchBlock = new MaterialPropertyBlock();
            }
            _scratchBlock.Clear();
            if (tex != null)
            {
                _scratchBlock.SetTexture(MainTexId, tex);
            }
            _scratchBlock.SetColor(TintId, tint);
            _scratchBlock.SetFloat(FlashId, Mathf.Clamp01(flash));
            _scratchBlock.SetFloat(GreyId, Mathf.Clamp01(grey));
            _scratchBlock.SetFloat(AlphaId, Mathf.Clamp01(alpha));
            r.SetPropertyBlock(_scratchBlock);
        }

        private Texture2D LoadUnitTexture(UnitDef unit, int tier)
        {
            if (unit == null || string.IsNullOrEmpty(unit.Id))
            {
                return null;
            }
            int clamped = Mathf.Clamp(tier, 1, 3);
            Texture2D tex = LoadCached(GetUnitResourcePath(unit, clamped));
            if (tex == null && clamped > 1)
            {
                tex = LoadCached(GetUnitResourcePath(unit, 1));
            }
            return tex;
        }

        private Texture2D LoadCached(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            Texture2D tex;
            if (_texCache.TryGetValue(path, out tex))
            {
                return tex;
            }
            tex = Resources.Load<Texture2D>(path);
            _texCache[path] = tex;
            return tex;
        }

        private static Material GetUnitMaterial()
        {
            if (_sharedUnitMaterial == null)
            {
                Shader shader = Resources.Load<Shader>("Painted/PaintedUnit");
                if (shader == null)
                {
                    shader = Shader.Find("IMS/PaintedUnit");
                }
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                _sharedUnitMaterial = new Material(shader);
                _sharedUnitMaterial.name = "IMS_PaintedUnit_Shared";
                _sharedUnitMaterial.hideFlags = HideFlags.HideAndDontSave;
                _sharedUnitMaterial.renderQueue = 2998;
            }
            return _sharedUnitMaterial;
        }

        private static Material GetShadowMaterial()
        {
            if (_sharedShadowMaterial == null)
            {
                Shader shader = Resources.Load<Shader>("Painted/PaintedOverlay");
                if (shader == null)
                {
                    shader = Shader.Find("IMS/PaintedOverlay");
                }
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                _sharedShadowMaterial = new Material(shader);
                _sharedShadowMaterial.name = "IMS_PaintedShadow_Shared";
                _sharedShadowMaterial.hideFlags = HideFlags.HideAndDontSave;
                _sharedShadowMaterial.renderQueue = 2995;
                if (_sharedShadowMaterial.HasProperty(ModeId))
                {
                    _sharedShadowMaterial.SetFloat(ModeId, 2f);
                }
                if (_sharedShadowMaterial.HasProperty(ColorId))
                {
                    _sharedShadowMaterial.SetColor(ColorId, new Color(0.06f, 0.08f, 0.04f, 0.44f));
                }
                if (_sharedShadowMaterial.HasProperty(SoftnessId))
                {
                    _sharedShadowMaterial.SetFloat(SoftnessId, 0.38f);
                }
            }
            return _sharedShadowMaterial;
        }

        private static Mesh GetUnitQuadMesh()
        {
            if (_unitQuadMesh == null)
            {
                _unitQuadMesh = new Mesh { name = "IMS_PaintedUnitQuad" };
                _unitQuadMesh.hideFlags = HideFlags.HideAndDontSave;
                _unitQuadMesh.vertices = new Vector3[]
                {
                    new Vector3(-0.5f, 0f, 0f),
                    new Vector3(-0.5f, 1f, 0f),
                    new Vector3(0.5f, 1f, 0f),
                    new Vector3(0.5f, 0f, 0f)
                };
                _unitQuadMesh.uv = new Vector2[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(1f, 0f)
                };
                _unitQuadMesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
                _unitQuadMesh.RecalculateBounds();
                _unitQuadMesh.UploadMeshData(true);
            }
            return _unitQuadMesh;
        }

        private static Mesh GetShadowQuadMesh()
        {
            if (_shadowQuadMesh == null)
            {
                _shadowQuadMesh = new Mesh { name = "IMS_PaintedShadowQuad" };
                _shadowQuadMesh.hideFlags = HideFlags.HideAndDontSave;
                _shadowQuadMesh.vertices = new Vector3[]
                {
                    new Vector3(-0.42f, -0.11f, 0f),
                    new Vector3(-0.42f, 0.14f, 0f),
                    new Vector3(0.42f, 0.14f, 0f),
                    new Vector3(0.42f, -0.11f, 0f)
                };
                _shadowQuadMesh.uv = new Vector2[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(1f, 0f)
                };
                _shadowQuadMesh.triangles = new int[] { 0, 1, 2, 0, 2, 3 };
                _shadowQuadMesh.RecalculateBounds();
                _shadowQuadMesh.UploadMeshData(true);
            }
            return _shadowQuadMesh;
        }
    }
}
