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

        public static readonly Color PlayerRingColor = new Color(0.98f, 0.95f, 0.86f, 1f); // crisp light ivory rim
        public static readonly Color EnemyRingColor = new Color(0.16f, 0.10f, 0.10f, 1f);  // deep dark walnut/espresso rim
        public static readonly Color BronzeRimTint = new Color(0.84f, 0.56f, 0.28f, 1f);
        public static readonly Color GoldRimTint = new Color(1.00f, 0.84f, 0.30f, 1f);
        public static readonly Color MeadowColor = new Color(0.37f, 0.47f, 0.32f, 1f);    // cool low-sat rim matching GrassGround
        private static readonly Color ContactShadowColor = new Color(0.19f, 0.18f, 0.17f, 1f);
        private static readonly Color PlayerBannerIvory = new Color(0.97f, 0.93f, 0.80f, 1f);
        private static readonly Color PlayerBannerGold = new Color(0.92f, 0.72f, 0.24f, 1f);

        private static Material _sharedMaterial;
        private static MaterialPropertyBlock _scratchBlock;

        private static Mesh _playerRingMesh;
        private static Mesh _enemyRingMesh;
        private static Mesh _playerBannerGateMesh;
        private static Mesh _playerBannerFortMesh;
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
                    _playerRingMesh = BuildRingMesh("IMS_PlayerRing", 0.43f, 0.59f, 0.042f, 20, PlayerRingColor, Ink.TeamGreen);
                }
                return _playerRingMesh;
            }
            if (_enemyRingMesh == null)
            {
                _enemyRingMesh = BuildRingMesh("IMS_EnemyRing", 0.43f, 0.59f, 0.042f, 20, EnemyRingColor, Ink.EnemyBar);
            }
            return _enemyRingMesh;
        }

        public static Mesh GetPlayerBannerMesh(bool isGateFort)
        {
            if (isGateFort)
            {
                if (_playerBannerGateMesh == null)
                {
                    _playerBannerGateMesh = BuildPlayerBannerMesh("IMS_PlayerBanner_Gate", 0.18f);
                }
                return _playerBannerGateMesh;
            }
            if (_playerBannerFortMesh == null)
            {
                _playerBannerFortMesh = BuildPlayerBannerMesh("IMS_PlayerBanner_Fort", 0.48f);
            }
            return _playerBannerFortMesh;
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

        private static Mesh BuildRingMesh(string name, float innerR, float outerR, float height, int segments, Color srgbColor, Color team)
        {
            Color lin = srgbColor; // sRGB: ToyLit converts
            Color topBright = Color.Lerp(srgbColor, Color.white, 0.10f);
            topBright.a = 1f;
            float shadowR = outerR + 0.085f;
            var verts = new List<Vector3>(segments * 12);
            var cols = new List<Color>(segments * 12);
            var tris = new List<int>(segments * 18);

            for (int i = 0; i < segments; i++)
            {
                float a0 = (i / (float)segments) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)segments) * Mathf.PI * 2f;
                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                // Top face (crisp stand rim)
                int b = verts.Count;
                verts.Add(new Vector3(c0 * innerR, height, s0 * innerR));
                verts.Add(new Vector3(c0 * outerR, height, s0 * outerR));
                verts.Add(new Vector3(c1 * outerR, height, s1 * outerR));
                verts.Add(new Vector3(c1 * innerR, height, s1 * innerR));
                // A front inlay leaves the outer rank rim and light/dark skirt intact.
                Color inner = i == 14 || i == 15 ? team : lin;
                cols.Add(inner); cols.Add(topBright); cols.Add(topBright); cols.Add(inner);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);

                // Outer rim skirt
                int o = verts.Count;
                verts.Add(new Vector3(c0 * outerR, 0.004f, s0 * outerR));
                verts.Add(new Vector3(c0 * outerR, height, s0 * outerR));
                verts.Add(new Vector3(c1 * outerR, height, s1 * outerR));
                verts.Add(new Vector3(c1 * outerR, 0.004f, s1 * outerR));
                Color darkLin = srgbColor * 0.72f;
                darkLin.a = 1f;
                cols.Add(darkLin); cols.Add(topBright); cols.Add(topBright); cols.Add(darkLin);
                tris.Add(o); tris.Add(o + 1); tris.Add(o + 2);
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 3);

                // Tight neutral contact shadow collar grounding the figure on stone, path & grass
                int sh = verts.Count;
                verts.Add(new Vector3(c0 * outerR, 0.005f, s0 * outerR));
                verts.Add(new Vector3(c0 * shadowR, 0.001f, s0 * shadowR));
                verts.Add(new Vector3(c1 * shadowR, 0.001f, s1 * shadowR));
                verts.Add(new Vector3(c1 * outerR, 0.005f, s1 * outerR));
                Color edgeShadow = Color.Lerp(ContactShadowColor, srgbColor, 0.14f);
                edgeShadow.a = 1f;
                cols.Add(ContactShadowColor); cols.Add(edgeShadow); cols.Add(edgeShadow); cols.Add(ContactShadowColor);
                tris.Add(sh); tris.Add(sh + 2); tris.Add(sh + 1);
                tris.Add(sh); tris.Add(sh + 3); tris.Add(sh + 2);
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

        private static Mesh BuildPlayerBannerMesh(string name, float clothCenterY)
        {
            // Swallowtail ivory-and-gold pennant matching fort flagpole orientation (extends along -X in flag local space).
            float yTop = clothCenterY + 0.24f;
            float yMid = clothCenterY;
            float yBot = clothCenterY - 0.24f;
            float x0 = -0.02f;
            float x1 = -0.44f;
            float x2 = -0.78f;
            float xNotch = -0.58f;
            float zOff = 0.025f;

            var verts = new List<Vector3>(36);
            var cols = new List<Color>(36);
            var tris = new List<int>(48);

            // Helper to add a double-sided quad/tri with sRGB vertex color
            void AddTri(Vector3 a, Vector3 b, Vector3 c, Color col)
            {
                int i = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                cols.Add(col); cols.Add(col); cols.Add(col);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                int j = verts.Count;
                verts.Add(a); verts.Add(c); verts.Add(b);
                cols.Add(col); cols.Add(col); cols.Add(col);
                tris.Add(j); tris.Add(j + 1); tris.Add(j + 2);
            }

            // Ivory cloth body (slight gentle wave along z)
            Vector3 pTL = new Vector3(x0, yTop, 0f);
            Vector3 pTM = new Vector3(x1, yTop - 0.01f, zOff);
            Vector3 pTR = new Vector3(x2, yTop - 0.02f, -zOff * 0.5f);
            Vector3 pML = new Vector3(x0, yMid, 0f);
            Vector3 pMM = new Vector3(x1, yMid, zOff);
            Vector3 pMN = new Vector3(xNotch, yMid, 0f);
            Vector3 pBL = new Vector3(x0, yBot, 0f);
            Vector3 pBM = new Vector3(x1, yBot + 0.01f, zOff);
            Vector3 pBR = new Vector3(x2, yBot + 0.02f, -zOff * 0.5f);

            AddTri(pTL, pTM, pMM, PlayerBannerIvory);
            AddTri(pTL, pMM, pML, PlayerBannerIvory);
            AddTri(pML, pMM, pBM, PlayerBannerIvory);
            AddTri(pML, pBM, pBL, PlayerBannerIvory);
            AddTri(pTM, pTR, pMN, PlayerBannerIvory);
            AddTri(pTM, pMN, pMM, PlayerBannerIvory);
            AddTri(pMM, pMN, pBR, PlayerBannerIvory);
            AddTri(pMM, pBR, pBM, PlayerBannerIvory);

            // Gold diamond emblem on both sides of the banner
            float gZ = 0.022f;
            Vector3 dT = new Vector3(-0.30f, yMid + 0.11f, zOff * 0.65f);
            Vector3 dR = new Vector3(-0.20f, yMid, zOff * 0.45f);
            Vector3 dB = new Vector3(-0.30f, yMid - 0.11f, zOff * 0.65f);
            Vector3 dL = new Vector3(-0.40f, yMid, zOff * 0.85f);
            AddTri(dT + Vector3.forward * gZ, dR + Vector3.forward * gZ, dB + Vector3.forward * gZ, PlayerBannerGold);
            AddTri(dT + Vector3.forward * gZ, dB + Vector3.forward * gZ, dL + Vector3.forward * gZ, PlayerBannerGold);
            AddTri(dT - Vector3.forward * gZ, dR - Vector3.forward * gZ, dB - Vector3.forward * gZ, PlayerBannerGold);
            AddTri(dT - Vector3.forward * gZ, dB - Vector3.forward * gZ, dL - Vector3.forward * gZ, PlayerBannerGold);

            // Thin wooden flagpole + gold finial box so replacing the enemy flag mesh preserves the pole
            Color woodDark = new Color(0.35f, 0.21f, 0.12f, 1f);
            void AddBox(float cx, float cy, float cz, float hx, float hy, float hz, Color col)
            {
                Vector3 a0 = new Vector3(cx - hx, cy - hy, cz - hz);
                Vector3 a1 = new Vector3(cx + hx, cy - hy, cz - hz);
                Vector3 a2 = new Vector3(cx + hx, cy + hy, cz - hz);
                Vector3 a3 = new Vector3(cx - hx, cy + hy, cz - hz);
                Vector3 b0 = new Vector3(cx - hx, cy - hy, cz + hz);
                Vector3 b1 = new Vector3(cx + hx, cy - hy, cz + hz);
                Vector3 b2 = new Vector3(cx + hx, cy + hy, cz + hz);
                Vector3 b3 = new Vector3(cx - hx, cy + hy, cz + hz);
                AddTri(a0, a2, a1, col); AddTri(a0, a3, a2, col);
                AddTri(b0, b1, b2, col); AddTri(b0, b2, b3, col);
                AddTri(a0, a1, b1, col); AddTri(a0, b1, b0, col);
                AddTri(a3, b2, a2, col); AddTri(a3, b3, b2, col);
                AddTri(a0, b0, b3, col); AddTri(a0, b3, a3, col);
                AddTri(a1, a2, b2, col); AddTri(a1, b2, b1, col);
            }
            AddBox(0f, clothCenterY - 0.06f, 0f, 0.028f, 0.36f, 0.028f, woodDark);
            AddBox(0f, yTop + 0.06f, 0f, 0.048f, 0.048f, 0.048f, PlayerBannerGold);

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
            DestroySafe(ref _playerBannerGateMesh);
            DestroySafe(ref _playerBannerFortMesh);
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
