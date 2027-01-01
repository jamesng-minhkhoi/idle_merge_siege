using System;
using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    public sealed class ModelUnitFactory : IUnitVisualFactory
    {
        // IMS3D models face -Z in Unity; both sides rest three-quarter front facing screen right.
        public const float Ims3dPlayerYaw = -35f;
        public const float Ims3dEnemyYaw = -35f;
        public const float Ims3dUnitTiltDegrees = 14f;
        public const float Ims3dFortTiltDegrees = 20f;
        public const float Ims3dRank1WidthRatio = 0.62f;
        public const float Ims3dRank1HeightRatio = 1.20f;
        public const float Ims3dUnitForwardOffsetZ = -0.10f;
        public const float Ims3dMaxFortWidth = 6.10f;
        public const float Ims3dMinFortScale = 0.72f;
        public const float Ims3dMaxFortScale = 0.95f;
        private static readonly Quaternion Ims3dPlateTilt = Quaternion.Euler(BoardView3D.Ims3dCameraPitch, 0f, 0f);

        private readonly Dictionary<string, GameObject> _prefabCache = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private readonly GreyUnitVisualFactory _fallback = new GreyUnitVisualFactory();

        public static float GetIms3dBaseYaw(TeamSide side)
        {
            return side == TeamSide.Player ? Ims3dPlayerYaw : Ims3dEnemyYaw;
        }

        public static float DirectionToIms3dYaw(Vector3 dir)
        {
            return Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
        }

        public static float Ims3dRankScale(int tier)
        {
            return tier <= 1 ? 1.00f
                : tier == 2 ? 1.04f
                : tier == 3 ? 1.08f
                : tier == 4 ? 1.12f
                : 1.16f;
        }

        public static float ComputeIms3dUnitScale(Ims3dModel model, int tier)
        {
            int clampedTier = Mathf.Clamp(tier, 1, 5);
            float targetBaseWidth = BoardView3D.CellTileWidth * Ims3dRank1WidthRatio;
            float baseWidth = 1f;
            if (model != null)
            {
                baseWidth = Mathf.Max(model.BaseBounds.size.x, model.BaseBounds.size.z);
                if (baseWidth < 0.01f)
                {
                    baseWidth = Mathf.Max(model.RestBounds.size.x, model.RestBounds.size.z);
                }
                if (baseWidth < 0.01f)
                {
                    baseWidth = 1f;
                }
            }
            float scale = targetBaseWidth / baseWidth;
            if (model != null)
            {
                float modelHeight = model.RestBounds.max.y - model.BaseBounds.min.y;
                if (modelHeight > 0.01f)
                {
                    float tileScreenH = BoardView3D.CellTileDepth * Mathf.Sin(BoardView3D.Ims3dCameraPitch * Mathf.Deg2Rad);
                    float effPitchRad = (BoardView3D.Ims3dCameraPitch - Ims3dUnitTiltDegrees) * Mathf.Deg2Rad;
                    float projectedHeight = modelHeight * Mathf.Cos(effPitchRad);
                    if (projectedHeight > 0.01f)
                    {
                        float heightCap = (tileScreenH * Ims3dRank1HeightRatio) / projectedHeight;
                        scale = Mathf.Min(scale, heightCap);
                    }
                }
            }
            return scale * Ims3dRankScale(clampedTier);
        }

        public static float ComputeIms3dFortScale(Ims3dModel model)
        {
            if (model == null || model.RestBounds.size.x <= 0.01f)
            {
                return 0.80f;
            }
            float widthScale = Ims3dMaxFortWidth / model.RestBounds.size.x;
            return Mathf.Clamp(widthScale, Ims3dMinFortScale, Ims3dMaxFortScale);
        }

        public static string GetModelResourcePath(UnitDef unit)
        {
            if (unit == null)
            {
                return null;
            }
            return GetModelResourcePath(unit.Id, unit.Faction);
        }

        public static string GetModelResourcePath(string unitId, Faction faction)
        {
            if (string.IsNullOrEmpty(unitId))
            {
                return null;
            }
            return "Models/IMS_" + faction.ToString() + "_" + unitId + "_LOD0";
        }

        public static bool ValidateUnitModel(UnitDef unit, out string error)
        {
            string path = GetModelResourcePath(unit);
            if (string.IsNullOrEmpty(path))
            {
                error = "Unit has empty resource path.";
                return false;
            }
            GameObject prefab = Resources.Load<GameObject>(path);
            if (prefab == null)
            {
                error = "Missing unit model resource: " + path;
                return false;
            }

            Transform t = prefab.transform;
            // The Phoenix is a bird: its wings are armL and armR, and it holds no weapon.
            string attackPart = path.Contains("_E04_") ? "armL" : "weapon";
            string[] required = new string[]
            {
                "base", "body", "head", "armL", "armR", attackPart,
                "tier2_trim", "tier2_cape", "tier2_rim", "tier3_crest", "tier3_laurel", "tier3_crown"
            };
            for (int i = 0; i < required.Length; i++)
            {
                if (FindChildRecursive(t, required[i]) == null)
                {
                    error = path + " missing child '" + required[i] + "'.";
                    return false;
                }
            }
            if (FindChildRecursive(t, "cape") == null && FindChildRecursive(t, "wings") == null)
            {
                error = path + " missing child 'cape' or 'wings'.";
                return false;
            }

            error = null;
            return true;
        }

        public UnitVisual Create(Transform parent, UnitDef unit, int tier, TeamSide side)
        {
            if (unit != null && !string.IsNullOrEmpty(unit.Id))
            {
                Ims3dModel ims3d = Ims3dModel.Load(Ims3dModel.ResourcesFolder + unit.Id);
                if (ims3d != null)
                {
                    return CreateIms3dUnit(parent, unit, tier, side, ims3d);
                }
            }

            GameObject prefab = LoadPrefab(unit);
            if (prefab == null)
            {
                UnitVisual fb = _fallback.Create(parent, unit, tier, side);
                fb.ModelKey = "__grey__";
                fb.UnitDef = unit;
                fb.Tier = tier;
                fb.Side = side;
                return fb;
            }

            var root = new GameObject("UnitVisual");
            root.transform.SetParent(parent, false);

            GameObject model = UnityEngine.Object.Instantiate(prefab, root.transform, false);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = side == TeamSide.Player ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one;

            // Remove colliders if any exist.
            Collider[] cols = model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                UnityEngine.Object.Destroy(cols[i]);
            }

            Material sharedMat = ToyMaterialLibrary.SharedMaterial;
            Renderer[] allRenderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                r.sharedMaterial = sharedMat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            Transform baseTr = FindChildRecursive(model.transform, "base");
            Transform bodyTr = FindChildRecursive(model.transform, "body");
            Transform headTr = FindChildRecursive(model.transform, "head");
            Transform armLTr = FindChildRecursive(model.transform, "armL");
            Transform armRTr = FindChildRecursive(model.transform, "armR");
            Transform weaponTr = FindChildRecursive(model.transform, "weapon");
            Transform capeTr = FindChildRecursive(model.transform, "cape");
            Transform wingsTr = FindChildRecursive(model.transform, "wings");
            Transform tier2TrimTr = FindChildRecursive(model.transform, "tier2_trim");
            Transform tier2CapeTr = FindChildRecursive(model.transform, "tier2_cape");
            Transform tier3CrestTr = FindChildRecursive(model.transform, "tier3_crest");
            Transform tier3LaurelTr = FindChildRecursive(model.transform, "tier3_laurel");
            Transform tier2RimTr = FindChildRecursive(model.transform, "tier2_rim");
            Transform tier3CrownTr = FindChildRecursive(model.transform, "tier3_crown");

            // Team ring around the unit base (uses pre-baked vertex colours + shared material).
            var ringGo = new GameObject("TeamRing");
            ringGo.transform.SetParent(root.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            ringGo.transform.localRotation = Quaternion.identity;
            ringGo.transform.localScale = Vector3.one;
            MeshFilter ringMf = ringGo.AddComponent<MeshFilter>();
            ringMf.sharedMesh = ToyMaterialLibrary.GetTeamRingMesh(side == TeamSide.Player);
            MeshRenderer ringMr = ringGo.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = sharedMat;
            ringMr.shadowCastingMode = ShadowCastingMode.Off;
            ringMr.receiveShadows = true;
            ringMr.lightProbeUsage = LightProbeUsage.Off;
            ringMr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            Renderer bodyRenderer = bodyTr != null ? bodyTr.GetComponent<Renderer>() : (allRenderers.Length > 0 ? allRenderers[0] : null);
            Renderer baseRenderer = baseTr != null ? baseTr.GetComponent<Renderer>() : ringMr;
            Renderer[] baseRenderers = baseTr != null ? baseTr.GetComponentsInChildren<Renderer>(true) : new Renderer[0];

            var visual = new UnitVisual(
                root,
                bodyTr != null ? bodyTr.gameObject : model,
                baseTr != null ? baseTr.gameObject : ringGo,
                bodyRenderer,
                baseRenderer)
            {
                UsesModel = true,
                ModelKey = unit.Id,
                ModelRoot = model.transform,
                BasePart = baseTr,
                BodyPart = bodyTr,
                HeadPart = headTr,
                ArmLPart = armLTr,
                ArmRPart = armRTr,
                WeaponPart = weaponTr,
                CapePart = capeTr,
                WingsPart = wingsTr,
                Tier2Trim = tier2TrimTr != null ? tier2TrimTr.gameObject : null,
                Tier2Cape = tier2CapeTr != null ? tier2CapeTr.gameObject : null,
                Tier3Crest = tier3CrestTr != null ? tier3CrestTr.gameObject : null,
                Tier3Laurel = tier3LaurelTr != null ? tier3LaurelTr.gameObject : null,
                Tier2Rim = tier2RimTr != null ? tier2RimTr.gameObject : null,
                Tier3Crown = tier3CrownTr != null ? tier3CrownTr.gameObject : null,
                TeamRingRenderer = ringMr,
                TeamRingFilter = ringMf,
                AllRenderers = allRenderers,
                BaseRenderers = baseRenderers
            };

            if (bodyTr != null)
            {
                visual.BodyRestPos = bodyTr.localPosition;
                visual.BodyRestRot = bodyTr.localRotation;
                visual.BodyRestScale = bodyTr.localScale;
            }
            if (headTr != null) visual.HeadRestRot = headTr.localRotation;
            if (armLTr != null) visual.ArmLRestRot = armLTr.localRotation;
            if (armRTr != null) visual.ArmRRestRot = armRTr.localRotation;
            if (capeTr != null) visual.CapeRestRot = capeTr.localRotation;
            if (wingsTr != null) visual.WingsRestRot = wingsTr.localRotation;

            Configure(visual, unit, tier, side);
            return visual;
        }

        /// <summary>
        /// Keeps tall figures compact so no front-row troop hides more than a third
        /// of the troop behind it. Never scales below 0.85.
        /// </summary>
        public static float GetUnitVisualScale(UnitDef unit)
        {
            if (unit == null || string.IsNullOrEmpty(unit.Id))
            {
                return 1.0f;
            }
            switch (unit.Id)
            {
                case "F02": // Frost Witch (tall bent hat + moon staff ~1.74m)
                case "F04": // Winter Spirit (halo top ~1.74m)
                    return 0.86f;
                case "G01": // Treant (tall leafy crown ~1.73m)
                    return 0.87f;
                case "G02": // Thorn Archer (tall twin-leaf bow ~1.70m)
                case "E02": // Flame Knight (overhead greatsword ~1.88m)
                    return 0.88f;
                case "E03": // Fire Mage (flame orb staff ~1.60m)
                case "E04": // Phoenix (tall crest ~1.60m)
                case "F01": // Ice Knight (tall plume ~1.61m)
                    return 0.90f;
                default:
                    return 1.0f;
            }
        }

        public static float RankScale(int tier)
        {
            return tier <= 1 ? 0.94f : tier == 2 ? 1.06f : tier == 3 ? 1.17f : tier == 4 ? 1.21f : 1.25f;
        }

        private UnitVisual CreateIms3dUnit(Transform parent, UnitDef unit, int tier, TeamSide side, Ims3dModel model)
        {
            var root = new GameObject("UnitVisual");
            root.transform.SetParent(parent, false);

            float restYaw = GetIms3dBaseYaw(side);
            Vector3 baseCenter = model.BaseBounds.center;
            float baseMinY = model.BaseBounds.min.y;
            float baseMaxY = model.BaseBounds.max.y;
            float baseHeight = Mathf.Max(0f, baseMaxY - baseMinY);

            var modelPivot = new GameObject("Model");
            modelPivot.transform.SetParent(root.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            modelPivot.transform.localRotation = Quaternion.identity;
            modelPivot.transform.localScale = Vector3.one;

            Ims3dMeshData baseMeshData;
            bool hasSeparateBase = model.Meshes.Length > 1 && model.TryGetMesh("Base", out baseMeshData) && baseMeshData != null && baseMeshData.Mesh != null;

            Transform baseYawTr = null;
            GameObject baseStaticGo = null;
            Renderer baseStaticRend = null;
            if (hasSeparateBase)
            {
                var baseYawGo = new GameObject("BaseYawPivot");
                baseYawGo.transform.SetParent(modelPivot.transform, false);
                baseYawGo.transform.localPosition = Vector3.zero;
                baseYawGo.transform.localRotation = Quaternion.Euler(0f, restYaw, 0f);
                baseYawGo.transform.localScale = Vector3.one;
                baseYawTr = baseYawGo.transform;

                baseStaticGo = model.CreateStaticMeshInstance(baseYawGo.transform, "Base", "BaseStatic", castShadows: true, withOutline: true);
                if (baseStaticGo != null)
                {
                    baseStaticGo.transform.localPosition = new Vector3(-baseCenter.x, -baseMinY, -baseCenter.z);
                    baseStaticGo.transform.localRotation = Quaternion.identity;
                    baseStaticGo.transform.localScale = Vector3.one;
                    baseStaticRend = baseStaticGo.GetComponent<Renderer>();
                }
            }

            float baseRadiusLocal = Mathf.Max(0.2f, Mathf.Max(model.BaseBounds.extents.x, model.BaseBounds.extents.z));
            var tiltPivotGo = new GameObject("TiltPivot");
            tiltPivotGo.transform.SetParent(modelPivot.transform, false);
            tiltPivotGo.transform.localPosition = hasSeparateBase
                ? new Vector3(0f, baseHeight, 0f)
                : new Vector3(0f, 0f, -baseRadiusLocal);
            tiltPivotGo.transform.localRotation = Quaternion.Euler(Ims3dUnitTiltDegrees, 0f, 0f);
            tiltPivotGo.transform.localScale = Vector3.one;

            var yawPivotGo = new GameObject("YawPivot");
            yawPivotGo.transform.SetParent(tiltPivotGo.transform, false);
            yawPivotGo.transform.localPosition = hasSeparateBase
                ? Vector3.zero
                : new Vector3(0f, 0f, baseRadiusLocal);
            yawPivotGo.transform.localRotation = Quaternion.Euler(0f, restYaw, 0f);
            yawPivotGo.transform.localScale = Vector3.one;

            Ims3dInstance inst = model.CreateInstance(yawPivotGo.transform, "Ims3dRig");
            inst.Root.transform.localPosition = hasSeparateBase
                ? new Vector3(-baseCenter.x, -baseMaxY, -baseCenter.z)
                : new Vector3(-baseCenter.x, -baseMinY, -baseCenter.z);
            inst.Root.transform.localRotation = Quaternion.identity;
            inst.Root.transform.localScale = Vector3.one;

            GameObject bodyGo = inst.Root;
            GameObject baseGo = baseStaticGo != null ? baseStaticGo : inst.Root;
            Renderer bodyRend = inst.Renderers.Length > 0 ? inst.Renderers[0] : null;
            Renderer baseRend = baseStaticRend != null ? baseStaticRend : bodyRend;
            var activeRenderers = new List<Renderer>(inst.Renderers.Length + 1);
            for (int i = 0; i < model.Meshes.Length && i < inst.Renderers.Length; i++)
            {
                if (string.Equals(model.Meshes[i].Name, "Body", StringComparison.Ordinal))
                {
                    bodyGo = inst.Renderers[i].gameObject;
                    bodyRend = inst.Renderers[i];
                }
                else if (string.Equals(model.Meshes[i].Name, "Base", StringComparison.Ordinal))
                {
                    if (hasSeparateBase && baseStaticGo != null)
                    {
                        inst.Renderers[i].enabled = false;
                        continue;
                    }
                    baseGo = inst.Renderers[i].gameObject;
                    baseRend = inst.Renderers[i];
                }
                activeRenderers.Add(inst.Renderers[i]);
            }
            if (baseStaticRend != null)
            {
                activeRenderers.Add(baseStaticRend);
            }

            // Dark pill star plate on the front of the base, matching the target picture (no orange rank rings).
            var plateGo = new GameObject("RankPlate");
            plateGo.transform.SetParent(root.transform, false);
            plateGo.transform.localRotation = Ims3dPlateTilt;
            plateGo.transform.localScale = Vector3.one;

            var plateBgGo = new GameObject("Bg");
            plateBgGo.transform.SetParent(plateGo.transform, false);
            plateBgGo.transform.localPosition = Vector3.zero;
            plateBgGo.transform.localRotation = Quaternion.identity;
            plateBgGo.transform.localScale = Vector3.one;

            Sprite pillSprite = PaintedUi.Sprite("pill_dark");
            SpriteRenderer plateBg = plateBgGo.AddComponent<SpriteRenderer>();
            plateBg.sprite = pillSprite;
            plateBg.sortingOrder = 5;
            if (pillSprite != null && pillSprite.border.sqrMagnitude > 0.01f)
            {
                plateBg.drawMode = SpriteDrawMode.Sliced;
            }

            Sprite starSprite = PaintedUi.Sprite("ic_star");
            var stars = new SpriteRenderer[5];
            for (int i = 0; i < 5; i++)
            {
                string starName = i == 1 ? "tier2_trim" : i == 2 ? "tier3_crest" : ("Star_" + (i + 1));
                var starGo = new GameObject(starName);
                starGo.transform.SetParent(plateGo.transform, false);
                starGo.transform.localRotation = Quaternion.identity;
                SpriteRenderer sr = starGo.AddComponent<SpriteRenderer>();
                sr.sprite = starSprite;
                sr.sortingOrder = 6;
                starGo.SetActive(false);
                stars[i] = sr;
            }

            var visual = new UnitVisual(root, bodyGo, baseGo, bodyRend, baseRend)
            {
                UsesModel = true,
                UsesIms3d = true,
                ModelKey = unit.Id,
                ModelRoot = modelPivot.transform,
                TiltPivot = tiltPivotGo.transform,
                YawPivot = yawPivotGo.transform,
                BaseStatic = baseYawTr,
                CurrentYaw = restYaw,
                TargetYaw = restYaw,
                Ims3dInstance = inst,
                Ims3dPlayer = inst.Player,
                Tier2Trim = stars[1].gameObject,
                Tier3Crest = stars[2].gameObject,
                RankPlate = plateGo,
                RankPlateBg = plateBg,
                RankPlateStars = stars,
                AllRenderers = activeRenderers.ToArray(),
                BaseRenderers = baseStaticRend != null ? new Renderer[] { baseStaticRend } : new Renderer[0]
            };

            Configure(visual, unit, tier, side);
            return visual;
        }

        private static void UpdateIms3dRankPlate(UnitVisual visual, int tier, TeamSide side)
        {
            int clampedTier = Mathf.Clamp(tier, 1, 5);
            if (visual.RankPlate == null || visual.RankPlateBg == null || visual.RankPlateStars == null)
            {
                return;
            }
            Ims3dModel imsModel = visual.Ims3dInstance != null ? visual.Ims3dInstance.Model : null;
            float baseWidth = 1f;
            if (imsModel != null)
            {
                baseWidth = Mathf.Max(imsModel.BaseBounds.size.x, imsModel.BaseBounds.size.z);
                if (baseWidth < 0.01f)
                {
                    baseWidth = Mathf.Max(imsModel.RestBounds.size.x, imsModel.RestBounds.size.z);
                }
                if (baseWidth < 0.01f)
                {
                    baseWidth = 1f;
                }
            }
            float baseRadius = baseWidth * visual.BaseScale * 0.5f;
            Vector3 camFwd = Quaternion.Euler(BoardView3D.Ims3dCameraPitch, 0f, 0f) * Vector3.forward;
            // Shift along -camFwd past the troop one row nearer, so a tall troop never hides the rank behind it (screen pos unchanged in ortho).
            visual.RankPlate.transform.localPosition = new Vector3(0f, 0.04f, Ims3dUnitForwardOffsetZ - baseRadius - 0.02f) - camFwd * 3f;
            visual.RankPlate.transform.localRotation = Ims3dPlateTilt;

            float starWorldSize = clampedTier >= 5 ? 0.155f : 0.175f;
            float starStep = clampedTier >= 5 ? 0.165f : 0.185f;
            const float plateH = 0.26f;
            float plateW = Mathf.Max(0.42f, (clampedTier - 1) * starStep + starWorldSize + 0.22f);

            Sprite pillSprite = visual.RankPlateBg.sprite;
            if (pillSprite != null)
            {
                if (visual.RankPlateBg.drawMode == SpriteDrawMode.Sliced)
                {
                    float s = plateH / Mathf.Max(0.01f, pillSprite.bounds.size.y);
                    visual.RankPlateBg.transform.localScale = new Vector3(s, s, 1f);
                    visual.RankPlateBg.size = new Vector2(plateW / s, plateH / s);
                }
                else
                {
                    float sx = plateW / Mathf.Max(0.01f, pillSprite.bounds.size.x);
                    float sy = plateH / Mathf.Max(0.01f, pillSprite.bounds.size.y);
                    visual.RankPlateBg.transform.localScale = new Vector3(sx, sy, 1f);
                }
            }
            LayoutRankStars(visual, clampedTier, starWorldSize, starStep);
        }

        private static void LayoutRankStars(UnitVisual visual, int clampedTier, float starSize, float starStep)
        {
            float startX = -((clampedTier - 1) * starStep) * 0.5f;
            for (int i = 0; i < visual.RankPlateStars.Length; i++)
            {
                SpriteRenderer sr = visual.RankPlateStars[i];
                if (sr == null) continue;
                bool active = i < clampedTier;
                sr.gameObject.SetActive(active);
                if (!active) continue;
                float natW = sr.sprite != null ? Mathf.Max(0.01f, sr.sprite.bounds.size.x) : 1f;
                float sc = starSize / natW;
                sr.transform.localPosition = new Vector3(startX + i * starStep, 0f, -0.01f);
                sr.transform.localScale = new Vector3(sc, sc, 1f);
            }
        }

        public void Configure(UnitVisual visual, UnitDef unit, int tier, TeamSide side)
        {
            if (visual == null)
            {
                return;
            }
            if (!visual.UsesModel)
            {
                _fallback.Configure(visual, unit, tier, side);
                visual.UnitDef = unit;
                visual.Tier = tier;
                visual.Side = side;
                return;
            }
            if (visual.UsesIms3d)
            {
                int imsTier = Mathf.Clamp(tier, 1, 5);
                visual.UnitDef = unit;
                visual.Tier = imsTier;
                visual.Side = side;

                Ims3dModel imsModel = visual.Ims3dInstance != null ? visual.Ims3dInstance.Model : null;
                float imsScale = ComputeIms3dUnitScale(imsModel, imsTier);
                visual.BaseScale = imsScale;
                visual.BaseTierTint = Color.white;

                float restYaw = GetIms3dBaseYaw(side);
                visual.CurrentYaw = restYaw;
                visual.TargetYaw = restYaw;
                visual.TurnHoldTimer = 0f;
                if (visual.ModelRoot != null)
                {
                    visual.ModelRoot.localRotation = visual.YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, restYaw, 0f);
                    visual.ModelRoot.localScale = Vector3.one * imsScale;
                }
                float localForwardZ = imsScale > 0.01f ? (Ims3dUnitForwardOffsetZ / imsScale) : Ims3dUnitForwardOffsetZ;
                if (visual.TiltPivot != null)
                {
                    Vector3 tp = visual.TiltPivot.localPosition;
                    tp.z = visual.BaseStatic != null
                        ? localForwardZ
                        : (-Mathf.Max(0.2f, imsModel != null ? Mathf.Max(imsModel.BaseBounds.extents.x, imsModel.BaseBounds.extents.z) : 0.2f) + localForwardZ);
                    visual.TiltPivot.localPosition = tp;
                    visual.TiltPivot.localRotation = Quaternion.Euler(Ims3dUnitTiltDegrees, 0f, 0f);
                }
                if (visual.YawPivot != null)
                {
                    visual.YawPivot.localRotation = Quaternion.Euler(0f, restYaw, 0f);
                }
                if (visual.BaseStatic != null)
                {
                    visual.BaseStatic.localPosition = new Vector3(0f, 0f, localForwardZ);
                    visual.BaseStatic.localRotation = Quaternion.Euler(0f, restYaw, 0f);
                }
                float baseWidth = 1f;
                if (imsModel != null)
                {
                    baseWidth = Mathf.Max(imsModel.BaseBounds.size.x, imsModel.BaseBounds.size.z);
                    if (baseWidth < 0.01f) baseWidth = Mathf.Max(imsModel.RestBounds.size.x, imsModel.RestBounds.size.z);
                    if (baseWidth < 0.01f) baseWidth = 1f;
                }
                float topY = imsModel != null ? ((imsModel.RestBounds.max.y - imsModel.BaseBounds.min.y) * imsScale + 0.14f) : (1.48f * imsScale);
                visual.LabelAnchorOffset = new Vector3(0f, topY, Ims3dUnitForwardOffsetZ);
                visual.FootAnchorOffset = new Vector3(0f, 0.04f, Ims3dUnitForwardOffsetZ - baseWidth * imsScale * 0.5f);
                visual.Root.name = unit != null ? ("Unit_" + side + "_" + unit.Id + "_T" + imsTier) : "Unit";
                UpdateIms3dRankPlate(visual, imsTier, side);
                visual.ResetTransientAnimations();
                return;
            }

            int clampedTier = Mathf.Clamp(tier, 1, 5);
            visual.UnitDef = unit;
            visual.Tier = clampedTier;
            visual.Side = side;

            float scale = GetUnitVisualScale(unit);
            Color baseTint = Color.white;
            // Rank must be plain at a glance: each rank is bigger, on top of the gold rim and crown.
            scale *= RankScale(clampedTier);
            if (clampedTier == 4)
            {
                baseTint = ToyMaterialLibrary.BronzeRimTint;
            }
            else if (clampedTier >= 5)
            {
                baseTint = ToyMaterialLibrary.GoldRimTint;
            }
            visual.BaseScale = scale;
            visual.BaseTierTint = baseTint;

            if (visual.ModelRoot != null)
            {
                visual.ModelRoot.localRotation = side == TeamSide.Player ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                visual.ModelRoot.localScale = Vector3.one * scale;
            }
            if (visual.TeamRingFilter != null)
            {
                visual.TeamRingFilter.sharedMesh = ToyMaterialLibrary.GetTeamRingMesh(side == TeamSide.Player);
            }
            if (visual.TeamRingRenderer != null)
            {
                visual.TeamRingRenderer.transform.localScale = Vector3.one * Mathf.Max(0.96f, scale);
                ToyMaterialLibrary.ApplyBlock(visual.TeamRingRenderer, baseTint, 0f, 0f);
            }

            bool showT2 = clampedTier >= 2;
            bool showT3 = clampedTier >= 3;
            if (visual.Tier2Trim != null) visual.Tier2Trim.SetActive(showT2);
            if (visual.Tier2Cape != null) visual.Tier2Cape.SetActive(showT2);
            if (visual.Tier3Crest != null) visual.Tier3Crest.SetActive(showT3);
            if (visual.Tier3Laurel != null) visual.Tier3Laurel.SetActive(showT3);
            if (visual.Tier2Rim != null) visual.Tier2Rim.SetActive(showT2);
            if (visual.Tier3Crown != null) visual.Tier3Crown.SetActive(showT3);

            // Reset property blocks on body/parts and apply tier rim tint on base.
            ToyMaterialLibrary.ApplyBlockToMany(visual.AllRenderers, Color.white, 0f, 0f);
            if (clampedTier >= 4 && visual.BaseRenderers != null)
            {
                ToyMaterialLibrary.ApplyBlockToMany(visual.BaseRenderers, baseTint, 0f, 0f);
            }

            visual.LabelAnchorOffset = new Vector3(0f, 1.48f * scale, 0f);
            visual.FootAnchorOffset = new Vector3(0f, 0.04f, -0.44f * Mathf.Max(0.95f, scale));
            visual.Root.name = unit != null ? ("Unit_" + side + "_" + unit.Id + "_T" + clampedTier) : "Unit";
            visual.ResetTransientAnimations();
        }

        private GameObject LoadPrefab(UnitDef unit)
        {
            if (unit == null)
            {
                return null;
            }
            GameObject prefab;
            if (_prefabCache.TryGetValue(unit.Id, out prefab))
            {
                return prefab;
            }
            string path = GetModelResourcePath(unit);
            prefab = Resources.Load<GameObject>(path);
            _prefabCache[unit.Id] = prefab;
            return prefab;
        }

        internal static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null)
            {
                return null;
            }
            if (string.Equals(root.name, exactName, StringComparison.Ordinal))
            {
                return root;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }

    public sealed class ModelFortFactory : IFortVisualFactory
    {
        private readonly Dictionary<FortRule, GameObject> _prefabCache = new Dictionary<FortRule, GameObject>();
        private readonly GreyFortVisualFactory _fallback = new GreyFortVisualFactory();
        private GameObject _runeSealPrefab;
        private bool _runeSealLoaded;

        public static string GetFortResourcePath(FortRule rule)
        {
            switch (rule)
            {
                case FortRule.GATE: return "Models/IMS_Env_GateFort";
                case FortRule.RUNE: return "Models/IMS_Env_RuneCitadel";
                case FortRule.TWIN: return "Models/IMS_Env_TwinSpires";
                case FortRule.LIVING: return "Models/IMS_Env_LivingFortress";
                case FortRule.CRYSTAL: return "Models/IMS_Env_CrystalSanctuary";
                default: return "Models/IMS_Env_GateFort";
            }
        }

        public static bool ValidateFortModel(FortRule rule, out string error)
        {
            string path = GetFortResourcePath(rule);
            GameObject prefab = Resources.Load<GameObject>(path);
            if (prefab == null)
            {
                error = "Missing fort model resource: " + path;
                return false;
            }

            Transform t = prefab.transform;
            string[] common = new string[] { "door_left", "door_right", "flag" };
            for (int i = 0; i < common.Length; i++)
            {
                if (ModelUnitFactory.FindChildRecursive(t, common[i]) == null)
                {
                    error = path + " missing child '" + common[i] + "'.";
                    return false;
                }
            }

            string[] specific = GetRuleRequiredChildren(rule);
            for (int i = 0; i < specific.Length; i++)
            {
                if (ModelUnitFactory.FindChildRecursive(t, specific[i]) == null)
                {
                    error = path + " missing child '" + specific[i] + "'.";
                    return false;
                }
            }

            error = null;
            return true;
        }

        private static string[] GetRuleRequiredChildren(FortRule rule)
        {
            switch (rule)
            {
                case FortRule.GATE:
                    return new string[] { "flag_r" };
                case FortRule.RUNE:
                    return new string[] { "seal", "gem_ember", "gem_grove", "gem_frost" };
                case FortRule.TWIN:
                    return new string[] { "seal_l", "seal_r", "flag_r" };
                case FortRule.LIVING:
                    return new string[] { "core" };
                case FortRule.CRYSTAL:
                    return new string[] { "crystal_0", "crystal_1", "crystal_2", "flag_r" };
                default:
                    return new string[0];
            }
        }

        public FortVisual Create(Transform parent, FortRule rule)
        {
            if (rule == FortRule.GATE)
            {
                Ims3dModel ims3dFort = Ims3dModel.Load(Ims3dModel.ResourcesFolder + "Fort");
                if (ims3dFort != null)
                {
                    var fortRoot = new GameObject("Fort_" + rule.ToString());
                    fortRoot.transform.SetParent(parent, false);
                    var imsVisual = new FortVisual(fortRoot, fortRoot, fortRoot, fortRoot);
                    PopulateIms3dFort(imsVisual, ims3dFort, rule);
                    return imsVisual;
                }
            }

            GameObject prefab = LoadPrefab(rule);
            if (prefab == null)
            {
                FortVisual fb = _fallback.Create(parent, rule);
                fb.Rule = rule;
                return fb;
            }

            var root = new GameObject("Fort_" + rule.ToString());
            root.transform.SetParent(parent, false);
            return BuildModelFort(root, prefab, rule);
        }

        public void Configure(FortVisual visual, FortRule rule)
        {
            if (visual == null)
            {
                return;
            }
            if (!visual.UsesModel)
            {
                _fallback.Configure(visual, rule);
                visual.Rule = rule;
                return;
            }
            if (visual.Rule == rule && visual.UsesIms3d && visual.Ims3dInstance != null)
            {
                visual.ResetSiegeState();
                return;
            }
            if (visual.Rule == rule && visual.ModelRoot != null)
            {
                if (visual.DoorLeft != null) visual.DoorLeft.gameObject.SetActive(true);
                if (visual.DoorRight != null) visual.DoorRight.gameObject.SetActive(true);
                visual.ResetSiegeState();
                return;
            }

            // Rule changed: rebuild model children inside existing Root.
            for (int i = visual.Root.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(visual.Root.transform.GetChild(i).gameObject);
            }
            visual.UsesIms3d = false;
            visual.Ims3dInstance = null;
            visual.Ims3dPlayer = null;
            visual.Ims3dBreakStage = 0;
            visual.BreakDustOffsets = null;
            visual.Ims3dFrontOffsetZ = 0f;
            visual.Ims3dBaseRotation = Quaternion.identity;
            visual.Root.transform.localRotation = Quaternion.identity;

            if (rule == FortRule.GATE)
            {
                Ims3dModel ims3dFort = Ims3dModel.Load(Ims3dModel.ResourcesFolder + "Fort");
                if (ims3dFort != null)
                {
                    PopulateIms3dFort(visual, ims3dFort, rule);
                    visual.Root.name = "Fort_" + rule.ToString();
                    return;
                }
            }

            GameObject prefab = LoadPrefab(rule);
            if (prefab != null)
            {
                PopulateModelFort(visual, prefab, rule);
                visual.Root.name = "Fort_" + rule.ToString();
            }
        }

        private void PopulateIms3dFort(FortVisual visual, Ims3dModel model, FortRule rule)
        {
            visual.Rule = rule;
            visual.UsesModel = true;
            visual.UsesIms3d = true;
            visual.Ims3dBreakStage = 0;

            // IMS3D models already face -Z (toward the player/camera). Tilt the fort root back 20 deg around its ground front edge.
            float fortScale = ModelUnitFactory.ComputeIms3dFortScale(model);
            float frontZ = model.RestBounds.min.z * fortScale;
            float baseMinY = model.RestBounds.min.y * fortScale;
            visual.Ims3dFrontOffsetZ = frontZ;
            visual.Ims3dBaseRotation = Quaternion.Euler(ModelUnitFactory.Ims3dFortTiltDegrees, 0f, 0f);
            visual.Root.transform.localRotation = visual.Ims3dBaseRotation;

            Ims3dInstance inst = model.CreateInstance(visual.Root.transform, "Model");
            inst.Root.transform.localPosition = new Vector3(0f, -baseMinY, -frontZ);
            inst.Root.transform.localRotation = Quaternion.identity;
            inst.Root.transform.localScale = Vector3.one * fortScale;

            visual.ModelRoot = inst.Root.transform;
            visual.Ims3dInstance = inst;
            visual.Ims3dPlayer = inst.Player;
            visual.DoorLeft = null;
            visual.DoorRight = null;
            visual.Seal = null;
            visual.SealL = null;
            visual.SealR = null;
            visual.GemEmber = null;
            visual.GemGrove = null;
            visual.GemFrost = null;
            visual.Core = null;
            visual.Crystals = null;
            visual.CrystalRestScales = null;
            visual.CrystalRestPositions = null;
            visual.CrystalRenderers = null;

            // Anchor empty flag poles so EnsureCapturedFlags displays the player victory banners on Break3.
            float flagY = Mathf.Clamp(model.RestBounds.max.y * 0.62f, 1.5f, 2.8f);
            var flagL = new GameObject("flag");
            flagL.transform.SetParent(inst.Root.transform, false);
            flagL.transform.localPosition = new Vector3(-1.35f, flagY, -0.55f);
            flagL.transform.localRotation = Quaternion.identity;
            flagL.transform.localScale = Vector3.one;

            var flagR = new GameObject("flag_r");
            flagR.transform.SetParent(inst.Root.transform, false);
            flagR.transform.localPosition = new Vector3(1.35f, flagY, -0.55f);
            flagR.transform.localRotation = Quaternion.identity;
            flagR.transform.localScale = Vector3.one;

            visual.Flag = flagL.transform;
            visual.FlagR = flagR.transform;
            visual.FlagRestRot = Quaternion.identity;
            visual.FlagRRestRot = Quaternion.identity;
            visual.FlagRenderers = new Renderer[0];
            visual.SealRenderers = new Renderer[0];
            visual.SealLRenderers = new Renderer[0];
            visual.SealRRenderers = new Renderer[0];
            visual.CoreRenderers = new Renderer[0];
            visual.GemEmberRenderers = new Renderer[0];
            visual.GemGroveRenderers = new Renderer[0];
            visual.GemFrostRenderers = new Renderer[0];

            var dustOffsets = new Vector3[3]
            {
                new Vector3(-0.7f, 2.0f, -0.5f),
                new Vector3(0.0f, 1.0f, -0.6f),
                new Vector3(0.0f, 1.8f, -0.3f)
            };
            Vector3 fortLocalShift = new Vector3(0f, -baseMinY, -frontZ);
            Ims3dMeshData md;
            if (model.TryGetMesh("Tower", out md) && md.VertexCount > 0) dustOffsets[0] = visual.Ims3dBaseRotation * (md.RestBounds.center * fortScale + fortLocalShift);
            if (model.TryGetMesh("Doors", out md) && md.VertexCount > 0) dustOffsets[1] = visual.Ims3dBaseRotation * (md.RestBounds.center * fortScale + fortLocalShift);
            if (model.TryGetMesh("Keep", out md) && md.VertexCount > 0) dustOffsets[2] = visual.Ims3dBaseRotation * (md.RestBounds.center * fortScale + fortLocalShift);
            visual.BreakDustOffsets = dustOffsets;

            visual.LabelAnchorOffset = new Vector3(0f, Mathf.Max(2.5f, (model.RestBounds.max.y - model.RestBounds.min.y) * fortScale + 0.35f), 0f);
            visual.ResetSiegeState();
        }

        private FortVisual BuildModelFort(GameObject root, GameObject prefab, FortRule rule)
        {
            var visual = new FortVisual(root, root, root, root) { UsesModel = true };
            PopulateModelFort(visual, prefab, rule);
            return visual;
        }

        private void PopulateModelFort(FortVisual visual, GameObject prefab, FortRule rule)
        {
            visual.Rule = rule;
            visual.UsesModel = true;

            GameObject model = UnityEngine.Object.Instantiate(prefab, visual.Root.transform, false);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            // Fort FBX faces +Z; rotate 180 deg so doors & seals face -Z (player/camera).
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one;

            Collider[] cols = model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                UnityEngine.Object.Destroy(cols[i]);
            }

            // Attach standalone RuneSeal disc onto GateFort arch keystone if absent.
            Transform seal = ModelUnitFactory.FindChildRecursive(model.transform, "seal");
            if (rule == FortRule.GATE && seal == null)
            {
                GameObject sealPrefab = LoadRuneSealPrefab();
                if (sealPrefab != null)
                {
                    GameObject sealGo = UnityEngine.Object.Instantiate(sealPrefab, model.transform, false);
                    sealGo.name = "seal";
                    sealGo.transform.localPosition = new Vector3(0f, 2.08f, 0.56f);
                    sealGo.transform.localRotation = Quaternion.identity;
                    sealGo.transform.localScale = Vector3.one * 1.15f;
                    seal = sealGo.transform;
                }
            }

            Material sharedMat = ToyMaterialLibrary.SharedMaterial;
            Renderer[] allRenderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                r.sharedMaterial = sharedMat;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            // Recess the backing just behind the door leaves.
            var interior = GameObject.CreatePrimitive(PrimitiveType.Cube);
            interior.name = "GateInterior";
            UnityEngine.Object.Destroy(interior.GetComponent<Collider>());
            interior.transform.SetParent(model.transform, false);
            interior.transform.localPosition = new Vector3(0f, 0.85f, 0.07f);
            interior.transform.localScale = new Vector3(1.54f, 1.74f, 0.07f);
            var backing = interior.GetComponent<Renderer>();
            backing.sharedMaterial = GreyMaterialFactory.GetUnlit(0.12f);
            var block = new MaterialPropertyBlock();
            Color brown = new Color(0.16f, 0.065f, 0.035f);
            block.SetColor("_BaseColor", brown);
            block.SetColor("_Color", brown);
            backing.SetPropertyBlock(block);

            visual.ModelRoot = model.transform;
            visual.DoorLeft = ModelUnitFactory.FindChildRecursive(model.transform, "door_left");
            visual.DoorRight = ModelUnitFactory.FindChildRecursive(model.transform, "door_right");
            visual.Flag = ModelUnitFactory.FindChildRecursive(model.transform, "flag");
            visual.FlagR = ModelUnitFactory.FindChildRecursive(model.transform, "flag_r");
            visual.Seal = seal;
            visual.SealL = ModelUnitFactory.FindChildRecursive(model.transform, "seal_l");
            visual.SealR = ModelUnitFactory.FindChildRecursive(model.transform, "seal_r");
            visual.GemEmber = ModelUnitFactory.FindChildRecursive(model.transform, "gem_ember");
            visual.GemGrove = ModelUnitFactory.FindChildRecursive(model.transform, "gem_grove");
            visual.GemFrost = ModelUnitFactory.FindChildRecursive(model.transform, "gem_frost");
            visual.Core = ModelUnitFactory.FindChildRecursive(model.transform, "core");

            Transform c0 = ModelUnitFactory.FindChildRecursive(model.transform, "crystal_0");
            Transform c1 = ModelUnitFactory.FindChildRecursive(model.transform, "crystal_1");
            Transform c2 = ModelUnitFactory.FindChildRecursive(model.transform, "crystal_2");
            visual.Crystals = (c0 != null || c1 != null || c2 != null) ? new Transform[] { c0, c1, c2 } : null;

            visual.DoorLeftRestRot = visual.DoorLeft != null ? visual.DoorLeft.localRotation : Quaternion.identity;
            visual.DoorRightRestRot = visual.DoorRight != null ? visual.DoorRight.localRotation : Quaternion.identity;
            visual.FlagRestRot = visual.Flag != null ? visual.Flag.localRotation : Quaternion.identity;
            visual.FlagRRestRot = visual.FlagR != null ? visual.FlagR.localRotation : Quaternion.identity;
            visual.SealRestScale = visual.Seal != null ? visual.Seal.localScale : Vector3.one;
            visual.SealLRestScale = visual.SealL != null ? visual.SealL.localScale : Vector3.one;
            visual.SealRRestScale = visual.SealR != null ? visual.SealR.localScale : Vector3.one;
            visual.CoreRestScale = visual.Core != null ? visual.Core.localScale : Vector3.one;

            if (visual.Crystals != null)
            {
                visual.CrystalRestScales = new Vector3[visual.Crystals.Length];
                visual.CrystalRestPositions = new Vector3[visual.Crystals.Length];
                visual.CrystalRenderers = new Renderer[visual.Crystals.Length][];
                for (int i = 0; i < visual.Crystals.Length; i++)
                {
                    Transform c = visual.Crystals[i];
                    visual.CrystalRestScales[i] = c != null ? c.localScale : Vector3.one;
                    visual.CrystalRestPositions[i] = c != null ? c.localPosition : Vector3.zero;
                    visual.CrystalRenderers[i] = c != null ? c.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                }
            }
            else
            {
                visual.CrystalRestScales = null;
                visual.CrystalRestPositions = null;
                visual.CrystalRenderers = null;
            }

            var flagRends = new List<Renderer>();
            if (visual.Flag != null) flagRends.AddRange(visual.Flag.GetComponentsInChildren<Renderer>(true));
            if (visual.FlagR != null) flagRends.AddRange(visual.FlagR.GetComponentsInChildren<Renderer>(true));
            visual.FlagRenderers = flagRends.ToArray();

            visual.SealRenderers = visual.Seal != null ? visual.Seal.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            visual.SealLRenderers = visual.SealL != null ? visual.SealL.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            visual.SealRRenderers = visual.SealR != null ? visual.SealR.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            visual.CoreRenderers = visual.Core != null ? visual.Core.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            visual.GemEmberRenderers = visual.GemEmber != null ? visual.GemEmber.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            visual.GemGroveRenderers = visual.GemGrove != null ? visual.GemGrove.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            visual.GemFrostRenderers = visual.GemFrost != null ? visual.GemFrost.GetComponentsInChildren<Renderer>(true) : new Renderer[0];

            switch (rule)
            {
                case FortRule.TWIN:
                    visual.LabelAnchorOffset = new Vector3(0f, 3.80f, 0f);
                    break;
                case FortRule.RUNE:
                case FortRule.LIVING:
                case FortRule.CRYSTAL:
                    visual.LabelAnchorOffset = new Vector3(0f, 3.55f, 0f);
                    break;
                default:
                    visual.LabelAnchorOffset = new Vector3(0f, 3.25f, 0f);
                    break;
            }

            visual.ResetSiegeState();
        }

        private GameObject LoadPrefab(FortRule rule)
        {
            GameObject prefab;
            if (_prefabCache.TryGetValue(rule, out prefab))
            {
                return prefab;
            }
            prefab = Resources.Load<GameObject>(GetFortResourcePath(rule));
            _prefabCache[rule] = prefab;
            return prefab;
        }

        private GameObject LoadRuneSealPrefab()
        {
            if (!_runeSealLoaded)
            {
                _runeSealLoaded = true;
                _runeSealPrefab = Resources.Load<GameObject>("Models/IMS_Env_RuneSeal");
            }
            return _runeSealPrefab;
        }
    }
}
