using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using IMS.App;
using IMS.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace IMS.Tests.PlayMode
{
    /// <summary>Plays the running game with a virtual touch screen. Subclasses decide where to touch.</summary>
    public abstract class TouchPlayer
    {
        /// <summary>Every frame is 1/20 s of play, however fast the computer is.</summary>
        protected virtual int FrameRate { get { return 20; } }
        protected virtual Vector2Int Size { get { return new Vector2Int(360, 780); } }

        private Touchscreen _screen;
        private InputSettings.BackgroundBehavior _oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode _oldEditor;
        private bool _oldRunInBackground;
        protected RenderTexture _picture;
        protected System.Random _random;
        protected int _touches;
        protected readonly StringBuilder _log = new StringBuilder();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _oldBackground = InputSystem.settings.backgroundBehavior;
            _oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            _oldRunInBackground = Application.runInBackground;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            _screen = InputSystem.AddDevice<Touchscreen>();
            _random = new System.Random(20261230);
            _touches = 0;
            Boot.SetNextOverrides(new InMemoryFileSystem(), new ManualClock(1_700_000_000L), usePlayerPrefs: false);
            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;
            // The phone's screen: portrait, whatever window the editor has.
            _picture = new RenderTexture(Size.x, Size.y, 24, RenderTextureFormat.ARGB32);
            Boot.Instance.WorldCamera.targetTexture = _picture;
            Boot.Instance.WorldCamera.aspect = (float)Size.x / Size.y;
            Boot.Instance.UpdateCameraFramingForAspect(Boot.Instance.WorldCamera.aspect);
            Boot.Instance.Router.SetSafeAreaOverride(new Rect(0f, 0f, 1f, 1f));
            Boot.Instance.ForceUiRebuildForSize(Size.x, Size.y);
            yield return null;
            Time.captureFramerate = FrameRate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            InputSystem.RemoveDevice(_screen);
            if (Boot.Instance != null && Boot.Instance.WorldCamera != null) Boot.Instance.WorldCamera.targetTexture = null;
            if (_picture != null) _picture.Release();
            // The next test starts its own game.
            if (Boot.Instance != null) UnityEngine.Object.DestroyImmediate(Boot.Instance.gameObject);
            InputSystem.settings.backgroundBehavior = _oldBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = _oldEditor;
            Application.runInBackground = _oldRunInBackground;
            Boot.ClearOverrides();
            yield return null;
        }

        protected static GameObject Hand() { return GameObject.Find("HandOverlay/Hand"); }

        protected static bool HandVisible() { GameObject h = Hand(); return h != null && h.activeInHierarchy; }

        protected static Vector2 HandTip()
        {
            Transform t = Hand().transform;
            return RectTransformUtility.WorldToScreenPoint(t.GetComponentInParent<Canvas>().worldCamera, t.position);
        }

        /// <summary>The one big plate to press: the wooden one, or the red Fight plate of the painted battle tray.</summary>
        protected static bool FindMainPlate(out Vector2 at)
        {
            if (FindVisible("btn_main_rest", out at)) return true;
            if (PaintedLook.PaintedInterface)
            {
                // Both painted 2D and 3D use the same visible button objects with different art.
                foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
                {
                    if (b.name == "btn_main_rest" && b.isActiveAndEnabled && b.interactable && CanTouch(b, out at)) return true;
                }
            }
            DraftHud hud = Boot.Instance.Router.DraftHud;
            UiButton fight = PaintedLook.PaintedInterface && hud != null ? hud.FightButton : null;
            return fight != null && fight.isActiveAndEnabled && fight.Button.interactable && CanTouch(fight.Button, out at);
        }

        protected static bool FindVisible(string sprite, out Vector2 at)
        {
            foreach (Image img in UnityEngine.Object.FindObjectsByType<Image>(FindObjectsSortMode.None))
            {
                if (img.sprite == null || img.sprite.name != sprite || !img.isActiveAndEnabled) continue;
                Button b = img.GetComponentInParent<Button>();
                if (b != null && b.interactable && CanTouch(b, out at)) return true;
            }
            at = default(Vector2);
            return false;
        }

        protected static bool FindHelp(out Vector2 at)
        {
            string word = Boot.Instance.Localization.T("help.show"); // the words on the tag, as the player reads them
            foreach (Text t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (t.text != word || !t.isActiveAndEnabled) continue;
                Button b = t.GetComponentInParent<Button>();
                if (b != null && b.interactable && CanTouch(b, out at)) return true;
            }
            at = default(Vector2);
            return false;
        }

        /// <summary>True when nothing lies over the middle of the button.</summary>
        protected static bool CanTouch(Button b, out Vector2 at)
        {
            var rt = (RectTransform)b.transform;
            at = RectTransformUtility.WorldToScreenPoint(b.GetComponentInParent<Canvas>().worldCamera, rt.TransformPoint(rt.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == b;
        }

        // --- fingers ----------------------------------------------------------------------------------------------------------

        protected Vector2 Anywhere() { return new Vector2((float)_random.NextDouble() * Size.x, (float)_random.NextDouble() * Size.y); }

        protected static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return null;
        }

        protected IEnumerator Tap(Vector2 at) { return Touch(at, at); }

        protected IEnumerator Touch(Vector2 from, Vector2 to)
        {
            _touches++;
            Send(TouchPhase.Began, from, Vector2.zero);
            yield return null;
            if (from != to)
            {
                Vector2 last = from;
                for (int i = 1; i <= 8; i++)
                {
                    Vector2 p = Vector2.Lerp(from, to, i / 8f);
                    Send(TouchPhase.Moved, p, p - last);
                    last = p;
                    yield return null;
                }
            }
            Send(TouchPhase.Ended, to, Vector2.zero);
            yield return null;
            yield return null;
        }

        protected void Send(TouchPhase phase, Vector2 position, Vector2 delta)
        {
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = 1000 + _touches, phase = phase, position = position, delta = delta, pressure = 1f });
        }
    }
}
