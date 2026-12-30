using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using IMS.App;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace IMS.Tests.PlayMode
{
    /// <summary>
    /// Films real play with real sound through real touches. Runs only when IMS_FILM_OUT names a file without ending:
    /// it writes NAME.mp4 (picture) and NAME.f32 (sound, 32-bit float, rate and channels in NAME.txt). IMS_FILM_LANG picks the language.
    /// </summary>
    public sealed class FilmTests : TouchPlayer
    {
        private const int Rate = 30;
        protected override int FrameRate { get { return Rate; } }
        protected override Vector2Int Size { get { return new Vector2Int(1080, 2340); } }

        private Process _ffmpeg;
        private BinaryWriter _sound;
        private Texture2D _tex;
        private StreamWriter _marks;
        private int _frame;

        [UnityTest, Timeout(3600000)]
        public IEnumerator Film()
        {
            string name = Environment.GetEnvironmentVariable("IMS_FILM_OUT");
            if (string.IsNullOrEmpty(name)) Assert.Ignore("IMS_FILM_OUT is not set.");
            string lang = Environment.GetEnvironmentVariable("IMS_FILM_LANG");
            if (!string.IsNullOrEmpty(lang)) Boot.Instance.Settings.SetLanguage(lang);

            Begin(name);
            var eye = new GameObject("Film").AddComponent<Eye>();
            eye.Each = Shoot;
            Boot boot = Boot.Instance;

            Mark("fort 1, first start");
            yield return Wait(2.2f);
            yield return PlayFort("L001");
            yield return Wait(2.4f);

            Mark("fort 10");
            var clock = new ManualClock(1_700_000_000L);
            var progress = new ProgressState(0);
            for (int i = 1; i <= 9; i++)
            {
                string id = "L" + i.ToString("D3");
                progress.BestStars[id] = i % 3 == 1 ? 2 : 3;
                progress.BestPercent[id] = 100;
            }
            progress.Coins = 460;
            progress.LastKnownUtc = clock.UtcNowSeconds;
            progress.LastClaimUtc = clock.UtcNowSeconds - 5 * 3600;
            boot.ReplaceSessionForTour(new GameSession(boot.Catalog, clock, progress));
            Mark("map");
            yield return Wait(2f);
            yield return Press("Income");
            yield return Wait(1.6f);
            yield return PressPlate();
            yield return Wait(1f);
            yield return PressPlate();
            Mark("scout");
            yield return Wait(2f);
            Faction liked = SeedDeriver.GetRunePreferredFaction(boot.Session.CurrentNode.Seed);
            yield return Tap(Middle(boot.Router.GetScoutPackButton((int)liked)));
            yield return Wait(1f);
            yield return PressPlate();
            Mark("draft");
            yield return Wait(0.8f);
            yield return PlayFort("L010");
            yield return Wait(3f);
            yield return PressPlate();
            Mark("after the win");
            yield return Wait(2.6f);
            End();
            UnityEngine.Object.Destroy(eye.gameObject);
        }

        /// <summary>Places the recorded solution with fingers, fights and waits for the result.</summary>
        private IEnumerator PlayFort(string id)
        {
            Boot boot = Boot.Instance;
            var book = new SolutionBook(Resources.Load<TextAsset>("Content/solutions").text);
            foreach (SolutionMove move in book.Find(id, boot.Session.SelectedPacks))
            {
                if (move.IsBuy) yield return Tap(Middle(boot.Router.GetOfferButton(move.OfferIndex)));
                else yield return Drag(Cell(move.From), Cell(move.To));
                yield return Wait(0.45f);
            }
            yield return Wait(0.5f);
            yield return PressPlate();
            Mark(id + " battle");
            float until = Time.time + 90f;
            GameState last = boot.Session.State;
            while (boot.Session.State != GameState.Result)
            {
                Assert.Less(Time.time, until, "The battle never ends.");
                if (boot.Session.State != last) { last = boot.Session.State; Mark(id + " " + last); }
                yield return null;
            }
            Mark(id + " result " + boot.Session.LastBattleResult.Stars + " stars");
        }

        private IEnumerator Drag(Vector2 from, Vector2 to)
        {
            // A finger, not a robot: about a third of a second, slower at the end.
            const int steps = 12;
            _touches++;
            Send(UnityEngine.InputSystem.TouchPhase.Began, from, Vector2.zero);
            yield return null; yield return null;
            Vector2 last = from;
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps; t = t * t * (3f - 2f * t);
                Vector2 p = Vector2.Lerp(from, to, t);
                Send(UnityEngine.InputSystem.TouchPhase.Moved, p, p - last);
                last = p;
                yield return null;
            }
            yield return null;
            Send(UnityEngine.InputSystem.TouchPhase.Ended, to, Vector2.zero);
            yield return null; yield return null;
        }

        private static Vector2 Cell(CellRef cell)
        {
            Boot boot = Boot.Instance;
            return boot.WorldCamera.WorldToScreenPoint(boot.Board.GetPlayerCellPosition(cell) + Vector3.up * 0.4f);
        }

        private static Vector2 Middle(Button b)
        {
            var rt = (RectTransform)b.transform;
            return RectTransformUtility.WorldToScreenPoint(Boot.Instance.WorldCamera, rt.TransformPoint(rt.rect.center));
        }

        private IEnumerator PressPlate()
        {
            Vector2 at;
            float until = Time.time + 3f;
            while (!FindVisible("btn_main_rest", out at))
            {
                Assert.Less(Time.time, until, "No painted plate to press.");
                yield return null;
            }
            yield return Tap(at);
        }

        private IEnumerator Press(string what)
        {
            yield return Tap(Middle(Boot.Instance.Router.MapClaimButton));
        }

        // --- picture and sound ------------------------------------------------------------------------------------------------

        private sealed class Eye : MonoBehaviour
        {
            public Action Each;
            private void LateUpdate() { Each(); }
        }

        private void Begin(string name)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(name));
            _tex = new Texture2D(Size.x, Size.y, TextureFormat.RGB24, false);
            _sound = new BinaryWriter(File.Create(name + ".f32"));
            _marks = new StreamWriter(name + ".txt");
            _marks.WriteLine("rate " + AudioSettings.outputSampleRate + " channels " + Channels());
            _ffmpeg = Process.Start(new ProcessStartInfo
            {
                FileName = "/opt/homebrew/bin/ffmpeg",
                Arguments = "-y -loglevel error -f rawvideo -pix_fmt rgb24 -s " + Size.x + "x" + Size.y + " -r " + Rate
                    + " -i - -vf vflip -c:v libx264 -preset veryfast -crf 14 -pix_fmt yuv420p \"" + name + ".mp4\"",
                UseShellExecute = false,
                RedirectStandardInput = true
            });
            Assert.IsTrue(AudioRenderer.Start(), "Sound cannot be recorded.");
        }

        private static int Channels() { return AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2; }

        private void Mark(string what) { _marks.WriteLine((_frame / (float)Rate).ToString("0.00") + " " + what); _marks.Flush(); }

        private void Shoot()
        {
            if (_ffmpeg == null) return;
            Camera cam = Boot.Instance.WorldCamera;
            cam.Render();
            RenderTexture.active = _picture;
            _tex.ReadPixels(new Rect(0, 0, Size.x, Size.y), 0, 0, false);
            RenderTexture.active = null;
            byte[] raw = _tex.GetRawTextureData();
            _ffmpeg.StandardInput.BaseStream.Write(raw, 0, raw.Length);
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            using (var buffer = new NativeArray<float>(n * Channels(), Allocator.Temp))
            {
                AudioRenderer.Render(buffer);
                for (int i = 0; i < buffer.Length; i++) _sound.Write(buffer[i]);
            }
            _frame++;
        }

        private void End()
        {
            AudioRenderer.Stop();
            _sound.Close();
            _marks.Close();
            _ffmpeg.StandardInput.Close();
            _ffmpeg.WaitForExit(120000);
            _ffmpeg = null;
        }
    }
}
