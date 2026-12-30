using System;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace IMS.Tests.PlayMode
{
    public sealed class Ims3dModelTests
    {
        private GameObject _holder;

        [SetUp]
        public void SetUp()
        {
            _holder = new GameObject("Ims3dTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            if (_holder != null)
            {
                UnityEngine.Object.DestroyImmediate(_holder);
                _holder = null;
            }
        }

        [Test]
        public void UnitModel_F01_LoadsWithBonesVerticesClipsAndMaterials()
        {
            Ims3dModel model = Ims3dModel.Load("Models3D/F01");
            Assert.IsNotNull(model, "Expected Resources/Models3D/F01.bytes to load.");
            Assert.Greater(model.Bones.Length, 0, "F01 should have at least 1 bone.");
            Assert.Greater(model.Meshes.Length, 0, "F01 should have at least 1 mesh.");
            Assert.Greater(model.TotalVertexCount, 0, "F01 should have vertices.");
            Assert.Greater(model.TotalIndexCount, 0, "F01 should have indices.");

            string[] requiredClips = { "Stance", "Walk", "Attack", "Hit", "Fall" };
            for (int i = 0; i < requiredClips.Length; i++)
            {
                Ims3dClip clip;
                Assert.IsTrue(model.TryGetClip(requiredClips[i], out clip), "Missing clip: " + requiredClips[i]);
                Assert.Greater(clip.FrameCount, 0, "Clip has no frames: " + requiredClips[i]);
                if (requiredClips[i] == "Stance" || requiredClips[i] == "Walk")
                {
                    Assert.IsTrue(clip.Loop, requiredClips[i] + " should loop.");
                }
            }

            for (int i = 0; i < model.Meshes.Length; i++)
            {
                Ims3dMeshData md = model.Meshes[i];
                Assert.IsNotNull(md.Mesh);
                Assert.AreEqual(md.VertexCount, md.Mesh.vertexCount);
                Assert.AreEqual(model.Bones.Length, md.Mesh.bindposes.Length);
                IndexFormat expectedFmt = md.VertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                Assert.AreEqual(expectedFmt, md.Mesh.indexFormat);
            }

            Ims3dInstance inst = model.CreateInstance(_holder.transform, "F01_Inst");
            Assert.AreEqual(model.Bones.Length, inst.Bones.Length);
            Assert.AreEqual(model.Meshes.Length, inst.Renderers.Length);
            for (int i = 0; i < inst.Renderers.Length; i++)
            {
                SkinnedMeshRenderer smr = inst.Renderers[i];
                Assert.IsNotNull(smr.sharedMaterial);
                if (model.Meshes[i].Outline)
                {
                    Assert.AreEqual(2, smr.sharedMaterials.Length, "Outlined mesh should use toon + outline materials.");
                    Assert.IsNotNull(smr.sharedMaterials[1]);
                }
            }
        }

        [Test]
        public void FortModel_LoadsWithBonesVerticesAndBreakClips()
        {
            Ims3dModel model = Ims3dModel.Load("Models3D/Fort");
            Assert.IsNotNull(model, "Expected Resources/Models3D/Fort.bytes to load.");
            Assert.Greater(model.Bones.Length, 1, "Fort should have root plus movable stone bones.");
            Assert.Greater(model.TotalVertexCount, 0, "Fort should have vertices.");
            Assert.Greater(model.TotalIndexCount, 0, "Fort should have indices.");

            string[] requiredMeshes = { "Still", "Tower", "Doors", "Keep" };
            for (int i = 0; i < requiredMeshes.Length; i++)
            {
                Ims3dMeshData md;
                Assert.IsTrue(model.TryGetMesh(requiredMeshes[i], out md), "Missing fort mesh: " + requiredMeshes[i]);
                Assert.Greater(md.VertexCount, 0);
            }

            string[] requiredClips = { "Break1", "Break2", "Break3" };
            for (int i = 0; i < requiredClips.Length; i++)
            {
                Ims3dClip clip;
                Assert.IsTrue(model.TryGetClip(requiredClips[i], out clip), "Missing fort clip: " + requiredClips[i]);
                Assert.IsFalse(clip.Loop, requiredClips[i] + " should not loop.");
                Assert.Greater(clip.FrameCount, 1, requiredClips[i] + " should have multiple frames.");
                Assert.Greater(clip.Tracks.Length, 0, requiredClips[i] + " should animate stones.");
            }
        }

        [Test]
        public void FortBreakClips_MoveStones_AndResetRestoresPositions()
        {
            Ims3dModel model = Ims3dModel.Load("Models3D/Fort");
            Assert.IsNotNull(model);
            Ims3dInstance inst = model.CreateInstance(_holder.transform, "Fort_Inst");
            Ims3dPlayer player = inst.Player;

            int boneCount = inst.Bones.Length;
            var restPos = new Vector3[boneCount];
            var restRot = new Quaternion[boneCount];
            for (int i = 0; i < boneCount; i++)
            {
                restPos[i] = inst.Bones[i].localPosition;
                restRot[i] = inst.Bones[i].localRotation;
            }

            string[] breaks = { "Break1", "Break2", "Break3" };
            for (int bi = 0; bi < breaks.Length; bi++)
            {
                string clipName = breaks[bi];
                Ims3dClip clip;
                Assert.IsTrue(model.TryGetClip(clipName, out clip));

                player.PlayLayeredHold(clipName);
                int steps = 0;
                while (player.IsPlaying && steps < 600)
                {
                    player.Tick(1f / 30f);
                    steps++;
                }
                Assert.IsFalse(player.IsPlaying, clipName + " should stop playing when finished.");

                int movedBones = 0;
                for (int i = 0; i < clip.Tracks.Length; i++)
                {
                    int bIdx = clip.Tracks[i].BoneIndex;
                    if (Vector3.Distance(inst.Bones[bIdx].localPosition, restPos[bIdx]) > 0.01f
                        || Quaternion.Angle(inst.Bones[bIdx].localRotation, restRot[bIdx]) > 1f)
                    {
                        movedBones++;
                    }
                }
                Assert.Greater(movedBones, 0, clipName + " should move at least one stone.");
            }

            player.ResetToRest();
            Assert.IsFalse(player.IsPlaying);
            for (int i = 0; i < boneCount; i++)
            {
                Assert.LessOrEqual(Vector3.Distance(inst.Bones[i].localPosition, restPos[i]), 0.0001f,
                    "Bone " + i + " position was not restored by ResetToRest.");
                Assert.LessOrEqual(Quaternion.Angle(inst.Bones[i].localRotation, restRot[i]), 0.05f,
                    "Bone " + i + " rotation was not restored by ResetToRest.");
            }
        }

        [Test]
        public void UnitPlayer_OneShotReturnsToStance_AndFallHoldsLastFrame()
        {
            Ims3dModel model = Ims3dModel.Load("Models3D/F01");
            Assert.IsNotNull(model);
            Ims3dInstance inst = model.CreateInstance(_holder.transform, "F01_Player");
            Ims3dPlayer player = inst.Player;

            player.Play(Ims3dPlayer.ClipStance, 0f);
            Assert.AreEqual(Ims3dPlayer.ClipStance, player.CurrentClipName);

            Ims3dClip attackClip;
            Assert.IsTrue(model.TryGetClip(Ims3dPlayer.ClipAttack, out attackClip));
            player.PlayOneShot(Ims3dPlayer.ClipAttack, false, Ims3dPlayer.DefaultCrossfadeSeconds);
            Assert.AreEqual(Ims3dPlayer.ClipAttack, player.CurrentClipName);

            int attackSteps = Mathf.CeilToInt((attackClip.Duration + 0.3f) * 60f);
            for (int i = 0; i < attackSteps; i++)
            {
                player.Tick(1f / 60f);
            }
            Assert.AreEqual(Ims3dPlayer.ClipStance, player.CurrentClipName, "One-shot Attack should return to Stance.");
            Assert.IsTrue(player.IsPlaying);

            Ims3dClip fallClip;
            Assert.IsTrue(model.TryGetClip(Ims3dPlayer.ClipFall, out fallClip));
            player.PlayOneShot(Ims3dPlayer.ClipFall, true, Ims3dPlayer.DefaultCrossfadeSeconds);
            int fallSteps = Mathf.CeilToInt((fallClip.Duration + 0.3f) * 60f);
            for (int i = 0; i < fallSteps; i++)
            {
                player.Tick(1f / 60f);
            }
            Assert.IsTrue(player.IsHoldingLastFrame, "Fall should hold its last frame.");
            Assert.IsTrue(player.IsFinished, "Fall should finish and stop ticking.");
            Assert.IsFalse(player.IsPlaying, "Finished Fall should stop costing time.");

            int lastFrame = fallClip.FrameCount - 1;
            for (int t = 0; t < fallClip.Tracks.Length; t++)
            {
                Ims3dTrack tr = fallClip.Tracks[t];
                Assert.LessOrEqual(Vector3.Distance(inst.Bones[tr.BoneIndex].localPosition, tr.Positions[lastFrame]), 0.0005f);
            }
        }

        [Test]
        public void Tick200_AllocatesNoGcMemory()
        {
            Ims3dModel unitModel = Ims3dModel.Load("Models3D/F01");
            Ims3dModel fortModel = Ims3dModel.Load("Models3D/Fort");
            Assert.IsNotNull(unitModel);
            Assert.IsNotNull(fortModel);

            Ims3dInstance unitInst = unitModel.CreateInstance(_holder.transform, "F01_GC");
            Ims3dInstance fortInst = fortModel.CreateInstance(_holder.transform, "Fort_GC");
            Ims3dPlayer unitPlayer = unitInst.Player;
            Ims3dPlayer fortPlayer = fortInst.Player;

            unitPlayer.Play(Ims3dPlayer.ClipWalk, 0f);
            fortPlayer.PlayLayeredHold("Break1");

            // Warm up before measuring.
            for (int i = 0; i < 10; i++)
            {
                unitPlayer.Tick(1f / 60f);
                fortPlayer.Tick(1f / 60f);
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long before = GC.GetTotalMemory(false);

            for (int i = 0; i < 200; i++)
            {
                unitPlayer.Tick(1f / 60f);
                fortPlayer.Tick(1f / 60f);
            }

            long after = GC.GetTotalMemory(false);
            Assert.AreEqual(0L, after - before, "Expected 0 bytes allocated across 200 player ticks.");
        }

        [Test]
        public void BoardView3D_IntegratesIms3dUnitsAndGateFort()
        {
            bool prevPainted = PaintedLook.Enabled;
            PaintedLook.Enabled = false;
            BoardView3D board = null;
            try
            {
                ContentCatalog catalog = Boot.LoadCatalogFromResources();
                Assert.IsNotNull(catalog);
                UnitDef f01 = catalog.GetUnit("F01");
                Assert.IsNotNull(f01);

                board = new BoardView3D(_holder.transform);
                UnitVisual uv = board.ShowUnit(1, f01, 1, TeamSide.Player, board.GetPlayerCellPosition(CellRef.Board(0)));
                Assert.IsTrue(uv.UsesIms3d, "BoardView3D should use IMS3D model for F01 when PaintedLook.Enabled is false.");
                Assert.IsNotNull(uv.Ims3dPlayer);
                Assert.IsNull(uv.Tier2Rim, "IMS3D troops should not show orange rank rings.");
                Assert.AreEqual(ModelUnitFactory.Ims3dPlayerYaw, uv.CurrentYaw, 0.01f);
                Assert.AreEqual(ModelUnitFactory.Ims3dEnemyYaw, ModelUnitFactory.GetIms3dBaseYaw(TeamSide.Enemy), 0.01f);
                Assert.AreEqual(ModelUnitFactory.Ims3dUnitTiltDegrees, uv.TiltPivot.localEulerAngles.x, 0.1f);

                board.TriggerUnitAttackLunge(1, board.GetEnemySlotPosition(0), false);
                Assert.AreEqual(Ims3dPlayer.ClipAttack, uv.Ims3dPlayer.CurrentClipName);

                board.TriggerUnitHit(1, board.GetEnemySlotPosition(0), false);
                Assert.AreEqual(Ims3dPlayer.ClipHit, uv.Ims3dPlayer.CurrentClipName);

                board.SetUnitAlive(1, false, false);
                Assert.AreEqual(Ims3dPlayer.ClipFall, uv.Ims3dPlayer.CurrentClipName);

                board.SetFort(FortRule.GATE, 8);
                FortVisual fv = board.FortVisual;
                Assert.IsNotNull(fv);
                Assert.IsTrue(fv.UsesIms3d, "BoardView3D should use IMS3D model for GATE fort.");
                Assert.AreEqual(ModelUnitFactory.Ims3dFortTiltDegrees, fv.Root.transform.localEulerAngles.x, 0.1f);
                Assert.AreEqual(0, board.GateStage(0));

                int boneCount = fv.Ims3dInstance.Bones.Length;
                var restPos = new Vector3[boneCount];
                for (int i = 0; i < boneCount; i++) restPos[i] = fv.Ims3dInstance.Bones[i].localPosition;

                board.SetGateProgress(1, 3);
                Assert.AreEqual(1, fv.Ims3dBreakStage);
                Assert.AreEqual(1, board.GateStage(0));

                board.SetGateProgress(2, 3);
                Assert.AreEqual(2, fv.Ims3dBreakStage);
                Assert.AreEqual(2, board.GateStage(0));

                board.TriggerSiegeVictory(true);
                Assert.AreEqual(3, fv.Ims3dBreakStage);
                Assert.IsFalse(fv.Ims3dPlayer.IsPlaying, "Reduced motion Break3 should jump straight to end.");

                board.SetFort(FortRule.GATE, 8);
                Assert.AreEqual(0, fv.Ims3dBreakStage);
                Assert.AreEqual(0, board.GateStage(0));
                for (int i = 0; i < boneCount; i++)
                {
                    Assert.LessOrEqual(Vector3.Distance(fv.Ims3dInstance.Bones[i].localPosition, restPos[i]), 0.0001f);
                }
            }
            finally
            {
                if (board != null) board.Dispose();
                PaintedLook.Enabled = prevPainted;
            }
        }

        [Test]
        public void ComputeIms3dUnitScale_FitsTileAndModestRankGrowth()
        {
            Ims3dModel f01 = Ims3dModel.Load("Models3D/F01");
            Assert.IsNotNull(f01);

            float s1 = ModelUnitFactory.ComputeIms3dUnitScale(f01, 1);
            float s2 = ModelUnitFactory.ComputeIms3dUnitScale(f01, 2);
            float s3 = ModelUnitFactory.ComputeIms3dUnitScale(f01, 3);

            Assert.AreEqual(1.04f, s2 / s1, 0.005f, "Two-star troop should be +4% over one-star.");
            Assert.AreEqual(1.08f, s3 / s1, 0.005f, "Three-star troop should be +8% over one-star.");

            float baseWidth = Mathf.Max(f01.BaseBounds.size.x, f01.BaseBounds.size.z);
            Assert.LessOrEqual(baseWidth * s1, BoardView3D.CellTileWidth * 0.625f, "One-star base should not exceed ~0.62 of tile width.");

            float tileScreenH = BoardView3D.CellTileDepth * Mathf.Sin(BoardView3D.Ims3dCameraPitch * Mathf.Deg2Rad);
            float projH = (f01.RestBounds.max.y - f01.BaseBounds.min.y) * s1 * Mathf.Cos((BoardView3D.Ims3dCameraPitch - ModelUnitFactory.Ims3dUnitTiltDegrees) * Mathf.Deg2Rad);
            Assert.LessOrEqual(projH, tileScreenH * 1.21f, "One-star projected height should be at most ~1.2x tile screen height.");
        }
    }
}
