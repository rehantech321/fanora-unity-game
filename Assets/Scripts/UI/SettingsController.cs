using UnityEngine;
using UnityEngine.UI;

namespace PenaltyShootout
{
    public class SettingsController : MonoBehaviour
    {
        public SettingsManager settingsManager;
        public Dropdown difficultyDropdown;
        public Dropdown graphicsDropdown;
        public Slider masterVolumeSlider;
        public Slider sfxVolumeSlider;

        private void Start()
        {
            if (difficultyDropdown != null)
            {
                difficultyDropdown.value = (int)settingsManager.CurrentDifficulty;
                difficultyDropdown.onValueChanged.AddListener(v => settingsManager.SetDifficulty(v));
            }
            if (graphicsDropdown != null)
            {
                graphicsDropdown.value = (int)settingsManager.CurrentGraphicsQuality;
                graphicsDropdown.onValueChanged.AddListener(v => settingsManager.SetGraphicsQuality(v));
            }
            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.value = settingsManager.MasterVolume;
                masterVolumeSlider.onValueChanged.AddListener(v => settingsManager.SetVolume(v, sfxVolumeSlider != null ? sfxVolumeSlider.value : settingsManager.SfxVolume));
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.value = settingsManager.SfxVolume;
                sfxVolumeSlider.onValueChanged.AddListener(v => settingsManager.SetVolume(masterVolumeSlider != null ? masterVolumeSlider.value : settingsManager.MasterVolume, v));
            }
        }
    }
}
