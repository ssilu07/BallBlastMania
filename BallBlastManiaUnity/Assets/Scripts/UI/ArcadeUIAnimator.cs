using UnityEngine;
using UnityEngine.EventSystems;

namespace BallBlastMania.UI
{
    /// <summary>
    /// Tactile arcade button micro-interactions: smooth hover lift, snappy squish on press,
    /// and optional gentle breathing pulse for primary Call-To-Action buttons.
    /// </summary>
    public class ArcadeButtonAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public bool enablePulse;
        public float pulseAmplitude = 0.032f;
        public float pulseSpeed = 3.2f;

        private bool _hovered;
        private bool _pressed;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        public void OnPointerEnter(PointerEventData eventData) => _hovered = true;
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; _pressed = false; }
        public void OnPointerDown(PointerEventData eventData) => _pressed = true;
        public void OnPointerUp(PointerEventData eventData) => _pressed = false;

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            transform.localScale = _baseScale;
        }

        private void Update()
        {
            float target = 1f;
            if (_pressed) target = 0.92f;
            else if (_hovered) target = 1.045f;
            else if (enablePulse) target = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmplitude;

            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale * target, Time.unscaledDeltaTime * 18f);
        }
    }

    /// <summary>
    /// Snappy spring pop-in animation whenever a modal/panel becomes active.
    /// </summary>
    public class PanelPopIn : MonoBehaviour
    {
        private float _t;

        private void OnEnable()
        {
            _t = 0f;
            transform.localScale = Vector3.one * 0.86f;
        }

        private void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime * 5.5f);
            // Smooth ease-out-back overshoot
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float eased = 1f + c3 * Mathf.Pow(_t - 1f, 3f) + c1 * Mathf.Pow(_t - 1f, 2f);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1f, eased);
        }
    }
}
