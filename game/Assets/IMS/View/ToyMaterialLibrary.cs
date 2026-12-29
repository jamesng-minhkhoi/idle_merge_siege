using System.Collections.Generic;
using UnityEngine;

namespace IMS.View
{
    /// <summary>
    /// Holds the single shared ToyLit material, shader property IDs,
    /// and procedurally built shared vertex-coloured meshes for team rings,
    /// meadow skirt, projectiles, and pooled particles.
    /// </summary>
    public static class ToyMaterialLibrary
    {
        public static readonly int TintId = Shader.PropertyToID("_Tint");
        public static readonly int FlashId = Shader.PropertyToID("_Flash");
        public static readonly int GreyId = Shader.PropertyToID("_Grey");

        public static readonly Color PlayerRingColor = new Color(0.95f, 0.90f, 0.78f, 1f); // warm ivory
        public static readonly Color EnemyRingColor = new Color(0.28f, 0.19f, 0.13f, 1f);  // dark walnut
        public static readonly Color BronzeRimTint = new Color(0.84f, 0.56f, 0.28f, 1f);
        public static readonly Color GoldRimTint = new Color(1.00f, 0.84f, 0.30f, 1f);
        public static readonly Color MeadowColor = new Color(0.49f, 0.63f, 0.31f, 1f);

        private static Material _sharedMaterial;
        private static MaterialPropertyBlock _scratchBlock;

        private static Mesh _playerRingMesh;
        private static Mesh _enemyRingMesh;
        private static Mesh _meadowPlaneMesh;
        private static Mesh _arrowMesh;
        private static Mesh _orbEmberMesh;
        private static Mesh _orbFrostMesh;
        private static Mesh _orbGoldMesh;
        private static Mesh _leafMesh;
        private static Mesh _iceChipMesh;
        private static Mesh _sparkMesh;
        private static Mesh _dustMesh;

        public static Material SharedMaterial
        {
            get
            {
                if (_sharedMaterial == null)
                {
                    Shader shader = Shader.Find("IMS/ToyLit");
                    if (shader == null)
                    {
                        shader = Resources.Load<Shader>("Shaders/ToyLit");
                    }
                    if (shader == null)
                    {
                        shader = Shader.Find("Universal Render Pipeline/Lit");
                    }
                    if (shader == null)
                    {
                        shader = Shader.Find("Sprites/Default");
                    }
                    _sharedMaterial = new Material(shader);
                    _sharedMaterial.name = "IMS_ToyLit_Shared";
                    _sharedMaterial.hideFlags = HideFlags.HideAndDontSave;
                    _sharedMaterial.enableInstancing = false;
                }
                return _sharedMaterial;
            }
        }

        public static void ApplyBlock(Renderer r, Color tint, float flash, float grey)
        {
            if (r == null)
            {
                return;
            }

            bool isDefault = Mathf.Abs(flash) < 0.001f
                && Mathf.Abs(grey) < 0.001f
                && Mathf.Abs(tint.r - 1f) < 0.002f
                && Mathf.Abs(tint.g - 1f) < 0.002f
                && Mathf.Abs(tint.b - 1f) < 0.002f;

            if (isDefault)
            {
                r.SetPropertyBlock(null);
                return;
            }

            if (_scratchBlock == null)
            {
                _scratchBlock = new MaterialPropertyBlock();
            }
            _scratchBlock.Clear();
            _scratchBlock.SetColor(TintId, tint);
            _scratchBlock.SetFloat(FlashId, Mathf.Clamp01(flash));
            _scratchBlock.SetFloat(GreyId, Mathf.Clamp01(grey));
            r.SetPropertyBlock(_scratchBlock);
        }

        public static void ApplyBlockToMany(Renderer[] renderers, Color tint, float flash, float grey)
        {
            if (renderers == null)
            {
                return;
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                ApplyBlock(renderers[i], tint, flash, grey);
            }
        }

        public static Mesh GetTeamRingMesh(bool isPlayer)
        {
            if (isPlayer)
            {
                if (_playerRingMesh == null)
                {
                    _playerRingMesh = BuildRingMesh("IMS_PlayerRing", 0.45f, 0.56f, 0.032f, 20, PlayerRingColor);
                }
                return _playerRingMesh;
            }
            if (_enemyRingMesh == null)
            {
                _enemyRingMesh = BuildRingMesh("IMS_EnemyRing", 0.45f, 0.56f, 0.032f, 20, EnemyRingColor);
            }
            return _enemyRingMesh;
        }

        public static Mesh MeadowPlaneMesh
        {
            get
            {
                if (_meadowPlaneMesh == null)
                {
                    _meadowPlaneMesh = BuildQuadMesh("IMS_MeadowPlane", 120f, 120f, MeadowColor);
                }
                return _meadowPlaneMesh;
            }
        }

        public static Mesh ArrowMesh
        {
            get
            {
                if (_arrowMesh == null)
                {
                    _arrowMesh = BuildDiamondMesh("IMS_ArrowLeaf", 0.06f, 0.05f, 0.24f, new Color(0.55f, 0.80f, 0.28f, 1f));
                }
                return _arrowMesh;
            }
        }

        public static Mesh OrbEmberMesh
        {
            get
            {
                if (_orbEmberMesh == null)
                {
                    _orbEmberMesh = BuildOctaMesh("IMS_OrbEmber", 0.14f, new Color(1.0f, 0.60f, 0.18f, 1f));
                }
                return _orbEmberMesh;
            }
        }

        public static Mesh OrbFrostMesh
        {
            get
            {
                if (_orbFrostMesh == null)
                {
                    _orbFrostMesh = BuildOctaMesh("IMS_OrbFrost", 0.13f, new Color(0.52f, 0.86f, 1.0f, 1f));
                }
                return _orbFrostMesh;
            }
        }

        public static Mesh OrbGoldMesh
        {
            get
            {
                if (_orbGoldMesh == null)
                {
                    _orbGoldMesh = BuildOctaMesh("IMS_OrbGold", 0.12f, new Color(1.0f, 0.88f, 0.36f, 1f));
                }
                return _orbGoldMesh;
            }
        }

        public static Mesh LeafMesh
        {
            get
            {
                if (_leafMesh == null)
                {
                    _leafMesh = BuildDiamondMesh("IMS_LeafChip", 0.07f, 0.025f, 0.13f, new Color(0.46f, 0.82f, 0.30f, 1f));
                }
                return _leafMesh;
            }
        }

        public static Mesh IceChipMesh
        {
            get
            {
                if (_iceChipMesh == null)
                {
                    _iceChipMesh = BuildDiamondMesh("IMS_IceChip", 0.065f, 0.065f, 0.12f, new Color(0.68f, 0.92f, 1.0f, 1f));
                }
                return _iceChipMesh;
            }
        }

        public static Mesh SparkMesh
        {
            get
            {
                if (_sparkMesh == null)
                {
                    _sparkMesh = BuildOctaMesh("IMS_Spark", 0.075f, new Color(1.0f, 0.86f, 0.34f, 1f));
                }
                return _sparkMesh;
            }
        }

        public static Mesh DustMesh
        {
            get
            {
                if (_dustMesh == null)
                {
                    _dustMesh = BuildOctaMesh("IMS_Dust", 0.085f, new Color(0.84f, 0.78f, 0.66f, 1f));
                }
                return _dustMesh;
            }
        }

        private static Mesh BuildRingMesh(string name, float innerR, float outerR, float height, int segments, Color srgbColor)
        {
            Color lin = srgbColor; // sRGB: ToyLit converts
            var verts = new List<Vector3>(segments * 4);
            var cols = new List<Color>(segments * 4);
            var tris = new List<int>(segments * 12);

            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                // Top face
                int b = verts.Count;
                verts.Add(new Vector3(c0 * innerR, height, s0 * innerR));
                verts.Add(new Vector3(c0 * outerR, height, s0 * outerR));
                verts.Add(new Vector3(c1 * outerR, height, s1 * outerR));
                verts.Add(new Vector3(c1 * innerR, height, s1 * innerR));
                cols.Add(lin); cols.Add(lin); cols.Add(lin); cols.Add(lin);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);

                // Outer rim skirt
                int o = verts.Count;
                verts.Add(new Vector3(c0 * outerR, 0f, s0 * outerR));
                verts.Add(new Vector3(c0 * outerR, height, s0 * outerR));
                verts.Add(new Vector3(c1 * outerR, height, s1 * outerR));
                verts.Add(new Vector3(c1 * outerR, 0f, s1 * outerR));
                Color darkLin = srgbColor * 0.78f;
                darkLin.a = 1f;
                cols.Add(darkLin); cols.Add(lin); cols.Add(lin); cols.Add(darkLin);
                tris.Add(o); tris.Add(o + 1); tris.Add(o + 2);
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 3);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Mesh BuildQuadMesh(string name, float width, float depth, Color srgbColor)
        {
            Color lin = srgbColor; // sRGB: ToyLit converts
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            var verts = new Vector3[]
            {
                new Vector3(-hw, 0f, -hd),
                new Vector3(-hw, 0f, hd),
                new Vector3(hw, 0f, hd),
                new Vector3(hw, 0f, -hd)
            };
            var cols = new Color[] { lin, lin, lin, lin };
            var tris = new int[] { 0, 1, 2, 0, 2, 3 };

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Mesh BuildOctaMesh(string name, float radius, Color srgbColor)
        {
            return BuildDiamondMesh(name, radius, radius, radius, srgbColor);
        }

        private static Mesh BuildDiamondMesh(string name, float rx, float ry, float rz, Color srgbColor)
        {
            Color lin = srgbColor; // sRGB: ToyLit converts
            Color bright = Color.Lerp(srgbColor, Color.white, 0.25f);

            Vector3 top = new Vector3(0f, ry, 0f);
            Vector3 bot = new Vector3(0f, -ry, 0f);
            Vector3 fwd = new Vector3(0f, 0f, rz);
            Vector3 back = new Vector3(0f, 0f, -rz);
            Vector3 left = new Vector3(-rx, 0f, 0f);
            Vector3 right = new Vector3(rx, 0f, 0f);

            var verts = new Vector3[]
            {
                top, right, fwd,
                top, fwd, left,
                top, left, back,
                top, back, right,
                bot, fwd, right,
                bot, left, fwd,
                bot, back, left,
                bot, right, back
            };
            var cols = new Color[verts.Length];
            var tris = new int[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                cols[i] = i < 12 ? bright : lin;
                tris[i] = i;
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static void DisposeAll()
        {
            DestroySafe(ref _sharedMaterial);
            DestroySafe(ref _playerRingMesh);
            DestroySafe(ref _enemyRingMesh);
            DestroySafe(ref _meadowPlaneMesh);
            DestroySafe(ref _arrowMesh);
            DestroySafe(ref _orbEmberMesh);
            DestroySafe(ref _orbFrostMesh);
            DestroySafe(ref _orbGoldMesh);
            DestroySafe(ref _leafMesh);
            DestroySafe(ref _iceChipMesh);
            DestroySafe(ref _sparkMesh);
            DestroySafe(ref _dustMesh);
        }

        private static void DestroySafe<T>(ref T obj) where T : Object
        {
            if (obj != null)
            {
                Object.Destroy(obj);
                obj = null;
            }
        }
    }
}
