using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    /// <summary>
    /// The painted land under the war table. It changes every ten forts: meadow, autumn, snow, ember land.
    /// Only the picture in use stays in memory.
    /// </summary>
    public sealed class BattleGround
    {
        public const int LevelsPerRegion = 10;
        // The picture covers this piece of the world (see ArtSource/ground/paint_ground.py).
        private const float X0 = -5.6f, X1 = 5.6f, Z0 = -9.5f, Z1 = 14.5f, Y = -0.075f;

        private struct Region
        {
            public string Picture;
            public Color Foliage;
            public Color Top;
            public Color Stone;
            public Color Tile;
            public Color Closed;
            /// <summary>Its own crossing; null keeps the wooden bridge and the supply camp of the meadow.</summary>
            public string Bridge;
            public string Left;
            public string Right;
            /// <summary>Stands in for some of the pines.</summary>
            public string Tree;
            public int[] TreeAt;
        }

        private static readonly string[] MeadowOnly = { "Bridge", "SupplyCart_L", "SupplyCrates_R", "TentPegs_L", "TentPegs_R" };

        private static readonly Region[] Regions =
        {
            new Region { Picture = "ground_meadow", Foliage = Color.white, Top = new Color(1f, 1f, 1f, 0f), Stone = Color.white, Tile = new Color(0.87f, 0.87f, 0.87f), Closed = Color.white, Tree = "TreeRound", TreeAt = new[] { 1, 4, 13, 16, 17 } },
            new Region { Picture = "ground_autumn", Foliage = new Color(1.70f, 0.82f, 0.42f), Top = new Color(1f, 1f, 1f, 0f), Stone = new Color(1.02f, 0.97f, 0.90f), Tile = new Color(0.90f, 0.83f, 0.74f), Closed = new Color(1.25f, 0.92f, 0.68f), Bridge = "Bridge_Stone", Left = "Haystack", Right = "Windmill", Tree = "TreeRound", TreeAt = new[] { 0, 2, 3, 5, 6, 8, 11, 13, 14, 15, 16, 17, 18 } },
            new Region { Picture = "ground_snow", Foliage = new Color(0.62f, 0.86f, 0.95f), Top = new Color(0.78f, 0.90f, 1f, 0.85f), Stone = new Color(0.92f, 0.97f, 1.06f), Tile = new Color(0.78f, 0.88f, 1.02f), Closed = new Color(0.8f, 0.9f, 1.5f), Bridge = "Bridge_Ice", Left = "IceCrystals", Right = "Sled" },
            new Region { Picture = "ground_ember", Foliage = new Color(0.95f, 0.50f, 0.36f), Top = new Color(1f, 1f, 1f, 0f), Stone = new Color(0.90f, 0.80f, 0.78f), Tile = new Color(0.76f, 0.67f, 0.66f), Closed = new Color(1.02f, 0.58f, 0.78f), Bridge = "Bridge_Iron", Left = "Obsidian", Right = "Forge", Tree = "TreeDead", TreeAt = new[] { 1, 3, 5, 13, 14, 15, 16, 17, 18 } },
        };

        private readonly Material _ground;
        private Texture2D _picture;
        private int _region = -1;
        private readonly Transform _parent;
        private readonly GameObject[] _lands = new GameObject[Regions.Length];
        private int _dressed = -1;

        public Material Foliage { get; private set; }
        public Material Stone { get; private set; }
        /// <summary>The cells: the land colours them, and their own highlight tint still works on top.</summary>
        public Material Tiles { get; private set; }
        public Material ClosedTiles { get; private set; }
        public int RegionIndex { get { return _region; } }

        public static int RegionOf(int level)
        {
            return ((Mathf.Max(1, level) - 1) / LevelsPerRegion) % Regions.Length;
        }

        public BattleGround(Transform parent)
        {
            _parent = parent;
            _ground = new Material(Resources.Load<Shader>("Ground/Ground")) { name = "IMS_Ground" };
            Foliage = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_Foliage" };
            Stone = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_SceneStone" };
            Tiles = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_Tiles" };
            ClosedTiles = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_ClosedTiles" };
            Foliage.SetFloat("_TopFrom", 0.22f);

            var mesh = new Mesh { name = "IMS_GroundPlane" };
            // Wide screens see past the picture, so a mirrored copy continues it on each side without a seam.
            const float W = X1 - X0;
            var vertices = new Vector3[12];
            var uvs = new Vector2[12];
            var triangles = new int[18];
            for (int i = 0; i < 3; i++)
            {
                float left = X0 + (i - 1) * W;
                float uLeft = i == 1 ? 0f : 1f;
                int v = i * 4, t = i * 6;
                vertices[v] = new Vector3(left, Y, Z0);
                vertices[v + 1] = new Vector3(left, Y, Z1);
                vertices[v + 2] = new Vector3(left + W, Y, Z1);
                vertices[v + 3] = new Vector3(left + W, Y, Z0);
                uvs[v] = new Vector2(uLeft, 0f);
                uvs[v + 1] = new Vector2(uLeft, 1f);
                uvs[v + 2] = new Vector2(1f - uLeft, 1f);
                uvs[v + 3] = new Vector2(1f - uLeft, 0f);
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();

            var go = new GameObject("PaintedGround");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _ground;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;

            SetRegion(0);
        }

        public void SetLevel(int level)
        {
            SetRegion(RegionOf(level));
            Dress(_region);
        }

        /// <summary>Puts out the things that belong to this land only. Each set is made once and then switched.</summary>
        private void Dress(int index)
        {
            if (index == _dressed)
            {
                return;
            }
            if (_dressed >= 0)
            {
                ShowPines(Regions[_dressed].TreeAt, true);
                _lands[_dressed].SetActive(false);
            }
            _dressed = index;
            Region r = Regions[index];
            for (int i = 0; i < MeadowOnly.Length; i++)
            {
                Transform t = _parent.Find(MeadowOnly[i]);
                if (t != null)
                {
                    t.gameObject.SetActive(r.Bridge == null);
                }
            }
            if (_lands[index] == null)
            {
                _lands[index] = MakeLand(r);
            }
            ShowPines(r.TreeAt, false);
            _lands[index].SetActive(true);
        }

        private void ShowPines(int[] which, bool visible)
        {
            for (int i = 0; which != null && i < which.Length; i++)
            {
                Transform pine = _parent.Find("Pine_" + which[i]);
                if (pine != null)
                {
                    pine.gameObject.SetActive(visible);
                }
            }
        }

        private GameObject MakeLand(Region r)
        {
            var root = new GameObject("Land_" + r.Picture);
            root.transform.SetParent(_parent, false);
            Put(root, r.Bridge, new Vector3(0f, -0.09f, 0f), 0f, 1f, Stone);
            Put(root, r.Left, new Vector3(-2.72f, -0.08f, -5.75f), 168f, 1.05f, ToyMaterialLibrary.SharedMaterial);
            Put(root, r.Right, new Vector3(2.68f, -0.08f, -5.75f), 194f, 1.05f, ToyMaterialLibrary.SharedMaterial);
            for (int i = 0; r.TreeAt != null && i < r.TreeAt.Length; i++)
            {
                Transform pine = _parent.Find("Pine_" + r.TreeAt[i]);
                if (pine != null)
                {
                    Put(root, r.Tree, pine.position, r.TreeAt[i] * 67f, pine.localScale.x, r.Tree == "TreeDead" ? ToyMaterialLibrary.SharedMaterial : Foliage);
                }
            }
            return root;
        }

        private static void Put(GameObject root, string model, Vector3 at, float yaw, float size, Material material)
        {
            GameObject prefab = model == null ? null : Resources.Load<GameObject>("Models/IMS_Env_" + model);
            if (prefab == null)
            {
                return;
            }
            GameObject go = Object.Instantiate(prefab, root.transform, false);
            go.name = model;
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * size;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        private void SetRegion(int index)
        {
            if (index == _region)
            {
                return;
            }
            _region = index;
            Region r = Regions[index];
            Texture2D old = _picture;
            _picture = Resources.Load<Texture2D>("Ground/" + r.Picture);
            _ground.mainTexture = _picture;
            if (old != null)
            {
                Resources.UnloadAsset(old);
            }
            Foliage.SetColor("_Tint", r.Foliage);
            Foliage.SetColor("_TopColor", r.Top);
            Tiles.SetColor("_Land", Color.Lerp(r.Tile, Color.gray, 0.18f));
            ClosedTiles.SetColor("_Land", r.Closed);
            ClosedTiles.SetColor("_TopColor", new Color(r.Top.r, r.Top.g, r.Top.b, r.Top.a * 0.6f));
            Stone.SetColor("_Tint", r.Stone);
            Stone.SetColor("_TopColor", new Color(r.Top.r, r.Top.g, r.Top.b, r.Top.a * 0.55f));
        }
    }
}
