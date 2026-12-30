using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    public enum FxCurve : byte
    {
        Linear = 0,
        EaseOut = 1,
        Crown = 2,
        HoldFade = 3,
        FadeInOut = 4,
        PulseSlow = 5
    }

    public struct FxParticle
    {
        public bool Active;
        public bool Flat;
        public bool Stretch;
        public bool GroundBounce;
        public bool Sticky;
        public bool Idle;
        public bool RayAnchorBottom;
        public Transform IceAnchor;
        public bool ManualFollow;
        public FxCurve Curve;

        public Vector3 Position;
        public Vector3 Velocity;
        public float Gravity;
        public float Drag;
        public float Angle;
        public float Spin;
        public float StartSize;
        public float EndSize;
        public float Aspect;
        public float StretchFactor;
        public Color StartColor;
        public Color EndColor;
        public int Cell;
        public float Additive;
        public float Delay;
        public float Elapsed;
        public float Life;
        public int BirthOrder;
    }

    /// <summary>
    /// Single dynamic mesh billboard/ground/streak particle layer (up to 256 quads).
    /// All arrays are allocated once so playback produces no garbage per frame.
    /// </summary>
    public sealed class FxLayer
    {
        public const int MaxQuads = 256;
        private const int AtlasCols = 4;
        private const float CellSize = 0.25f;
        private const float UvPad = 0.002f;
        private const float GroundY = 0.04f;

        // 4x4 atlas indices (top left, row by row)
        public const int CellGlow = 0;
        public const int CellRing = 1;
        public const int CellDisc = 2;
        public const int CellFourStar = 3;
        public const int CellBurstStar = 4;
        public const int CellPuff = 5;
        public const int CellSlash = 6;
        public const int CellStreak = 7;
        public const int CellRay = 8;
        public const int CellFlame = 9;
        public const int CellLeaf = 10;
        public const int CellIce = 11;
        public const int CellPlank = 12;
        public const int CellShard = 13;
        public const int CellPaper = 14;
        public const int CellCrown = 15;

        private readonly GameObject _go;
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly Material _material;

        private readonly FxParticle[] _particles = new FxParticle[MaxQuads];
        private readonly Vector3[] _verts = new Vector3[MaxQuads * 4];
        private readonly Vector2[] _uv0 = new Vector2[MaxQuads * 4];
        private readonly Vector2[] _uv1 = new Vector2[MaxQuads * 4];
        private readonly Color32[] _colors = new Color32[MaxQuads * 4];
        private readonly int[] _tris = new int[MaxQuads * 6];

        private int _birthSeq;
        private int _aliveTransient;
        private bool _dirty;

        public int AliveTransientCount { get { return _aliveTransient; } }

        public FxLayer(Transform parent)
        {
            _go = new GameObject("FxLayer");
            _go.transform.SetParent(parent, false);
            _go.transform.localPosition = Vector3.zero;
            _go.transform.localRotation = Quaternion.identity;
            _go.transform.localScale = Vector3.one;

            Shader shader = Resources.Load<Shader>("Fx/FxSoft");
            if (shader == null)
            {
                shader = Shader.Find("IMS/FxSoft");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }
            _material = new Material(shader);
            _material.name = "IMS_FxSoft_Runtime";
            _material.hideFlags = HideFlags.HideAndDontSave;

            Texture2D atlas = Resources.Load<Texture2D>("Fx/fx_atlas");
            if (atlas != null)
            {
                _material.mainTexture = atlas;
                if (_material.HasProperty("_MainTex"))
                {
                    _material.SetTexture("_MainTex", atlas);
                }
            }

            _mesh = new Mesh();
            _mesh.name = "IMS_FxMesh";
            _mesh.hideFlags = HideFlags.HideAndDontSave;
            _mesh.MarkDynamic();

            for (int i = 0; i < MaxQuads; i++)
            {
                int v = i * 4;
                int t = i * 6;
                _tris[t] = v;
                _tris[t + 1] = v + 1;
                _tris[t + 2] = v + 2;
                _tris[t + 3] = v;
                _tris[t + 4] = v + 2;
                _tris[t + 5] = v + 3;
            }

            _mesh.SetVertices(_verts);
            _mesh.SetUVs(0, _uv0);
            _mesh.SetUVs(1, _uv1);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_tris, 0, false);
            _mesh.bounds = new Bounds(new Vector3(0f, 1.5f, 1f), new Vector3(36f, 20f, 36f));

            _filter = _go.AddComponent<MeshFilter>();
            _filter.sharedMesh = _mesh;

            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.allowOcclusionWhenDynamic = false;
        }

        public int Emit(FxParticle p)
        {
            int idx = AllocateSlot(p.Idle || p.Sticky);
            if (idx < 0)
            {
                return -1;
            }
            p.Active = true;
            p.Elapsed = 0f;
            if (p.Aspect <= 0.001f)
            {
                p.Aspect = 1f;
            }
            if (p.Life <= 0f)
            {
                p.Life = 0.25f;
            }
            p.BirthOrder = ++_birthSeq;
            _particles[idx] = p;
            _dirty = true;
            return idx;
        }

        public bool UpdateFollowed(int index, Vector3 pos, float size, Color color, float angle, bool active)
        {
            if (index < 0 || index >= MaxQuads)
            {
                return false;
            }
            _particles[index].Position = pos;
            _particles[index].StartSize = size;
            _particles[index].EndSize = size;
            _particles[index].StartColor = color;
            _particles[index].EndColor = color;
            _particles[index].Angle = angle;
            _particles[index].Active = active;
            _dirty = true;
            return active;
        }

        public void ClearIce(Transform feet)
        {
            for (int i = 0; i < MaxQuads; i++)
                if (_particles[i].Active && _particles[i].IceAnchor == feet) Release(i);
        }

        public void Release(int index)
        {
            if (index < 0 || index >= MaxQuads)
            {
                return;
            }
            if (_particles[index].Active)
            {
                _particles[index].Active = false;
                CollapseQuad(index);
                _dirty = true;
            }
        }

        /// <summary>Clears transient and sticky effects while keeping idle life cards.</summary>
        public void Clear()
        {
            for (int i = 0; i < MaxQuads; i++)
            {
                if (_particles[i].Active && !_particles[i].Idle)
                {
                    _particles[i].Active = false;
                    CollapseQuad(i);
                    _dirty = true;
                }
            }
            _aliveTransient = 0;
        }

        public void ClearAll()
        {
            for (int i = 0; i < MaxQuads; i++)
            {
                if (_particles[i].Active)
                {
                    _particles[i].Active = false;
                    CollapseQuad(i);
                    _dirty = true;
                }
            }
            _aliveTransient = 0;
        }

        public void SetIdleActive(bool active)
        {
            for (int i = 0; i < MaxQuads; i++)
            {
                if (_particles[i].Idle && !active)
                {
                    _particles[i].Active = false;
                    CollapseQuad(i);
                    _dirty = true;
                }
            }
        }

        public void Tick(float dt, Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            Vector3 camRight = camera.transform.right;
            Vector3 camUp = camera.transform.up;
            Vector3 camFwd = camera.transform.forward;

            int transient = 0;
            bool anyChanged = _dirty;

            for (int i = 0; i < MaxQuads; i++)
            {
                if (!_particles[i].Active)
                {
                    continue;
                }

                anyChanged = true;
                FxParticle p = _particles[i];

                if (!p.Idle && !p.Sticky && !p.ManualFollow)
                {
                    if (p.Delay > 0f)
                    {
                        p.Delay -= dt;
                        _particles[i] = p;
                        CollapseQuad(i);
                        transient++;
                        continue;
                    }

                    p.Elapsed += dt;
                    if (p.Elapsed >= p.Life)
                    {
                        p.Active = false;
                        _particles[i] = p;
                        CollapseQuad(i);
                        continue;
                    }
                    transient++;

                    p.Velocity.y -= p.Gravity * dt;
                    if (p.Drag > 0f)
                    {
                        float damp = Mathf.Clamp01(1f - p.Drag * dt);
                        p.Velocity *= damp;
                    }
                    p.Position += p.Velocity * dt;
                    p.Angle += p.Spin * dt;

                    if (p.GroundBounce && p.Position.y <= GroundY && p.Velocity.y < 0f)
                    {
                        p.Position.y = GroundY;
                        p.Velocity.y = -p.Velocity.y * 0.42f;
                        p.Velocity.x *= 0.72f;
                        p.Velocity.z *= 0.72f;
                        p.Spin *= 0.6f;
                        if (Mathf.Abs(p.Velocity.y) < 0.35f)
                        {
                            p.Velocity.y = 0f;
                        }
                    }
                }
                else
                {
                    p.Elapsed += dt;
                    p.Angle += p.Spin * dt;
                }

                _particles[i] = p;

                float t = (p.Sticky || p.Idle || p.ManualFollow)
                    ? 0f
                    : Mathf.Clamp01(p.Elapsed / p.Life);

                float size = EvaluateSize(ref p, t);
                Color col = EvaluateColor(ref p, t);
                if (p.IceAnchor != null) p.Position += p.IceAnchor.position;
                WriteQuad(i, ref p, size, col, camRight, camUp, camFwd);
            }

            _aliveTransient = transient;

            if (anyChanged)
            {
                _mesh.SetVertices(_verts);
                _mesh.SetUVs(0, _uv0);
                _mesh.SetUVs(1, _uv1);
                _mesh.SetColors(_colors);
                _dirty = false;
            }
        }

        public void Dispose()
        {
            if (_mesh != null)
            {
                UnityEngine.Object.Destroy(_mesh);
            }
            if (_material != null)
            {
                UnityEngine.Object.Destroy(_material);
            }
            if (_go != null)
            {
                UnityEngine.Object.Destroy(_go);
            }
        }

        private int AllocateSlot(bool allowReplaceSticky)
        {
            for (int i = 0; i < MaxQuads; i++)
            {
                if (!_particles[i].Active)
                {
                    return i;
                }
            }

            // Full: reuse the oldest non-idle, non-followed particle.
            int oldestIdx = -1;
            int oldestOrder = int.MaxValue;
            for (int i = 0; i < MaxQuads; i++)
            {
                FxParticle p = _particles[i];
                if (p.Idle || p.ManualFollow)
                {
                    continue;
                }
                if (p.Sticky && !allowReplaceSticky)
                {
                    continue;
                }
                if (p.BirthOrder < oldestOrder)
                {
                    oldestOrder = p.BirthOrder;
                    oldestIdx = i;
                }
            }
            return oldestIdx;
        }

        private static float EvaluateSize(ref FxParticle p, float t)
        {
            if (p.Sticky || p.Idle || p.ManualFollow)
            {
                return p.StartSize;
            }
            switch (p.Curve)
            {
                case FxCurve.EaseOut:
                {
                    float e = 1f - (1f - t) * (1f - t);
                    return Mathf.LerpUnclamped(p.StartSize, p.EndSize, e);
                }
                case FxCurve.Crown:
                {
                    // Stamp 1.8 -> 1.0 with a small bounce (~0.24 of life), hold ~0.48, fade out.
                    if (t < 0.16f)
                    {
                        float u = t / 0.16f;
                        return Mathf.Lerp(p.StartSize, p.EndSize * 0.90f, u * u);
                    }
                    if (t < 0.28f)
                    {
                        float u = (t - 0.16f) / 0.12f;
                        return Mathf.Lerp(p.EndSize * 0.90f, p.EndSize, u);
                    }
                    return p.EndSize;
                }
                case FxCurve.HoldFade:
                    return Mathf.Lerp(p.StartSize, p.EndSize, t);
                case FxCurve.FadeInOut:
                {
                    float e = Mathf.Sin(t * Mathf.PI);
                    return Mathf.Lerp(p.StartSize, p.EndSize, t) * (0.85f + 0.15f * e);
                }
                default:
                    return Mathf.Lerp(p.StartSize, p.EndSize, t);
            }
        }

        private static Color EvaluateColor(ref FxParticle p, float t)
        {
            if (p.Sticky || p.Idle || p.ManualFollow)
            {
                return p.StartColor;
            }
            if (p.Curve == FxCurve.Crown)
            {
                Color c = p.StartColor;
                if (t < 0.08f)
                {
                    c.a *= t / 0.08f;
                }
                else if (t > 0.72f)
                {
                    c.a *= Mathf.Clamp01((1f - t) / 0.28f);
                }
                return c;
            }
            if (p.Curve == FxCurve.HoldFade)
            {
                Color c = Color.Lerp(p.StartColor, p.EndColor, t);
                if (t > 0.55f)
                {
                    c.a = Mathf.Lerp(p.StartColor.a, p.EndColor.a, (t - 0.55f) / 0.45f);
                }
                else
                {
                    c.a = p.StartColor.a;
                }
                return c;
            }
            if (p.Curve == FxCurve.FadeInOut)
            {
                Color c = Color.Lerp(p.StartColor, p.EndColor, t);
                c.a = p.StartColor.a * Mathf.Sin(t * Mathf.PI);
                return c;
            }
            return Color.Lerp(p.StartColor, p.EndColor, t);
        }

        private void WriteQuad(int i, ref FxParticle p, float size, Color col, Vector3 camRight, Vector3 camUp, Vector3 camFwd)
        {
            float hh = size * 0.5f;
            float hw = hh * p.Aspect;

            Vector3 r;
            Vector3 u;
            if (p.Flat)
            {
                float rad = p.Angle * Mathf.Deg2Rad;
                float c = Mathf.Cos(rad);
                float s = Mathf.Sin(rad);
                r = new Vector3(c, 0f, s) * hw;
                u = new Vector3(-s, 0f, c) * hh;
            }
            else if (p.Stretch && p.Velocity.sqrMagnitude > 0.0001f)
            {
                Vector3 dir = p.Velocity.normalized;
                Vector3 side = Vector3.Cross(camFwd, dir);
                if (side.sqrMagnitude < 0.0001f)
                {
                    side = camRight;
                }
                else
                {
                    side.Normalize();
                }
                float stretch = p.StretchFactor > 0.001f ? p.StretchFactor : 1.8f;
                r = side * hw;
                u = dir * (hh * stretch);
            }
            else
            {
                float rad = p.Angle * Mathf.Deg2Rad;
                float c = Mathf.Cos(rad);
                float s = Mathf.Sin(rad);
                r = (camRight * c + camUp * s) * hw;
                u = (-camRight * s + camUp * c) * hh;
            }

            Vector3 center = p.RayAnchorBottom ? (p.Position + u) : p.Position;
            int v = i * 4;
            _verts[v] = center - r - u;
            _verts[v + 1] = center - r + u;
            _verts[v + 2] = center + r + u;
            _verts[v + 3] = center + r - u;

            int cellCol = p.Cell % AtlasCols;
            int cellRow = p.Cell / AtlasCols;
            float u0 = cellCol * CellSize + UvPad;
            float u1 = (cellCol + 1) * CellSize - UvPad;
            float v1 = 1f - cellRow * CellSize - UvPad;
            float v0 = v1 - CellSize + UvPad * 2f;

            _uv0[v] = new Vector2(u0, v0);
            _uv0[v + 1] = new Vector2(u0, v1);
            _uv0[v + 2] = new Vector2(u1, v1);
            _uv0[v + 3] = new Vector2(u1, v0);

            Vector2 add = new Vector2(p.Additive, 0f);
            _uv1[v] = add;
            _uv1[v + 1] = add;
            _uv1[v + 2] = add;
            _uv1[v + 3] = add;

            Color32 c32 = (Color32)col;
            _colors[v] = c32;
            _colors[v + 1] = c32;
            _colors[v + 2] = c32;
            _colors[v + 3] = c32;
        }

        private void CollapseQuad(int i)
        {
            int v = i * 4;
            _verts[v] = Vector3.zero;
            _verts[v + 1] = Vector3.zero;
            _verts[v + 2] = Vector3.zero;
            _verts[v + 3] = Vector3.zero;
            Color32 zero = new Color32(0, 0, 0, 0);
            _colors[v] = zero;
            _colors[v + 1] = zero;
            _colors[v + 2] = zero;
            _colors[v + 3] = zero;
        }
    }
}
