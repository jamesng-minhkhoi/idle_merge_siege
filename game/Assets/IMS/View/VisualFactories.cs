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

        public UnitVisual(GameObject root, GameObject body, GameObject basePlate, Renderer bodyRenderer, Renderer baseRenderer)
        {
            Root = root;
            Body = body;
            BasePlate = basePlate;
            BodyRenderer = bodyRenderer;
            BaseRenderer = baseRenderer;
            LabelAnchorOffset = new Vector3(0f, 1.05f, 0f);
        }

        public Vector3 GetWorldLabelPosition()
        {
            return Root.transform.position + LabelAnchorOffset;
        }
    }

    public sealed class FortVisual
    {
        public GameObject Root { get; }
        public GameObject LeftSpire { get; }
        public GameObject RightSpire { get; }
        public GameObject CenterKeep { get; }
        public Vector3 LabelAnchorOffset { get; set; }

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
