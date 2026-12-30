using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.View
{
    public sealed class Ims3dBoneData
    {
        public readonly string Name;
        public readonly int Parent;
        public readonly Vector3 RestLocalPos;
        public readonly Quaternion RestLocalRot;

        public Ims3dBoneData(string name, int parent, Vector3 restLocalPos, Quaternion restLocalRot)
        {
            Name = name;
            Parent = parent;
            RestLocalPos = restLocalPos;
            RestLocalRot = restLocalRot;
        }
    }

    public sealed class Ims3dMeshData
    {
        public readonly string Name;
        public readonly string TextureName;
        public readonly bool Outline;
        public readonly int VertexCount;
        public readonly int IndexCount;
        public readonly Bounds RestBounds;
        public readonly Mesh Mesh;

        public Ims3dMeshData(string name, string textureName, bool outline, int vertexCount, int indexCount, Bounds restBounds, Mesh mesh)
        {
            Name = name;
            TextureName = textureName;
            Outline = outline;
            VertexCount = vertexCount;
            IndexCount = indexCount;
            RestBounds = restBounds;
            Mesh = mesh;
        }
    }

    public sealed class Ims3dTrack
    {
        public readonly int BoneIndex;
        public readonly Vector3[] Positions;
        public readonly Quaternion[] Rotations;

        public Ims3dTrack(int boneIndex, Vector3[] positions, Quaternion[] rotations)
        {
            BoneIndex = boneIndex;
            Positions = positions;
            Rotations = rotations;
        }
    }

    public sealed class Ims3dClip
    {
        public readonly string Name;
        public readonly bool Loop;
        public readonly float Fps;
        public readonly int FrameCount;
        public readonly float Duration;
        public readonly Ims3dTrack[] Tracks;

        public Ims3dClip(string name, bool loop, float fps, int frameCount, Ims3dTrack[] tracks)
        {
            Name = name;
            Loop = loop;
            Fps = fps > 0.0001f ? fps : 30f;
            FrameCount = frameCount;
            Tracks = tracks;
            if (frameCount <= 1)
            {
                Duration = 0f;
            }
            else if (loop)
            {
                Duration = frameCount / Fps;
            }
            else
            {
                Duration = (frameCount - 1) / Fps;
            }
        }
    }

    public sealed class Ims3dInstance
    {
        public readonly GameObject Root;
        public readonly Ims3dModel Model;
        public readonly Transform[] Bones;
        public readonly SkinnedMeshRenderer[] Renderers;
        public readonly Ims3dPlayer Player;

        public Ims3dInstance(GameObject root, Ims3dModel model, Transform[] bones, SkinnedMeshRenderer[] renderers)
        {
            Root = root;
            Model = model;
            Bones = bones;
            Renderers = renderers;
            Player = new Ims3dPlayer(model, bones);
        }

        public void ResetToRest()
        {
            Player.ResetToRest();
        }
    }

    public sealed class Ims3dModel
    {
        public const int FormatVersion = 1;
        public const string ResourcesFolder = "Models3D/";
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

        private static readonly Dictionary<string, Ims3dModel> ModelCache = new Dictionary<string, Ims3dModel>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>(StringComparer.Ordinal);
        private static readonly HashSet<string> WarnedMissingTextures = new HashSet<string>(StringComparer.Ordinal);
        private static MaterialPropertyBlock _scratchBlock;
        private static Material _outlineMaterial;
        private static Shader _toonShader;
        private static Shader _outlineShader;

        public readonly string ResourcePath;
        public readonly Ims3dBoneData[] Bones;
        public readonly Ims3dMeshData[] Meshes;
        public readonly Ims3dClip[] Clips;
        public readonly Bounds RestBounds;
        public readonly Bounds BaseBounds;
        public readonly int TotalVertexCount;
        public readonly int TotalIndexCount;

        private readonly Dictionary<string, Ims3dClip> _clipsByName;

        private Ims3dModel(
            string resourcePath,
            Ims3dBoneData[] bones,
            Ims3dMeshData[] meshes,
            Ims3dClip[] clips,
            Bounds restBounds,
            Bounds baseBounds)
        {
            ResourcePath = resourcePath;
            Bones = bones;
            Meshes = meshes;
            Clips = clips;
            RestBounds = restBounds;
            BaseBounds = baseBounds;

            int vTotal = 0;
            int iTotal = 0;
            for (int i = 0; i < meshes.Length; i++)
            {
                vTotal += meshes[i].VertexCount;
                iTotal += meshes[i].IndexCount;
            }
            TotalVertexCount = vTotal;
            TotalIndexCount = iTotal;

            _clipsByName = new Dictionary<string, Ims3dClip>(clips.Length, StringComparer.Ordinal);
            for (int i = 0; i < clips.Length; i++)
            {
                if (!string.IsNullOrEmpty(clips[i].Name))
                {
                    _clipsByName[clips[i].Name] = clips[i];
                }
            }
        }

        public bool HasClip(string name)
        {
            return !string.IsNullOrEmpty(name) && _clipsByName.ContainsKey(name);
        }

        public bool TryGetClip(string name, out Ims3dClip clip)
        {
            if (string.IsNullOrEmpty(name))
            {
                clip = null;
                return false;
            }
            return _clipsByName.TryGetValue(name, out clip);
        }

        public bool TryGetMesh(string name, out Ims3dMeshData meshData)
        {
            for (int i = 0; i < Meshes.Length; i++)
            {
                if (string.Equals(Meshes[i].Name, name, StringComparison.Ordinal))
                {
                    meshData = Meshes[i];
                    return true;
                }
            }
            meshData = null;
            return false;
        }

        public static bool Exists(string resourcePath)
        {
            return Load(resourcePath) != null;
        }

        public static Ims3dModel Load(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
            {
                return null;
            }
            Ims3dModel cached;
            if (ModelCache.TryGetValue(resourcePath, out cached))
            {
                return cached;
            }
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                ModelCache[resourcePath] = null;
                return null;
            }
            byte[] bytes = asset.bytes;
            if (bytes == null || bytes.Length < 8)
            {
                ModelCache[resourcePath] = null;
                return null;
            }
            Ims3dModel model = Parse(resourcePath, bytes);
            ModelCache[resourcePath] = model;
            return model;
        }

        public static Ims3dModel LoadFromBytes(string cacheKey, byte[] bytes)
        {
            if (!string.IsNullOrEmpty(cacheKey))
            {
                Ims3dModel cached;
                if (ModelCache.TryGetValue(cacheKey, out cached) && cached != null)
                {
                    return cached;
                }
            }
            Ims3dModel model = Parse(cacheKey ?? string.Empty, bytes);
            if (!string.IsNullOrEmpty(cacheKey))
            {
                ModelCache[cacheKey] = model;
            }
            return model;
        }

        public static Texture2D GetSharedTexture(string textureName)
        {
            string key = textureName ?? string.Empty;
            if (key.Length == 0)
            {
                return null;
            }
            Texture2D tex;
            if (TextureCache.TryGetValue(key, out tex) && tex != null)
            {
                return tex;
            }
            tex = Resources.Load<Texture2D>(ResourcesFolder + key);
            if (tex != null)
            {
                TextureCache[key] = tex;
            }
            else if (WarnedMissingTextures.Add(key))
            {
                Debug.LogWarning("[Ims3dModel] Missing texture resource: " + ResourcesFolder + key);
            }
            return tex;
        }

        public static Material GetSharedMaterial(string textureName)
        {
            string key = textureName ?? string.Empty;
            Material mat;
            if (MaterialCache.TryGetValue(key, out mat) && mat != null)
            {
                return mat;
            }
            // Load the texture before creating the Material so it is bound immediately on first draw.
            Texture2D tex = GetSharedTexture(key);
            Shader shader = GetToonShader();
            mat = new Material(shader);
            mat.name = string.IsNullOrEmpty(key) ? "IMS_PaintedToon_Default" : ("IMS_PaintedToon_" + key);
            mat.hideFlags = HideFlags.HideAndDontSave;
            mat.enableInstancing = false;
            if (mat.HasProperty(BaseColorId))
            {
                mat.SetColor(BaseColorId, Color.white);
            }
            if (tex != null)
            {
                if (mat.HasProperty(BaseMapId))
                {
                    mat.SetTexture(BaseMapId, tex);
                    mat.SetTextureScale(BaseMapId, Vector2.one);
                    mat.SetTextureOffset(BaseMapId, Vector2.zero);
                }
                mat.mainTexture = tex;
                MaterialCache[key] = mat;
            }
            else if (key.Length == 0)
            {
                MaterialCache[key] = mat;
            }
            return mat;
        }

        /// <summary>
        /// Explicitly binds the mesh's own texture on submesh 0 via a MaterialPropertyBlock
        /// so the very first rendered frame on Metal/GLES3 never reads another material's texture.
        /// </summary>
        public static void ApplyPerRendererTextureAndColor(Renderer renderer, string textureName, Color tint)
        {
            if (renderer == null)
            {
                return;
            }
            if (_scratchBlock == null)
            {
                _scratchBlock = new MaterialPropertyBlock();
            }
            _scratchBlock.Clear();
            Texture2D tex = GetSharedTexture(textureName);
            if (tex != null)
            {
                _scratchBlock.SetTexture(BaseMapId, tex);
            }
            _scratchBlock.SetColor(BaseColorId, tint);
            renderer.SetPropertyBlock(_scratchBlock, 0);
        }

        public static Material GetSharedOutlineMaterial()
        {
            if (_outlineMaterial != null)
            {
                return _outlineMaterial;
            }
            Shader shader = GetOutlineShader();
            _outlineMaterial = new Material(shader);
            _outlineMaterial.name = "IMS_PaintedOutline_Shared";
            _outlineMaterial.hideFlags = HideFlags.HideAndDontSave;
            if (_outlineMaterial.HasProperty(OutlineColorId))
            {
                // #282430 dark blue-brown
                _outlineMaterial.SetColor(OutlineColorId, new Color(40f / 255f, 36f / 255f, 48f / 255f, 1f));
            }
            if (_outlineMaterial.HasProperty(OutlineWidthId))
            {
                _outlineMaterial.SetFloat(OutlineWidthId, 0.0096f);
            }
            return _outlineMaterial;
        }

        public static void ClearCache()
        {
            foreach (KeyValuePair<string, Ims3dModel> kv in ModelCache)
            {
                Ims3dModel m = kv.Value;
                if (m == null) continue;
                for (int i = 0; i < m.Meshes.Length; i++)
                {
                    if (m.Meshes[i].Mesh != null)
                    {
                        UnityEngine.Object.DestroyImmediate(m.Meshes[i].Mesh);
                    }
                }
            }
            ModelCache.Clear();

            foreach (KeyValuePair<string, Material> kv in MaterialCache)
            {
                if (kv.Value != null)
                {
                    UnityEngine.Object.DestroyImmediate(kv.Value);
                }
            }
            MaterialCache.Clear();
            TextureCache.Clear();
            WarnedMissingTextures.Clear();

            if (_outlineMaterial != null)
            {
                UnityEngine.Object.DestroyImmediate(_outlineMaterial);
                _outlineMaterial = null;
            }
        }

        public Ims3dInstance CreateInstance(Transform parent, string name = null)
        {
            var root = new GameObject(string.IsNullOrEmpty(name) ? Path.GetFileName(ResourcePath) : name);
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            int boneCount = Bones.Length;
            Transform[] boneTransforms = new Transform[boneCount];
            for (int i = 0; i < boneCount; i++)
            {
                var boneGo = new GameObject(string.IsNullOrEmpty(Bones[i].Name) ? ("Bone_" + i) : Bones[i].Name);
                boneTransforms[i] = boneGo.transform;
            }
            for (int i = 0; i < boneCount; i++)
            {
                int parentIdx = Bones[i].Parent;
                Transform parentTr = (parentIdx >= 0 && parentIdx < boneCount) ? boneTransforms[parentIdx] : root.transform;
                boneTransforms[i].SetParent(parentTr, false);
                boneTransforms[i].localPosition = Bones[i].RestLocalPos;
                boneTransforms[i].localRotation = Bones[i].RestLocalRot;
                boneTransforms[i].localScale = Vector3.one;
            }

            Transform rootBone = boneCount > 0 ? boneTransforms[0] : root.transform;
            Material outlineMat = null;
            SkinnedMeshRenderer[] renderers = new SkinnedMeshRenderer[Meshes.Length];
            for (int i = 0; i < Meshes.Length; i++)
            {
                Ims3dMeshData md = Meshes[i];
                var meshGo = new GameObject(string.IsNullOrEmpty(md.Name) ? ("Mesh_" + i) : md.Name);
                meshGo.transform.SetParent(root.transform, false);
                meshGo.transform.localPosition = Vector3.zero;
                meshGo.transform.localRotation = Quaternion.identity;
                meshGo.transform.localScale = Vector3.one;

                SkinnedMeshRenderer smr = meshGo.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = md.Mesh;
                smr.bones = boneTransforms;
                smr.rootBone = rootBone;
                smr.shadowCastingMode = ShadowCastingMode.On;
                smr.receiveShadows = true;
                smr.lightProbeUsage = LightProbeUsage.Off;
                smr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                smr.quality = SkinQuality.Auto;

                Material toonMat = GetSharedMaterial(md.TextureName);
                if (md.Outline)
                {
                    if (outlineMat == null)
                    {
                        outlineMat = GetSharedOutlineMaterial();
                    }
                    smr.sharedMaterials = new Material[] { toonMat, outlineMat };
                }
                else
                {
                    smr.sharedMaterial = toonMat;
                }
                ApplyPerRendererTextureAndColor(smr, md.TextureName, Color.white);

                // Pad local bounds slightly so animated limbs stay visible without offscreen overhead.
                Bounds padded = md.RestBounds;
                padded.Expand(Mathf.Max(0.5f, padded.size.magnitude * 0.35f));
                smr.localBounds = padded;

                renderers[i] = smr;
            }

            return new Ims3dInstance(root, this, boneTransforms, renderers);
        }

        public GameObject CreateStaticMeshInstance(Transform parent, string meshName, string instanceName = null, bool castShadows = true, bool withOutline = false)
        {
            Ims3dMeshData md;
            if (!TryGetMesh(meshName, out md) || md == null || md.Mesh == null)
            {
                return null;
            }
            var go = new GameObject(string.IsNullOrEmpty(instanceName) ? meshName : instanceName);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = md.Mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material toonMat = GetSharedMaterial(md.TextureName);
            if (withOutline && md.Outline)
            {
                mr.sharedMaterials = new Material[] { toonMat, GetSharedOutlineMaterial() };
            }
            else
            {
                mr.sharedMaterial = toonMat;
            }
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ApplyPerRendererTextureAndColor(mr, md.TextureName, Color.white);
            return go;
        }

        private static Ims3dModel Parse(string resourcePath, byte[] bytes)
        {
            using (var ms = new MemoryStream(bytes, false))
            using (var r = new BinaryReader(ms, Encoding.UTF8))
            {
                byte m0 = r.ReadByte();
                byte m1 = r.ReadByte();
                byte m2 = r.ReadByte();
                byte m3 = r.ReadByte();
                if (m0 != (byte)'I' || m1 != (byte)'M' || m2 != (byte)'S' || m3 != (byte)'3')
                {
                    throw new InvalidDataException("Invalid IMS3D magic header in '" + resourcePath + "'.");
                }
                int version = r.ReadInt32();
                if (version != FormatVersion)
                {
                    throw new InvalidDataException("Unsupported IMS3D version " + version + " in '" + resourcePath + "'.");
                }

                int boneCount = r.ReadInt32();
                if (boneCount < 0)
                {
                    throw new InvalidDataException("Negative boneCount in '" + resourcePath + "'.");
                }
                var bones = new Ims3dBoneData[boneCount];
                for (int i = 0; i < boneCount; i++)
                {
                    string name = ReadString(r);
                    int parent = r.ReadInt32();
                    if (parent >= boneCount)
                    {
                        throw new InvalidDataException("Invalid bone parent index " + parent + " in '" + resourcePath + "'.");
                    }
                    Vector3 pos = ReadVec3(r);
                    Quaternion rot = ReadQuat(r);
                    bones[i] = new Ims3dBoneData(name, parent, pos, rot);
                }

                Matrix4x4[] bindPoses = ComputeBindPoses(bones);

                int meshCount = r.ReadInt32();
                if (meshCount < 0)
                {
                    throw new InvalidDataException("Negative meshCount in '" + resourcePath + "'.");
                }
                var meshes = new Ims3dMeshData[meshCount];
                bool hasRestBounds = false;
                Bounds restBounds = new Bounds(Vector3.zero, Vector3.zero);
                bool hasBaseBounds = false;
                Bounds baseBounds = new Bounds(Vector3.zero, Vector3.zero);

                for (int mi = 0; mi < meshCount; mi++)
                {
                    string meshName = ReadString(r);
                    string textureName = ReadString(r);
                    bool outline = r.ReadByte() != 0;
                    int vertexCount = r.ReadInt32();
                    if (vertexCount < 0)
                    {
                        throw new InvalidDataException("Negative vertexCount in '" + resourcePath + "'.");
                    }

                    var verts = new Vector3[vertexCount];
                    var normals = new Vector3[vertexCount];
                    var uvs = new Vector2[vertexCount];
                    var weights = new BoneWeight[vertexCount];

                    Vector3 minV = Vector3.zero;
                    Vector3 maxV = Vector3.zero;

                    for (int vi = 0; vi < vertexCount; vi++)
                    {
                        Vector3 p = ReadVec3(r);
                        Vector3 n = ReadVec3(r);
                        Vector2 uv = ReadVec2(r);
                        int b0 = r.ReadUInt16();
                        int b1 = r.ReadUInt16();
                        int b2 = r.ReadUInt16();
                        int b3 = r.ReadUInt16();
                        float w0 = r.ReadSingle();
                        float w1 = r.ReadSingle();
                        float w2 = r.ReadSingle();
                        float w3 = r.ReadSingle();

                        float sum = w0 + w1 + w2 + w3;
                        if (sum > 1e-6f && Mathf.Abs(sum - 1f) > 1e-4f)
                        {
                            float inv = 1f / sum;
                            w0 *= inv;
                            w1 *= inv;
                            w2 *= inv;
                            w3 *= inv;
                        }

                        verts[vi] = p;
                        normals[vi] = n;
                        uvs[vi] = uv;
                        weights[vi] = new BoneWeight
                        {
                            boneIndex0 = b0,
                            boneIndex1 = b1,
                            boneIndex2 = b2,
                            boneIndex3 = b3,
                            weight0 = w0,
                            weight1 = w1,
                            weight2 = w2,
                            weight3 = w3
                        };

                        if (vi == 0)
                        {
                            minV = p;
                            maxV = p;
                        }
                        else
                        {
                            if (p.x < minV.x) minV.x = p.x;
                            if (p.y < minV.y) minV.y = p.y;
                            if (p.z < minV.z) minV.z = p.z;
                            if (p.x > maxV.x) maxV.x = p.x;
                            if (p.y > maxV.y) maxV.y = p.y;
                            if (p.z > maxV.z) maxV.z = p.z;
                        }
                    }

                    int indexCount = r.ReadInt32();
                    if (indexCount < 0)
                    {
                        throw new InvalidDataException("Negative indexCount in '" + resourcePath + "'.");
                    }
                    var indices = new int[indexCount];
                    for (int ii = 0; ii < indexCount; ii++)
                    {
                        indices[ii] = r.ReadInt32();
                    }

                    var meshBounds = new Bounds();
                    if (vertexCount > 0)
                    {
                        meshBounds.SetMinMax(minV, maxV);
                        if (!hasRestBounds)
                        {
                            restBounds = meshBounds;
                            hasRestBounds = true;
                        }
                        else
                        {
                            restBounds.Encapsulate(meshBounds);
                        }
                        if (string.Equals(meshName, "Base", StringComparison.Ordinal))
                        {
                            baseBounds = meshBounds;
                            hasBaseBounds = true;
                        }
                    }

                    var mesh = new Mesh();
                    mesh.name = resourcePath + ":" + meshName;
                    mesh.hideFlags = HideFlags.HideAndDontSave;
                    if (vertexCount > 65535)
                    {
                        mesh.indexFormat = IndexFormat.UInt32;
                    }
                    else
                    {
                        mesh.indexFormat = IndexFormat.UInt16;
                    }
                    mesh.vertices = verts;
                    mesh.normals = normals;
                    mesh.uv = uvs;
                    if (boneCount > 0)
                    {
                        mesh.boneWeights = weights;
                        mesh.bindposes = bindPoses;
                    }

                    if (outline)
                    {
                        mesh.subMeshCount = 2;
                        mesh.SetTriangles(indices, 0, false);
                        mesh.SetTriangles(indices, 1, false);
                    }
                    else
                    {
                        mesh.subMeshCount = 1;
                        mesh.SetTriangles(indices, 0, false);
                    }
                    mesh.bounds = meshBounds;
                    mesh.UploadMeshData(false);

                    meshes[mi] = new Ims3dMeshData(meshName, textureName, outline, vertexCount, indexCount, meshBounds, mesh);
                }

                int clipCount = r.ReadInt32();
                if (clipCount < 0)
                {
                    throw new InvalidDataException("Negative clipCount in '" + resourcePath + "'.");
                }
                var clips = new Ims3dClip[clipCount];
                for (int ci = 0; ci < clipCount; ci++)
                {
                    string clipName = ReadString(r);
                    bool loop = r.ReadByte() != 0;
                    float fps = r.ReadSingle();
                    int frameCount = r.ReadInt32();
                    int trackCount = r.ReadInt32();
                    if (frameCount < 0 || trackCount < 0)
                    {
                        throw new InvalidDataException("Negative frameCount/trackCount in '" + resourcePath + "'.");
                    }
                    var tracks = new Ims3dTrack[trackCount];
                    for (int ti = 0; ti < trackCount; ti++)
                    {
                        int boneIndex = r.ReadInt32();
                        if (boneIndex < 0 || boneIndex >= boneCount)
                        {
                            throw new InvalidDataException("Invalid track bone index " + boneIndex + " in '" + resourcePath + "'.");
                        }
                        var positions = new Vector3[frameCount];
                        var rotations = new Quaternion[frameCount];
                        for (int fi = 0; fi < frameCount; fi++)
                        {
                            positions[fi] = ReadVec3(r);
                            rotations[fi] = ReadQuat(r);
                        }
                        tracks[ti] = new Ims3dTrack(boneIndex, positions, rotations);
                    }
                    clips[ci] = new Ims3dClip(clipName, loop, fps, frameCount, tracks);
                }

                if (!hasBaseBounds)
                {
                    baseBounds = restBounds;
                }
                return new Ims3dModel(resourcePath, bones, meshes, clips, restBounds, baseBounds);
            }
        }

        private static Matrix4x4[] ComputeBindPoses(Ims3dBoneData[] bones)
        {
            int count = bones.Length;
            var modelMatrices = new Matrix4x4[count];
            var computed = new byte[count];
            var bindPoses = new Matrix4x4[count];

            for (int i = 0; i < count; i++)
            {
                ComputeModelMatrix(bones, i, modelMatrices, computed);
                bindPoses[i] = modelMatrices[i].inverse;
            }
            return bindPoses;
        }

        private static void ComputeModelMatrix(Ims3dBoneData[] bones, int idx, Matrix4x4[] outModel, byte[] computed)
        {
            if (computed[idx] == 2)
            {
                return;
            }
            if (computed[idx] == 1)
            {
                throw new InvalidDataException("Cyclic bone hierarchy detected at bone index " + idx + ".");
            }
            computed[idx] = 1;
            Matrix4x4 local = Matrix4x4.TRS(bones[idx].RestLocalPos, bones[idx].RestLocalRot, Vector3.one);
            int parent = bones[idx].Parent;
            if (parent >= 0)
            {
                ComputeModelMatrix(bones, parent, outModel, computed);
                outModel[idx] = outModel[parent] * local;
            }
            else
            {
                outModel[idx] = local;
            }
            computed[idx] = 2;
        }

        private static string ReadString(BinaryReader r)
        {
            ushort len = r.ReadUInt16();
            if (len == 0)
            {
                return string.Empty;
            }
            byte[] buf = r.ReadBytes(len);
            return Encoding.UTF8.GetString(buf);
        }

        private static Vector3 ReadVec3(BinaryReader r)
        {
            float x = r.ReadSingle();
            float y = r.ReadSingle();
            float z = r.ReadSingle();
            return new Vector3(x, y, z);
        }

        private static Vector2 ReadVec2(BinaryReader r)
        {
            float x = r.ReadSingle();
            float y = r.ReadSingle();
            return new Vector2(x, y);
        }

        private static Quaternion ReadQuat(BinaryReader r)
        {
            float x = r.ReadSingle();
            float y = r.ReadSingle();
            float z = r.ReadSingle();
            float w = r.ReadSingle();
            return new Quaternion(x, y, z, w);
        }

        private static Shader GetToonShader()
        {
            if (_toonShader == null)
            {
                _toonShader = Resources.Load<Shader>("Shaders/PaintedToon");
                if (_toonShader == null)
                {
                    _toonShader = Shader.Find("IMS/PaintedToon");
                }
                if (_toonShader == null)
                {
                    _toonShader = Shader.Find("Universal Render Pipeline/Lit");
                }
                if (_toonShader == null)
                {
                    _toonShader = Shader.Find("Sprites/Default");
                }
            }
            return _toonShader;
        }

        private static Shader GetOutlineShader()
        {
            if (_outlineShader == null)
            {
                _outlineShader = Resources.Load<Shader>("Shaders/PaintedOutline");
                if (_outlineShader == null)
                {
                    _outlineShader = Shader.Find("IMS/PaintedOutline");
                }
                if (_outlineShader == null)
                {
                    _outlineShader = Shader.Find("Universal Render Pipeline/Unlit");
                }
            }
            return _outlineShader;
        }
    }
}
