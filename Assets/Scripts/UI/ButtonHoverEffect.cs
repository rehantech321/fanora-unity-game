using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PenaltyShootout
{
    // Purely cosmetic scale feedback on hover/press. Independent of Button's own
    // click wiring, so it can be added to any menu button without touching
    // MenuController's listeners.
    public class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.05f;
        public float pressScale = 0.95f;
        public float speed = 10f;

        private Vector3 _baseScale;
        private Vector3 _targetScale;
        private Coroutine _routine;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _targetScale = _baseScale;
        }

        public void OnPointerEnter(PointerEventData eventData) => SetTarget(_baseScale * hoverScale);
        public void OnPointerExit(PointerEventData eventData) => SetTarget(_baseScale);
        public void OnPointerDown(PointerEventData eventData) => SetTarget(_baseScale * pressScale);
        public void OnPointerUp(PointerEventData eventData) => SetTarget(_baseScale * hoverScale);

        private void SetTarget(Vector3 target)
        {
            _targetScale = target;
            if (_routine == null) _routine = StartCoroutine(AnimateRoutine());
        }

        private IEnumerator AnimateRoutine()
        {
            while ((transform.localScale - _targetScale).sqrMagnitude > 0.0001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * speed);
                yield return null;
            }
            transform.localScale = _targetScale;
            _routine = null;
        }
    }
}
