using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class StoreHubScroll : MonoBehaviour
    {
        private Transform _content;
        private float _viewportHeight;
        private float _contentHeight;
        private Vector3 _grabWorld;
        private float _startY;
        private bool _armed;
        private bool _dragging;

        public float MaxOffset => Mathf.Max(0f, _contentHeight - _viewportHeight);

        public void Configure(Transform content, float viewportHeight, float contentHeight)
        {
            _content = content;
            _viewportHeight = Mathf.Max(0.01f, viewportHeight);
            _contentHeight = Mathf.Max(0f, contentHeight);
            Clamp();
        }

        public void ResetToTop()
        {
            _armed = false;
            _dragging = false;
            if (_content == null)
            {
                return;
            }

            var p = _content.localPosition;
            _content.localPosition = new Vector3(p.x, 0f, p.z);
        }

        public void Begin(Vector3 world)
        {
            _grabWorld = world;
            _startY = _content != null ? _content.localPosition.y : 0f;
            _armed = true;
            _dragging = false;
        }

        public void Move(Vector3 world)
        {
            if (!_armed || _content == null)
            {
                return;
            }

            var dy = world.y - _grabWorld.y;
            if (!_dragging && Mathf.Abs(dy) < PrototypeVisualMetrics.StoreDragSlop)
            {
                return;
            }

            _dragging = true;
            var p = _content.localPosition;
            _content.localPosition = new Vector3(p.x, Mathf.Clamp(_startY + dy, 0f, MaxOffset), p.z);
        }

        public bool End()
        {
            var dragged = _dragging;
            _armed = false;
            _dragging = false;
            return dragged;
        }

        private void Clamp()
        {
            if (_content == null)
            {
                return;
            }

            var p = _content.localPosition;
            _content.localPosition = new Vector3(p.x, Mathf.Clamp(p.y, 0f, MaxOffset), p.z);
        }
    }
}
