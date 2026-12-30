using UnityEngine;

namespace IMS.View
{
    /// <summary>
    /// Zero-allocation clip player for Ims3dModel instances.
    /// Driven explicitly by BoardView3D.TickAnimations (never a MonoBehaviour Update).
    /// </summary>
    public sealed class Ims3dPlayer
    {
        public const float DefaultCrossfadeSeconds = 0.12f;
        public const string ClipStance = "Stance";
        public const string ClipWalk = "Walk";
        public const string ClipAttack = "Attack";
        public const string ClipHit = "Hit";
        public const string ClipFall = "Fall";

        private struct ActiveLayer
        {
            public Ims3dClip Clip;
            public float Time;
            public bool Active;
        }

        private readonly Ims3dModel _model;
        private readonly Transform[] _bones;
        private readonly Vector3[] _curPos;
        private readonly Quaternion[] _curRot;
        private readonly Vector3[] _fromPos;
        private readonly Quaternion[] _fromRot;
        private readonly ActiveLayer[] _layers = new ActiveLayer[4];

        private Ims3dClip _clip;
        private float _time;
        private float _fadeElapsed;
        private float _fadeDuration;
        private bool _loop;
        private bool _returnToStance;
        private bool _holdLastFrame;
        private bool _active;
        private bool _finished;
        private int _activeLayerCount;

        public string CurrentClipName { get { return _clip != null ? _clip.Name : string.Empty; } }
        public float CurrentTime { get { return _time; } }
        public bool IsPlaying { get { return _active || _activeLayerCount > 0; } }
        public bool IsFinished { get { return _finished && _activeLayerCount == 0; } }
        public bool IsHoldingLastFrame { get { return _holdLastFrame && _finished; } }
        public bool IsPlayingOneShot { get { return _active && (_returnToStance || _holdLastFrame); } }
        public int ActiveLayerCount { get { return _activeLayerCount; } }

        public Ims3dPlayer(Ims3dModel model, Transform[] bones)
        {
            _model = model;
            _bones = bones;
            int count = bones.Length;
            _curPos = new Vector3[count];
            _curRot = new Quaternion[count];
            _fromPos = new Vector3[count];
            _fromRot = new Quaternion[count];
        }

        public void Play(string clipName, float fadeSeconds = DefaultCrossfadeSeconds)
        {
            Ims3dClip clip;
            if (!_model.TryGetClip(clipName, out clip))
            {
                return;
            }
            if (_clip == clip && _active && !_returnToStance && !_holdLastFrame)
            {
                return;
            }
            StartMainClip(clip, clip.Loop, false, false, fadeSeconds);
        }

        public void PlayOneShot(string clipName, bool holdLastFrame = false, float fadeSeconds = DefaultCrossfadeSeconds)
        {
            Ims3dClip clip;
            if (!_model.TryGetClip(clipName, out clip))
            {
                return;
            }
            StartMainClip(clip, false, !holdLastFrame, holdLastFrame, fadeSeconds);
        }

        /// <summary>
        /// Plays a non-looping clip touching only its own tracked bones, holding the final frame
        /// and deactivating automatically when done. Used for Fort Break1..Break3.
        /// </summary>
        public void PlayLayeredHold(string clipName)
        {
            Ims3dClip clip;
            if (!_model.TryGetClip(clipName, out clip))
            {
                return;
            }
            int freeIdx = -1;
            for (int i = 0; i < _layers.Length; i++)
            {
                if (_layers[i].Active && _layers[i].Clip == clip)
                {
                    _layers[i].Time = 0f;
                    ApplyClipTracksOnly(clip, 0f);
                    return;
                }
                if (!_layers[i].Active && freeIdx < 0)
                {
                    freeIdx = i;
                }
            }
            if (freeIdx < 0)
            {
                // Finish oldest slot if all 4 are busy.
                freeIdx = 0;
                ApplyClipTracksOnly(_layers[0].Clip, _layers[0].Clip.Duration);
            }
            else
            {
                _activeLayerCount++;
            }

            _layers[freeIdx].Clip = clip;
            _layers[freeIdx].Time = 0f;
            _layers[freeIdx].Active = true;
            ApplyClipTracksOnly(clip, 0f);
            if (clip.Duration <= 0f)
            {
                _layers[freeIdx].Active = false;
                _layers[freeIdx].Clip = null;
                _activeLayerCount--;
                _finished = true;
            }
            else
            {
                _finished = false;
            }
        }

        public void SnapToClipEnd(string clipName)
        {
            Ims3dClip clip;
            if (!_model.TryGetClip(clipName, out clip))
            {
                return;
            }
            for (int i = 0; i < _layers.Length; i++)
            {
                if (_layers[i].Active && _layers[i].Clip == clip)
                {
                    _layers[i].Active = false;
                    _layers[i].Clip = null;
                    _activeLayerCount--;
                }
            }
            ApplyClipTracksOnly(clip, clip.Duration);
            if (_active && _clip == clip)
            {
                _time = clip.Duration;
                _active = false;
            }
            _clip = clip;
            _time = clip.Duration;
            _fadeDuration = 0f;
            _fadeElapsed = 0f;
            _holdLastFrame = !clip.Loop;
            _returnToStance = false;
            _finished = true;
        }

        /// <summary>
        /// Immediately snaps every active layered clip to its final frame and stops them.
        /// Used for reduced-motion fort breaks so earlier layers do not keep playing.
        /// </summary>
        public void SnapAllLayersToEnd()
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                if (_layers[i].Active && _layers[i].Clip != null)
                {
                    ApplyClipTracksOnly(_layers[i].Clip, _layers[i].Clip.Duration);
                    _layers[i].Active = false;
                    _layers[i].Clip = null;
                    _layers[i].Time = 0f;
                }
            }
            _activeLayerCount = 0;
            if (!_active)
            {
                _finished = true;
            }
        }

        public void SampleAt(string clipName, float timeSeconds)
        {
            Ims3dClip clip;
            if (!_model.TryGetClip(clipName, out clip))
            {
                return;
            }
            float clamped = clip.Duration <= 0f ? 0f : Mathf.Clamp(timeSeconds, 0f, clip.Duration);
            ApplyClipTracksOnly(clip, clamped);
        }

        public void ResetToRest()
        {
            Ims3dBoneData[] boneData = _model.Bones;
            int count = _bones.Length;
            for (int i = 0; i < count; i++)
            {
                Transform b = _bones[i];
                if (b != null)
                {
                    b.localPosition = boneData[i].RestLocalPos;
                    b.localRotation = boneData[i].RestLocalRot;
                    b.localScale = Vector3.one;
                }
            }
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].Active = false;
                _layers[i].Clip = null;
                _layers[i].Time = 0f;
            }
            _activeLayerCount = 0;
            _clip = null;
            _time = 0f;
            _fadeElapsed = 0f;
            _fadeDuration = 0f;
            _loop = false;
            _returnToStance = false;
            _holdLastFrame = false;
            _active = false;
            _finished = true;
        }

        public void Tick(float dt)
        {
            if (!_active && _activeLayerCount == 0)
            {
                return;
            }
            if (dt < 0f)
            {
                dt = 0f;
            }

            if (_active && _clip != null)
            {
                _time += dt;
                if (_fadeElapsed < _fadeDuration)
                {
                    _fadeElapsed += dt;
                    if (_fadeElapsed > _fadeDuration)
                    {
                        _fadeElapsed = _fadeDuration;
                    }
                }

                float duration = _clip.Duration;
                if (_loop)
                {
                    if (duration > 0f && _time >= duration)
                    {
                        _time %= duration;
                    }
                    EvaluateAndApplyMain(_time);
                }
                else if (_time >= duration)
                {
                    if (_returnToStance)
                    {
                        Ims3dClip stance;
                        if (_model.TryGetClip(ClipStance, out stance))
                        {
                            // Ensure exact end frame is captured before blending back into Stance.
                            EvaluateAndApplyMain(duration);
                            SnapshotCurrentBones();
                            _clip = stance;
                            _time = 0f;
                            _loop = stance.Loop;
                            _returnToStance = false;
                            _holdLastFrame = false;
                            _fadeDuration = DefaultCrossfadeSeconds;
                            _fadeElapsed = 0f;
                            _active = true;
                            _finished = false;
                            EvaluateAndApplyMain(0f);
                        }
                        else
                        {
                            EvaluateAndApplyMain(duration);
                            _time = duration;
                            _active = false;
                            _finished = true;
                        }
                    }
                    else
                    {
                        // Hold last frame and stop costing time.
                        _time = duration;
                        _fadeElapsed = _fadeDuration;
                        EvaluateAndApplyMain(duration);
                        _active = false;
                        _finished = true;
                    }
                }
                else
                {
                    EvaluateAndApplyMain(_time);
                }
            }

            if (_activeLayerCount > 0)
            {
                for (int i = 0; i < _layers.Length; i++)
                {
                    if (!_layers[i].Active)
                    {
                        continue;
                    }
                    Ims3dClip lc = _layers[i].Clip;
                    float lt = _layers[i].Time + dt;
                    if (lt >= lc.Duration)
                    {
                        ApplyClipTracksOnly(lc, lc.Duration);
                        _layers[i].Active = false;
                        _layers[i].Clip = null;
                        _layers[i].Time = 0f;
                        _activeLayerCount--;
                    }
                    else
                    {
                        _layers[i].Time = lt;
                        ApplyClipTracksOnly(lc, lt);
                    }
                }
                if (_activeLayerCount == 0 && !_active)
                {
                    _finished = true;
                }
            }
        }

        private void StartMainClip(Ims3dClip clip, bool loop, bool returnToStance, bool holdLastFrame, float fadeSeconds)
        {
            if (fadeSeconds > 0f && _clip != null)
            {
                SnapshotCurrentBones();
                _fadeDuration = fadeSeconds;
                _fadeElapsed = 0f;
            }
            else
            {
                _fadeDuration = 0f;
                _fadeElapsed = 0f;
            }

            _clip = clip;
            _time = 0f;
            _loop = loop;
            _returnToStance = returnToStance;
            _holdLastFrame = holdLastFrame;
            _active = true;
            _finished = false;

            if (_fadeDuration <= 0f)
            {
                EvaluateAndApplyMain(0f);
                if (!loop && clip.Duration <= 0f)
                {
                    _active = false;
                    _finished = true;
                }
            }
        }

        private void SnapshotCurrentBones()
        {
            int count = _bones.Length;
            for (int i = 0; i < count; i++)
            {
                Transform b = _bones[i];
                if (b != null)
                {
                    _fromPos[i] = b.localPosition;
                    _fromRot[i] = b.localRotation;
                }
            }
        }

        private void EvaluateAndApplyMain(float time)
        {
            ApplyClipToCur(_clip, time);
            int count = _bones.Length;
            bool fading = _fadeDuration > 0f && _fadeElapsed < _fadeDuration;
            if (fading)
            {
                float w = Mathf.Clamp01(_fadeElapsed / _fadeDuration);
                for (int i = 0; i < count; i++)
                {
                    Transform b = _bones[i];
                    if (b != null)
                    {
                        b.localPosition = Vector3.Lerp(_fromPos[i], _curPos[i], w);
                        b.localRotation = Quaternion.Slerp(_fromRot[i], _curRot[i], w);
                    }
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    Transform b = _bones[i];
                    if (b != null)
                    {
                        b.localPosition = _curPos[i];
                        b.localRotation = _curRot[i];
                    }
                }
            }
        }

        private void ApplyClipToCur(Ims3dClip clip, float time)
        {
            Ims3dBoneData[] boneData = _model.Bones;
            int count = _bones.Length;
            for (int i = 0; i < count; i++)
            {
                _curPos[i] = boneData[i].RestLocalPos;
                _curRot[i] = boneData[i].RestLocalRot;
            }

            int frameCount = clip.FrameCount;
            if (frameCount <= 0)
            {
                return;
            }

            int i0;
            int i1;
            float frac;
            ComputeFrameSample(clip, time, out i0, out i1, out frac);

            Ims3dTrack[] tracks = clip.Tracks;
            for (int t = 0; t < tracks.Length; t++)
            {
                Ims3dTrack tr = tracks[t];
                int bi = tr.BoneIndex;
                if (frac <= 0.0001f || i0 == i1)
                {
                    _curPos[bi] = tr.Positions[i0];
                    _curRot[bi] = tr.Rotations[i0];
                }
                else
                {
                    _curPos[bi] = Vector3.Lerp(tr.Positions[i0], tr.Positions[i1], frac);
                    _curRot[bi] = Quaternion.Slerp(tr.Rotations[i0], tr.Rotations[i1], frac);
                }
            }
        }

        private void ApplyClipTracksOnly(Ims3dClip clip, float time)
        {
            if (clip.FrameCount <= 0)
            {
                return;
            }

            int i0;
            int i1;
            float frac;
            ComputeFrameSample(clip, time, out i0, out i1, out frac);

            Ims3dTrack[] tracks = clip.Tracks;
            for (int t = 0; t < tracks.Length; t++)
            {
                Ims3dTrack tr = tracks[t];
                Transform b = _bones[tr.BoneIndex];
                if (b == null)
                {
                    continue;
                }
                if (frac <= 0.0001f || i0 == i1)
                {
                    b.localPosition = tr.Positions[i0];
                    b.localRotation = tr.Rotations[i0];
                }
                else
                {
                    b.localPosition = Vector3.Lerp(tr.Positions[i0], tr.Positions[i1], frac);
                    b.localRotation = Quaternion.Slerp(tr.Rotations[i0], tr.Rotations[i1], frac);
                }
            }
        }

        private static void ComputeFrameSample(Ims3dClip clip, float time, out int i0, out int i1, out float frac)
        {
            int frameCount = clip.FrameCount;
            if (frameCount <= 1)
            {
                i0 = 0;
                i1 = 0;
                frac = 0f;
                return;
            }
            if (clip.Loop)
            {
                float f = time * clip.Fps;
                if (f < 0f)
                {
                    f = 0f;
                }
                int baseIdx = Mathf.FloorToInt(f);
                frac = f - baseIdx;
                i0 = baseIdx % frameCount;
                i1 = (i0 + 1) % frameCount;
            }
            else
            {
                float maxFrame = frameCount - 1;
                float f = Mathf.Clamp(time * clip.Fps, 0f, maxFrame);
                i0 = Mathf.FloorToInt(f);
                if (i0 >= frameCount - 1)
                {
                    i0 = frameCount - 1;
                    i1 = i0;
                    frac = 0f;
                }
                else
                {
                    i1 = i0 + 1;
                    frac = f - i0;
                }
            }
        }
    }
}
