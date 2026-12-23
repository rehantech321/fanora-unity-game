using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PenaltyShootout
{
    public class PowerMeter : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Image fillImage;
        public float cycleSpeed = 1.4f;
        public bool IsCharging { get; private set; }
        public float CurrentPower { get; private set; }

        public event Action<float> OnPowerConfirmed;

        private Coroutine _chargeRoutine;

        public void OnPointerDown(PointerEventData eventData)
        {
            BeginCharging();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ConfirmPower();
        }

        public void BeginCharging()
        {
            if (IsCharging) return;
            IsCharging = true;
            _chargeRoutine = StartCoroutine(ChargeLoop());
        }

        private IEnumerator ChargeLoop()
        {
            float t = 0f;
            while (IsCharging)
            {
                t += Time.deltaTime * cycleSpeed;
                CurrentPower = Mathf.Abs(Mathf.Sin(t));
                if (fillImage != null) fillImage.fillAmount = CurrentPower;
                yield return null;
            }
        }

        public void ConfirmPower()
        {
            if (!IsCharging) return;
            IsCharging = false;
            if (_chargeRoutine != null) StopCoroutine(_chargeRoutine);
            OnPowerConfirmed?.Invoke(Mathf.Clamp01(CurrentPower));
        }

        public static string GetPowerLabel(float power01)
        {
            if (power01 < 0.3f) return "LOW";
            if (power01 < 0.6f) return "MEDIUM";
            if (power01 < 0.85f) return "HIGH";
            return "MAXIMUM";
        }

        public void ResetMeter()
        {
            IsCharging = false;
            CurrentPower = 0f;
            if (fillImage != null) fillImage.fillAmount = 0f;
            if (_chargeRoutine != null) StopCoroutine(_chargeRoutine);
        }
    }
}
