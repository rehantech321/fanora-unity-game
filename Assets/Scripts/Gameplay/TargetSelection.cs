using System;
using UnityEngine;
using UnityEngine.UI;

namespace PenaltyShootout
{
    public class TargetSelection : MonoBehaviour
    {
        [Serializable]
        public class TargetZone
        {
            public TargetArea area;
            public Button button;
            public Image highlight;
            public Transform worldMarker;
        }

        public TargetZone[] zones = new TargetZone[9];
        public float randomnessRadius = 0.18f;

        public TargetArea SelectedArea { get; private set; }
        public Vector3 SelectedWorldPoint { get; private set; }
        public bool HasSelection { get; private set; }

        public event Action<TargetArea, Vector3> OnTargetChosen;

        private void Awake()
        {
            foreach (var zone in zones)
            {
                if (zone == null) continue;
                var z = zone;
                if (z.button != null)
                {
                    z.button.onClick.AddListener(() => Choose(z));
                }
                if (z.highlight != null) z.highlight.enabled = false;
            }
        }

        private void Choose(TargetZone zone)
        {
            foreach (var z in zones)
            {
                if (z?.highlight != null) z.highlight.enabled = false;
            }
            if (zone.highlight != null) zone.highlight.enabled = true;

            Vector3 jitter = new Vector3(
                UnityEngine.Random.Range(-randomnessRadius, randomnessRadius),
                UnityEngine.Random.Range(-randomnessRadius, randomnessRadius),
                0f);

            SelectedArea = zone.area;
            SelectedWorldPoint = zone.worldMarker != null ? zone.worldMarker.position + jitter : jitter;
            HasSelection = true;

            OnTargetChosen?.Invoke(SelectedArea, SelectedWorldPoint);
        }

        public void ResetSelection()
        {
            HasSelection = false;
            foreach (var z in zones)
            {
                if (z?.highlight != null) z.highlight.enabled = false;
            }
        }

        public void SetInteractable(bool interactable)
        {
            foreach (var z in zones)
            {
                if (z?.button != null) z.button.interactable = interactable;
            }
        }
    }
}
