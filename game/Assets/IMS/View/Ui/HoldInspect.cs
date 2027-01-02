using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IMS.View
{
    /// <summary>
    /// Press-and-hold on a piece of interface: shows a quick look while the finger stays, and tells the button
    /// under the same finger to ignore its click. Only one finger can own a hold at a time.
    /// </summary>
    public sealed class HoldInspect : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private static HoldInspect _owner;

        /// <summary>A finger is down on something that can be inspected.</summary>
        public static bool Busy { get { return _owner != null; } }

        public Action<Vector2> Held;
        public Action Released;

        private PointerEventData _data;
        private int _pointer;
        private Vector2 _down;
        private Vector2 _now;
        private float _time;
        private bool _tracking;
        private bool _shown;

        /// <summary>True from the moment a press turns into a hold (or goes stale) until the next press here.</summary>
        public bool Consumed { get; private set; }

        public static void CancelAll()
        {
            if (_owner != null) _owner.Cancel();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_owner != null)
            {
                // A second finger neither inspects nor presses.
                if (_owner != this) Consumed = true;
                return;
            }
            _owner = this;
            _data = e;
            _pointer = e.pointerId;
            _down = _now = e.position;
            _time = 0f;
            _tracking = true;
            _shown = false;
            Consumed = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if (_owner != this || e.pointerId != _pointer) return;
            _now = e.position;
            CheckMoved();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (_owner != this || e.pointerId != _pointer) return;
            End();
        }

        /// <summary>What was pressed is gone or changed: its release must do nothing.</summary>
        public void Cancel()
        {
            Consumed = true;
            if (_data != null) _data.eligibleForClick = false;
            End();
        }

        private void End()
        {
            bool shown = _shown;
            _tracking = _shown = false;
            _data = null;
            if (_owner == this) _owner = null;
            if (shown) Released?.Invoke();
        }

        private void CheckMoved()
        {
            if (!_tracking || _shown) return;
            var canvas = GetComponentInParent<Canvas>();
            float scale = canvas != null ? Mathf.Max(0.5f, canvas.scaleFactor) : 1f;
            if ((_now - _down).magnitude >= Mathf.Max(BoardInputController.DragThresholdPixels, 10f * scale))
                _tracking = false;
        }

        private void Update()
        {
            if (_owner != this) return;
            if (_data != null) _now = _data.position;
            CheckMoved();
            if (!_tracking || _shown) return;
            _time += Time.unscaledDeltaTime;
            if (_time < BoardInputController.HoldInspectSeconds) return;
            _shown = true;
            Consumed = true;
            Held?.Invoke(_now);
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && _owner == this) Cancel();
        }

        private void OnDisable()
        {
            if (_owner == this) Cancel();
        }
    }
}
