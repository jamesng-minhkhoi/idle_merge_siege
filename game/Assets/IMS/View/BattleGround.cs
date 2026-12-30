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
        }

        private static readonly Region[] Regions =
        {
            new Region { Picture = "ground_meadow", Foliage = Color.white, Top = new Color(1f, 1f, 1f, 0f), Stone = Color.white, Tile = Color.white, Closed = Color.white },
            new Region { Picture = "ground_autumn", Foliage = new Color(1.70f, 0.82f, 0.42f), Top = new Color(1f, 1f, 1f, 0f), Stone = new Color(1.02f, 0.97f, 0.90f), Tile = new Color(1.03f, 0.95f, 0.84f), Closed = new Color(1.25f, 0.92f, 0.68f) },
            new Region { Picture = "ground_snow", Foliage = new Color(0.62f, 0.86f, 0.95f), Top = new Color(0.78f, 0.90f, 1f, 0.85f), Stone = new Color(0.92f, 0.97f, 1.06f), Tile = new Color(0.88f, 0.98f, 1.12f), Closed = new Color(0.8f, 0.9f, 1.5f) },
            new Region { Picture = "ground_ember", Foliage = new Color(0.95f, 0.50f, 0.36f), Top = new Color(1f, 1f, 1f, 0f), Stone = new Color(0.90f, 0.80f, 0.78f), Tile = new Color(0.84f, 0.74f, 0.72f), Closed = new Color(1.02f, 0.58f, 0.78f) },
        };

        private readonly Material _ground;
        private Texture2D _picture;
        private int _region = -1;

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
            _ground = new Material(Resources.Load<Shader>("Ground/Ground")) { name = "IMS_Ground" };
            Foliage = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_Foliage" };
            Stone = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_SceneStone" };
            Tiles = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_Tiles" };
            ClosedTiles = new Material(ToyMaterialLibrary.SharedMaterial) { name = "IMS_ClosedTiles" };
            Foliage.SetFloat("_TopFrom", 0.22f);

            var mesh = new Mesh { name = "IMS_GroundPlane" };
            mesh.vertices = new[] { new Vector3(X0, Y, Z0), new Vector3(X0, Y, Z1), new Vector3(X1, Y, Z1), new Vector3(X1, Y, Z0) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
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
            Tiles.SetColor("_Land", r.Tile);
            ClosedTiles.SetColor("_Land", r.Closed);
            ClosedTiles.SetColor("_TopColor", new Color(r.Top.r, r.Top.g, r.Top.b, r.Top.a * 0.6f));
            Stone.SetColor("_Tint", r.Stone);
            Stone.SetColor("_TopColor", new Color(r.Top.r, r.Top.g, r.Top.b, r.Top.a * 0.55f));
        }
    }
}
