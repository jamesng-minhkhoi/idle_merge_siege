using System.Collections.Generic;
using IMS.Domain;
using UnityEngine;

namespace IMS.View
{
    public interface IUnitVisualFactory
    {
        UnitVisual Create(Transform parent, UnitDef unit, int tier, TeamSide side);
        void Configure(UnitVisual visual, UnitDef unit, int tier, TeamSide side);
    }

    public interface IFortVisualFactory
    {
        FortVisual Create(Transform parent, FortRule rule);
        void Configure(FortVisual visual, FortRule rule);
    }

    public sealed class UnitVisual
    {
        public GameObject Root { get; }
        public GameObject Body { get; }
        public GameObject BasePlate { get; }
        public Renderer BodyRenderer { get; }
        public Renderer BaseRenderer { get; }
        public Vector3 LabelAnchorOffset { get; set; }
        public Vector3 FootAnchorOffset { get; set; }

        // Model & procedural animation metadata
        public bool UsesModel { get; set; }
        public bool UsesPainted { get; set; }
        public bool UsesIms3d { get; set; }
        public Ims3dInstance Ims3dInstance { get; set; }
        public Ims3dPlayer Ims3dPlayer { get; set; }
        public Vector3 LastWorldPos { get; set; }
        public bool HasLastWorldPos { get; set; }
        public float MoveGraceTimer { get; set; }
        public Renderer PaintedShadowRenderer { get; set; }
        public Texture2D PaintedTexture { get; set; }
        public float PaintedBaseTileWidth { get; set; } = -1f;
        public bool PaintedChilled { get; set; }
        public string ModelKey { get; set; }
        public int VisualId { get; set; }
        public UnitDef UnitDef { get; set; }
        public int Tier { get; set; }
        public TeamSide Side { get; set; }
        public Transform ModelRoot { get; set; }
        public Transform TiltPivot { get; set; }
        public Transform YawPivot { get; set; }
        public Transform BaseStatic { get; set; }
        public float CurrentYaw { get; set; }
        public float TargetYaw { get; set; }
        public float TurnHoldTimer { get; set; }
        public Transform BasePart { get; set; }
        public Transform BodyPart { get; set; }
        public Transform HeadPart { get; set; }
        public Transform ArmLPart { get; set; }
        public Transform ArmRPart { get; set; }
        public Transform WeaponPart { get; set; }
        public Transform CapePart { get; set; }
        public Transform WingsPart { get; set; }
        public GameObject Tier2Trim { get; set; }
        public GameObject Tier2Cape { get; set; }
        public GameObject Tier3Crest { get; set; }
        public GameObject Tier3Laurel { get; set; }
        public GameObject Tier2Rim { get; set; }
        public GameObject Tier3Crown { get; set; }
        public GameObject RankPlate { get; set; }
        public SpriteRenderer RankPlateBg { get; set; }
        public SpriteRenderer[] RankPlateStars { get; set; }
        public Renderer TeamRingRenderer { get; set; }
        public MeshFilter TeamRingFilter { get; set; }
        public Renderer[] AllRenderers { get; set; }
        public Renderer[] BaseRenderers { get; set; }
        public Color BaseTierTint { get; set; } = Color.white;
        public float BaseScale { get; set; } = 1f;

        // Rest transforms so procedural motion never drifts
        public Vector3 BodyRestPos { get; set; }
        public Quaternion BodyRestRot { get; set; } = Quaternion.identity;
        public Vector3 BodyRestScale { get; set; } = Vector3.one;
        public Quaternion HeadRestRot { get; set; } = Quaternion.identity;
        public Quaternion ArmLRestRot { get; set; } = Quaternion.identity;
        public Quaternion ArmRRestRot { get; set; } = Quaternion.identity;
        public Quaternion CapeRestRot { get; set; } = Quaternion.identity;
        public Quaternion WingsRestRot { get; set; } = Quaternion.identity;

        // Transient animation timers
        public float FlashTimer { get; set; }
        public float GreyAmount { get; set; }
        public float SquashTimer { get; set; }
        public float PopTimer { get; set; }
        public float LungeTimer { get; set; }
        public Vector3 LungeDir { get; set; }
        public float KnockbackTimer { get; set; }
        public Vector3 KnockbackDir { get; set; }
        public float HopTimer { get; set; }
        public bool Dying { get; set; }
        public float DeathTimer { get; set; }
        public bool Lifted { get; set; }
        public float DragTiltX { get; set; }
        public float DragTiltZ { get; set; }
        public float LastAppliedFlash { get; set; } = -1f;
        public float LastAppliedGrey { get; set; } = -1f;
        public float LastAppliedAlpha { get; set; } = -1f;
        public bool LastAppliedChilled { get; set; }
        public Color LastAppliedBaseTint { get; set; } = new Color(-1f, -1f, -1f, -1f);

        public UnitVisual(GameObject root, GameObject body, GameObject basePlate, Renderer bodyRenderer, Renderer baseRenderer)
        {
            Root = root;
            Body = body;
            BasePlate = basePlate;
            BodyRenderer = bodyRenderer;
            BaseRenderer = baseRenderer;
            LabelAnchorOffset = new Vector3(0f, 1.05f, 0f);
            FootAnchorOffset = new Vector3(0f, 0.04f, -0.46f);
        }

        public Vector3 GetWorldLabelPosition()
        {
            return Root.transform.position + LabelAnchorOffset;
        }

        public Vector3 GetWorldFootPosition()
        {
            return Root.transform.position + FootAnchorOffset;
        }

        public void ResetTransientAnimations()
        {
            FlashTimer = 0f;
            GreyAmount = 0f;
            SquashTimer = 0f;
            PopTimer = 0f;
            LungeTimer = 0f;
            KnockbackTimer = 0f;
            HopTimer = 0f;
            Dying = false;
            DeathTimer = 0f;
            Lifted = false;
            DragTiltX = 0f;
            DragTiltZ = 0f;
            LastAppliedFlash = -1f;
            LastAppliedGrey = -1f;
            LastAppliedAlpha = -1f;
            LastAppliedChilled = false;
            PaintedChilled = false;
            LastAppliedBaseTint = new Color(-1f, -1f, -1f, -1f);
            HasLastWorldPos = false;
            MoveGraceTimer = 0f;
            TurnHoldTimer = 0f;

            if (UsesIms3d)
            {
                float restYaw = ModelUnitFactory.GetIms3dBaseYaw(Side);
                CurrentYaw = restYaw;
                TargetYaw = restYaw;
                if (ModelRoot != null)
                {
                    ModelRoot.localPosition = Vector3.zero;
                    ModelRoot.localRotation = YawPivot != null ? Quaternion.identity : Quaternion.Euler(0f, restYaw, 0f);
                    ModelRoot.localScale = Vector3.one * BaseScale;
                }
                if (TiltPivot != null)
                {
                    TiltPivot.localRotation = Quaternion.Euler(ModelUnitFactory.Ims3dUnitTiltDegrees, 0f, 0f);
                }
                if (YawPivot != null)
                {
                    YawPivot.localRotation = Quaternion.Euler(0f, restYaw, 0f);
                }
                if (BaseStatic != null)
                {
                    BaseStatic.localRotation = Quaternion.Euler(0f, restYaw, 0f);
                }
            }
            else if (ModelRoot != null)
            {
                ModelRoot.localPosition = Vector3.zero;
                if (!UsesPainted)
                {
                    ModelRoot.localRotation = Side == TeamSide.Player ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                }
                ModelRoot.localScale = Vector3.one * BaseScale;
            }
            if (UsesIms3d && Ims3dPlayer != null)
            {
                Ims3dPlayer.ResetToRest();
                Ims3dPlayer.Play(Ims3dPlayer.ClipStance, 0f);
            }
            if (RankPlate != null)
            {
                RankPlate.SetActive(true);
            }
            if (BodyPart != null)
            {
                BodyPart.localPosition = BodyRestPos;
                BodyPart.localRotation = BodyRestRot;
                BodyPart.localScale = BodyRestScale;
            }
            if (HeadPart != null) HeadPart.localRotation = HeadRestRot;
            if (ArmLPart != null) ArmLPart.localRotation = ArmLRestRot;
            if (ArmRPart != null) ArmRPart.localRotation = ArmRRestRot;
            if (CapePart != null) CapePart.localRotation = CapeRestRot;
            if (WingsPart != null) WingsPart.localRotation = WingsRestRot;
        }
    }

    public sealed class FortVisual
    {
        public GameObject Root { get; }
        public GameObject LeftSpire { get; }
        public GameObject RightSpire { get; }
        public GameObject CenterKeep { get; }
        public Vector3 LabelAnchorOffset { get; set; }

        public bool UsesModel { get; set; }
        public bool UsesIms3d { get; set; }
        public Ims3dInstance Ims3dInstance { get; set; }
        public Ims3dPlayer Ims3dPlayer { get; set; }
        public int Ims3dBreakStage { get; set; }
        public Vector3[] BreakDustOffsets { get; set; }
        public float Ims3dFrontOffsetZ { get; set; }
        public Quaternion Ims3dBaseRotation { get; set; } = Quaternion.identity;
        public FortRule Rule { get; set; }
        public Transform ModelRoot { get; set; }
        public Transform TiltPivot { get; set; }
        public Transform YawPivot { get; set; }
        public Transform BaseStatic { get; set; }
        public float CurrentYaw { get; set; }
        public float TargetYaw { get; set; }
        public float TurnHoldTimer { get; set; }
        public Transform DoorLeft { get; set; }
        public Transform DoorRight { get; set; }
        public Transform Flag { get; set; }
        public Transform FlagR { get; set; }
        public Transform Seal { get; set; }
        public Transform SealL { get; set; }
        public Transform SealR { get; set; }
        public Transform GemEmber { get; set; }
        public Transform GemGrove { get; set; }
        public Transform GemFrost { get; set; }
        public Transform Core { get; set; }
        public Transform[] Crystals { get; set; }

        public Quaternion DoorLeftRestRot { get; set; } = Quaternion.identity;
        public Quaternion DoorRightRestRot { get; set; } = Quaternion.identity;
        public Quaternion FlagRestRot { get; set; } = Quaternion.identity;
        public Quaternion FlagRRestRot { get; set; } = Quaternion.identity;
        public Vector3 SealRestScale { get; set; } = Vector3.one;
        public Vector3 SealLRestScale { get; set; } = Vector3.one;
        public Vector3 SealRRestScale { get; set; } = Vector3.one;
        public Vector3 CoreRestScale { get; set; } = Vector3.one;
        public Vector3[] CrystalRestScales { get; set; }
        public Vector3[] CrystalRestPositions { get; set; }

        public Renderer[] FlagRenderers { get; set; }
        public Renderer[] SealRenderers { get; set; }
        public Renderer[] SealLRenderers { get; set; }
        public Renderer[] SealRRenderers { get; set; }
        public Renderer[] CoreRenderers { get; set; }
        public Renderer[] GemEmberRenderers { get; set; }
        public Renderer[] GemGroveRenderers { get; set; }
        public Renderer[] GemFrostRenderers { get; set; }
        public Renderer[][] CrystalRenderers { get; set; }

        public float DoorOpenAmount { get; set; }
        public bool DoorsOpening { get; set; }
        public bool FlagCaptured { get; set; }
        public float SealPulseTimer { get; set; }
        public float LeftSealPulseTimer { get; set; }
        public float RightSealPulseTimer { get; set; }
        public float RegrowthTimer { get; set; }
        public Faction? PreferredFaction { get; set; }

        public FortVisual(GameObject root, GameObject leftSpire, GameObject rightSpire, GameObject centerKeep)
        {
            Root = root;
            LeftSpire = leftSpire;
            RightSpire = rightSpire;
            CenterKeep = centerKeep;
            LabelAnchorOffset = new Vector3(0f, 1.85f, 0f);
        }

        public Vector3 GetWorldLabelPosition()
        {
            return Root.transform.position + LabelAnchorOffset;
        }

        public void ResetSiegeState()
        {
            DoorOpenAmount = 0f;
            DoorsOpening = false;
            FlagCaptured = false;
            SealPulseTimer = 0f;
            LeftSealPulseTimer = 0f;
            RightSealPulseTimer = 0f;
            RegrowthTimer = 0f;
            PreferredFaction = null;
            if (UsesIms3d && Ims3dPlayer != null)
            {
                Ims3dPlayer.ResetToRest();
                Ims3dBreakStage = 0;
            }

            if (DoorLeft != null) DoorLeft.localRotation = DoorLeftRestRot;
            if (DoorRight != null) DoorRight.localRotation = DoorRightRestRot;
            if (Seal != null) Seal.localScale = SealRestScale;
            if (SealL != null) SealL.localScale = SealLRestScale;
            if (SealR != null) SealR.localScale = SealRRestScale;
            if (Core != null) Core.localScale = CoreRestScale;
            if (FlagRenderers != null) ToyMaterialLibrary.ApplyBlockToMany(FlagRenderers, Color.white, 0f, 0f);
            if (SealRenderers != null) ToyMaterialLibrary.ApplyBlockToMany(SealRenderers, Color.white, 0f, 0f);
            if (SealLRenderers != null) ToyMaterialLibrary.ApplyBlockToMany(SealLRenderers, Color.white, 0f, 0f);
            if (SealRRenderers != null) ToyMaterialLibrary.ApplyBlockToMany(SealRRenderers, Color.white, 0f, 0f);
            if (CoreRenderers != null) ToyMaterialLibrary.ApplyBlockToMany(CoreRenderers, Color.white, 0f, 0f);
        }
    }

    public static class GreyMaterialFactory
    {
        private static readonly Dictionary<int, Material> Cache = new Dictionary<int, Material>();
        private static Shader _cachedLitShader;
        private static Shader _cachedUnlitShader;

        public static void ClearCache()
        {
            foreach (KeyValuePair<int, Material> kv in Cache)
            {
                if (kv.Value != null)
                {
                    Object.Destroy(kv.Value);
                }
            }
            Cache.Clear();
        }

        public static Material GetLit(float grey)
        {
            int bucket = Mathf.Clamp(Mathf.RoundToInt(grey * 100f), 0, 100);
            int key = bucket;
            Material mat;
            if (Cache.TryGetValue(key, out mat) && mat != null)
            {
                return mat;
            }
            if (_cachedLitShader == null)
            {
                _cachedLitShader = Shader.Find("Universal Render Pipeline/Lit");
                if (_cachedLitShader == null)
                {
                    _cachedLitShader = Shader.Find("Standard");
                }
                if (_cachedLitShader == null)
                {
                    _cachedLitShader = Shader.Find("Sprites/Default");
                }
            }
            mat = new Material(_cachedLitShader);
            mat.hideFlags = HideFlags.HideAndDontSave;
            Color c = new Color(grey, grey, grey, 1f);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", c);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", c);
            }
            if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.05f);
            }
            Cache[key] = mat;
            return mat;
        }

        public static Material GetUnlit(float grey, float alpha = 1f)
        {
            int gBucket = Mathf.Clamp(Mathf.RoundToInt(grey * 100f), 0, 100);
            int aBucket = Mathf.Clamp(Mathf.RoundToInt(alpha * 100f), 0, 100);
            int key = 10000 + gBucket * 101 + aBucket;
            Material mat;
            if (Cache.TryGetValue(key, out mat) && mat != null)
            {
                return mat;
            }
            if (_cachedUnlitShader == null)
            {
                _cachedUnlitShader = Shader.Find("Universal Render Pipeline/Unlit");
                if (_cachedUnlitShader == null)
                {
                    _cachedUnlitShader = Shader.Find("Unlit/Color");
                }
                if (_cachedUnlitShader == null)
                {
                    _cachedUnlitShader = Shader.Find("Sprites/Default");
                }
            }
            mat = new Material(_cachedUnlitShader);
            mat.hideFlags = HideFlags.HideAndDontSave;
            Color c = new Color(grey, grey, grey, alpha);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", c);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", c);
            }
            Cache[key] = mat;
            return mat;
        }
    }

    public sealed class GreyUnitVisualFactory : IUnitVisualFactory
    {
        public UnitVisual Create(Transform parent, UnitDef unit, int tier, TeamSide side)
        {
            var root = new GameObject("UnitVisual");
            root.transform.SetParent(parent, false);

            GameObject basePlate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePlate.name = "Base";
            Object.Destroy(basePlate.GetComponent<Collider>());
            basePlate.transform.SetParent(root.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            basePlate.transform.localScale = new Vector3(0.86f, 0.06f, 0.86f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);

            Renderer bodyRenderer = body.GetComponent<Renderer>();
            Renderer baseRenderer = basePlate.GetComponent<Renderer>();

            var visual = new UnitVisual(root, body, basePlate, bodyRenderer, baseRenderer);
            Configure(visual, unit, tier, side);
            return visual;
        }

        public void Configure(UnitVisual visual, UnitDef unit, int tier, TeamSide side)
        {
            float baseGrey = side == TeamSide.Player ? 0.72f : 0.28f;
            float bodyGrey = side == TeamSide.Player ? 0.82f : 0.40f;

            visual.BaseRenderer.sharedMaterial = GreyMaterialFactory.GetLit(baseGrey);
            visual.BodyRenderer.sharedMaterial = GreyMaterialFactory.GetLit(bodyGrey);

            float tierScale = 1f + Mathf.Clamp(tier - 1, 0, 4) * 0.14f;
            UnitRole role = unit != null ? unit.Role : UnitRole.Melee;

            Vector3 bodyScale;
            switch (role)
            {
                case UnitRole.Tank:
                    bodyScale = new Vector3(0.68f, 0.72f, 0.68f) * tierScale;
                    break;
                case UnitRole.Melee:
                    bodyScale = new Vector3(0.54f, 0.84f, 0.54f) * tierScale;
                    break;
                case UnitRole.Ranged:
                    bodyScale = new Vector3(0.42f, 0.88f, 0.42f) * tierScale;
                    break;
                case UnitRole.Mage:
                    bodyScale = new Vector3(0.40f, 0.96f, 0.40f) * tierScale;
                    break;
                case UnitRole.Support:
                    bodyScale = new Vector3(0.46f, 0.78f, 0.46f) * tierScale;
                    break;
                case UnitRole.Special:
                    bodyScale = new Vector3(0.58f, 1.00f, 0.42f) * tierScale;
                    break;
                default:
                    bodyScale = new Vector3(0.52f, 0.80f, 0.52f) * tierScale;
                    break;
            }

            visual.Body.transform.localScale = bodyScale;
            visual.Body.transform.localPosition = new Vector3(0f, 0.12f + bodyScale.y * 0.5f, 0f);
            visual.BasePlate.transform.localScale = new Vector3(0.84f * Mathf.Min(1.22f, tierScale), 0.06f, 0.84f * Mathf.Min(1.22f, tierScale));
            visual.LabelAnchorOffset = new Vector3(0f, 0.25f + bodyScale.y, 0f);
            visual.Root.name = unit != null ? ("Unit_" + side + "_" + unit.Id + "_T" + tier) : "Unit";
        }
    }

    public sealed class GreyFortVisualFactory : IFortVisualFactory
    {
        public FortVisual Create(Transform parent, FortRule rule)
        {
            var root = new GameObject("FortVisual");
            root.transform.SetParent(parent, false);

            GameObject keep = GameObject.CreatePrimitive(PrimitiveType.Cube);
            keep.name = "Keep";
            Object.Destroy(keep.GetComponent<Collider>());
            keep.transform.SetParent(root.transform, false);
            keep.GetComponent<Renderer>().sharedMaterial = GreyMaterialFactory.GetLit(0.32f);

            GameObject left = GameObject.CreatePrimitive(PrimitiveType.Cube);
            left.name = "LeftSpire";
            Object.Destroy(left.GetComponent<Collider>());
            left.transform.SetParent(root.transform, false);
            left.GetComponent<Renderer>().sharedMaterial = GreyMaterialFactory.GetLit(0.45f);

            GameObject right = GameObject.CreatePrimitive(PrimitiveType.Cube);
            right.name = "RightSpire";
            Object.Destroy(right.GetComponent<Collider>());
            right.transform.SetParent(root.transform, false);
            right.GetComponent<Renderer>().sharedMaterial = GreyMaterialFactory.GetLit(0.45f);

            var visual = new FortVisual(root, left, right, keep);
            Configure(visual, rule);
            return visual;
        }

        public void Configure(FortVisual visual, FortRule rule)
        {
            visual.Root.name = "Fort_" + rule.ToString();
            if (rule == FortRule.TWIN)
            {
                visual.CenterKeep.SetActive(false);
                visual.LeftSpire.SetActive(true);
                visual.RightSpire.SetActive(true);
                visual.LeftSpire.transform.localPosition = new Vector3(-1.35f, 0.70f, 0f);
                visual.LeftSpire.transform.localScale = new Vector3(1.10f, 1.40f, 0.90f);
                visual.RightSpire.transform.localPosition = new Vector3(1.35f, 0.70f, 0f);
                visual.RightSpire.transform.localScale = new Vector3(1.10f, 1.40f, 0.90f);
                visual.LabelAnchorOffset = new Vector3(0f, 1.80f, 0f);
            }
            else
            {
                visual.CenterKeep.SetActive(true);
                visual.LeftSpire.SetActive(true);
                visual.RightSpire.SetActive(true);
                float keepHeight = rule == FortRule.CRYSTAL ? 1.55f : (rule == FortRule.LIVING ? 1.35f : 1.15f);
                visual.CenterKeep.transform.localPosition = new Vector3(0f, keepHeight * 0.5f, 0f);
                visual.CenterKeep.transform.localScale = new Vector3(2.80f, keepHeight, 0.95f);
                visual.LeftSpire.transform.localPosition = new Vector3(-1.80f, 0.65f, 0f);
                visual.LeftSpire.transform.localScale = new Vector3(0.75f, 1.30f, 0.95f);
                visual.RightSpire.transform.localPosition = new Vector3(1.80f, 0.65f, 0f);
                visual.RightSpire.transform.localScale = new Vector3(0.75f, 1.30f, 0.95f);
                visual.LabelAnchorOffset = new Vector3(0f, keepHeight + 0.45f, 0f);
            }
        }
    }
}
