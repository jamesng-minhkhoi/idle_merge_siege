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
    /// <summary>
    /// Four beginners played by the computer (scorecard row FM5, research/FIRST_MINUTES.md). They touch a virtual touch screen and
    /// know only what is visible: the wooden hand, the big painted plate and the help tag. They never call the game's functions.
    /// </summary>
    public sealed class NewcomerTests : TouchPlayer
    {

        private const int LastFort = 10;

        [UnityTest, Timeout(600000)]
        public IEnumerator Copier_DoesOnlyWhatTheHandShows() { return Play("copier", 900f, 0f, false); }

        [UnityTest, Timeout(600000)]
        public IEnumerator Helpless_PressesOnlyTheHelp() { return Play("helpless", 1500f, 0f, true); }

        [UnityTest, Timeout(600000)]
        public IEnumerator Clumsy_CopiesBadly() { return Play("clumsy", 1500f, 0.45f, false); }

        [UnityTest, Timeout(600000)]
        public IEnumerator Random_TouchesAnywhere() { return Play("random", 3000f, 0.75f, false); }

        /// <summary>limit is in seconds of game time. sloppy is how often the newcomer does something else than what is shown.</summary>
        private IEnumerator Play(string who, float limit, float sloppy, bool onlyHelp)
        {
            float start = Time.time;
            int lastCleared = 0;
            float lastTime = start;
            int cards = 0;
            while (Cleared() < LastFort)
            {
                if (Cleared() != lastCleared)
                {
                    lastCleared = Cleared();
                    _log.Append(" L").Append(lastCleared).Append('=').Append(Mathf.RoundToInt(Time.time - lastTime)).Append('s');
                    lastTime = Time.time;
                }
                Assert.Less(Time.time - start, limit, who + " is stuck. Cleared " + lastCleared + ", seen " + Seen() + "," + _log);

                Vector2 at;
                // The targeting card of L1-L3 covers the game until its OK tag is touched.
                // The random newcomer is left to find it by touching anywhere.
                Button ok = Boot.Instance.Router.TargetingDemo.DismissButton;
                if (who != "random" && ok.isActiveAndEnabled && CanTouch(ok, out at))
                {
                    yield return Tap(at);
                    yield return Wait(0.6f);
                    Assert.IsFalse(Boot.Instance.Router.TargetingDemo.IsVisible, who + ": OK did not close the card");
                    cards++;
                    continue;
                }
                // A slip onto a small "i" leaves a troop card over the game, with its x in plain sight.
                // The random newcomer is again left to find a way out by touching anywhere.
                UnitInfoCard info = Boot.Instance.Router.UnitInfoView;
                if (who != "random" && info.IsPinned && CanTouch(info.CloseButton.Button, out at))
                {
                    yield return Tap(at);
                    yield return Wait(0.6f);
                    Assert.IsFalse(info.IsOpen, who + ": x did not close the troop card");
                    continue;
                }
                if (FindMainPlate(out at))
                {
                    // One big painted plate that can be pressed. While the board waits for a move the hand counts more.
                    bool hand = !onlyHelp && HandVisible();
                    if (!hand && (onlyHelp || !DraftVisible()))
                    {
                        if (who == "random" && _random.NextDouble() < sloppy * 0.5) yield return Touch(Anywhere(), Anywhere());
                        yield return Tap(at);
                        yield return Wait(0.6f);
                        continue;
                    }
                }
                if (onlyHelp)
                {
                    if (FindHelp(out at)) yield return Tap(at);
                    yield return Wait(1f);
                    continue;
                }
                if (who == "random" && _random.NextDouble() < sloppy)
                {
                    yield return _random.Next(2) == 0 ? Tap(Anywhere()) : Touch(Anywhere(), Anywhere());
                    yield return Wait(0.2f);
                    continue;
                }
                if (!HandVisible())
                {
                    yield return Wait(0.5f);
                    continue;
                }

                // Watch the hand for one and a half rounds, then do the same.
                Vector2 first = HandTip(), from = first, to = first;
                float best = 0f, until = Time.time + 1.9f;
                var path = new List<Vector2>();
                while (Time.time < until && HandVisible())
                {
                    path.Add(HandTip());
                    yield return null;
                }
                for (int i = 1; i < path.Count; i++)
                {
                    // The hand glides from start to goal and then jumps back: the jump gives both ends.
                    float jump = Vector2.Distance(path[i], path[i - 1]);
                    if (jump > best) { best = jump; from = path[i]; to = path[i - 1]; }
                }
                if (!HandVisible()) continue;
                float dp = Size.x / 360f;
                bool drag = best > 30f * dp;
                if (sloppy > 0f && _random.NextDouble() < sloppy && who == "clumsy")
                {
                    int slip = _random.Next(4);
                    Vector2 miss = new Vector2(_random.Next(-46, 47), _random.Next(-46, 47)) * dp;
                    if (slip == 0) yield return drag ? Touch(from, to + miss) : Tap(HandTip() + miss);
                    else if (slip == 1) yield return Touch(from, Vector2.Lerp(from, to, 0.5f));
                    else if (slip == 2) yield return Tap(Anywhere());
                    else yield return Touch(from + miss * 0.5f, to);
                }
                else
                {
                    yield return drag ? Touch(from, to) : Tap(HandTip());
                }
                yield return Wait(0.4f);
            }
            if (who != "random") Assert.AreEqual(TargetingDemoCard.LastLevel, cards, "one targeting card on each of L1-L3");
            string line = "[Newcomer] " + who + ": forts 1 to " + LastFort + " in " + Mathf.RoundToInt(Time.time - start) + " s of play, " + _touches + " touches," + _log;
            Debug.Log(line);
        }

        // --- what can be seen -------------------------------------------------------------------------------------------------

        /// <summary>Only for counting and the end of the test, never for deciding where to touch.</summary>
        private static int Cleared()
        {
            int n = 0;
            while (n < LastFort && Boot.Instance.Session.Progress.GetBestStars("L" + (n + 1).ToString("D3")) >= 2) n++;
            return n;
        }

        private static string Seen()
        {
            var sb = new StringBuilder(Boot.Instance.Session.State + "/" + Boot.Instance.Router.TopPage + " hand=" + HandVisible() + " plates:");
            foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                Vector2 p;
                if (CanTouch(b, out p)) sb.Append(' ').Append(b.transform.name);
            }
            return sb.ToString();
        }

        private static bool DraftVisible() { return GameObject.Find("Tray") != null || GameObject.Find("TipStrip") != null; }

    }
}
