using System.Collections.Generic;
using IMS.Domain;
using IMS.View;
using NUnit.Framework;
using UnityEngine;

namespace IMS.Tests.PlayMode
{
    public sealed class ShieldBadgePlayModeTests
    {
        private GameObject _host;
        private Camera _camera;
        private UnitBars _bars;

        [SetUp]
        public void SetUp()
        {
            PaintedLook.Enabled = true;
            _host = new GameObject("BadgeCanvas", typeof(RectTransform));
            var canvas = _host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ((RectTransform)_host.transform).sizeDelta = new Vector2(360f, 800f);
            _camera = new GameObject("BadgeCamera").AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _bars = new UnitBars(_host.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_camera.gameObject);
            Object.DestroyImmediate(_host);
        }

        private void Place(Vector3 pos, int maxHp, int shield)
        {
            _bars.PlaceUnitBar(_camera, pos, Faction.Grove, 1, maxHp, maxHp, shield, false);
        }

        [TestCase(20)]
        [TestCase(146)]
        public void ShowsTrueShieldPool(int maxHp)
        {
            _bars.BeginFrame(false);
            Place(Vector3.zero, maxHp, 2);
            _bars.EndFrame();
            Assert.AreEqual("2", _bars.GetActiveShieldText(0));
        }

        [Test]
        public void HiddenAtZeroShield_AndHiddenAgainWhenPoolEmpties()
        {
            _bars.BeginFrame(false);
            Place(Vector3.zero, 20, 3);
            _bars.EndFrame();
            Assert.IsNotNull(_bars.GetActiveShieldBadgeRect(0));

            _bars.BeginFrame(false);
            Place(Vector3.zero, 20, 0);
            _bars.EndFrame();
            Assert.IsNull(_bars.GetActiveShieldBadgeRect(0));
        }

        [TestCase(12)]
        [TestCase(146)]
        public void NumberFitsInsideBadge(int shield)
        {
            _bars.BeginFrame(false);
            Place(Vector3.zero, 146, shield);
            _bars.EndFrame();
            var badge = _bars.GetActiveShieldBadgeRect(0);
            var text = badge.GetComponentInChildren<UnityEngine.UI.Text>();
            Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width + 0.5f);
        }

        private static Rect Bar(float x, float y)
        {
            return new Rect(x - 17.5f, y, 35f, 5.5f);
        }

        // Neighbouring columns at POCO width (bars about 44 apart) and same-column ranks 14 apart.
        [TestCase(44f, 0f)]
        [TestCase(0f, 14f)]
        [TestCase(-44f, 0f)]
        [TestCase(0f, -14f)]
        public void BadgeAvoidsNeighbourBar(float dx, float dy)
        {
            var own = Bar(0f, 0f);
            var obstacles = new List<Rect> { own, Bar(dx, dy) };
            var bounds = new Rect(-180f, -400f, 360f, 800f);
            var badge = UnitBars.ChooseShieldBadgeRect(own, UnitBars.ShieldBadgeWidth(146), obstacles, bounds);
            foreach (Rect o in obstacles) Assert.IsFalse(badge.Overlaps(o), $"{badge} over {o}");
        }

        [Test]
        public void BadgeStaysInsideScreenEdge()
        {
            var own = Bar(162f, 0f);
            var bounds = new Rect(-180f, -400f, 360f, 800f);
            var badge = UnitBars.ChooseShieldBadgeRect(own, UnitBars.ShieldBadgeWidth(99), new List<Rect> { own }, bounds);
            Assert.LessOrEqual(badge.xMax, bounds.xMax);
            Assert.IsFalse(badge.Overlaps(own));
        }
    }
}
