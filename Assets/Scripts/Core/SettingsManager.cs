using System;
using UnityEngine;

namespace PenaltyShootout
{
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }

        private const string KeyDifficulty = "settings_difficulty";
        private const string KeyGraphics = "settings_graphics";
        private const string KeyMasterVolume = "settings_master_volume";
        private const string KeySfxVolume = "settings_sfx_volume";

        public Difficulty CurrentDifficulty { get; private set; } = Difficulty.Medium;
        public GraphicsQuality CurrentGraphicsQuality { get; private set; } = GraphicsQuality.Medium;
        public float MasterVolume { get; private set; } = 1f;
        public float SfxVolume { get; private set; } = 1f;

        public event Action<Difficulty> OnDifficultyChanged;
        public event Action<GraphicsQuality> OnGraphicsChanged;
        public event Action<float, float> OnVolumeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Load();
        }

        private void Load()
        {
            CurrentDifficulty = (Difficulty)PlayerPrefs.GetInt(KeyDifficulty, (int)Difficulty.Medium);
            CurrentGraphicsQuality = (GraphicsQuality)PlayerPrefs.GetInt(KeyGraphics, (int)GraphicsQuality.Medium);
            MasterVolume = PlayerPrefs.GetFloat(KeyMasterVolume, 1f);
            SfxVolume = PlayerPrefs.GetFloat(KeySfxVolume, 1f);
            ApplyGraphicsQuality(CurrentGraphicsQuality);
        }

        public void SetDifficulty(Difficulty difficulty)
        {
            CurrentDifficulty = difficulty;
            PlayerPrefs.SetInt(KeyDifficulty, (int)difficulty);
            OnDifficultyChanged?.Invoke(difficulty);
        }

        public void SetDifficulty(int difficultyIndex) => SetDifficulty((Difficulty)difficultyIndex);

        public void SetGraphicsQuality(GraphicsQuality quality)
        {
            CurrentGraphicsQuality = quality;
            PlayerPrefs.SetInt(KeyGraphics, (int)quality);
            ApplyGraphicsQuality(quality);
            OnGraphicsChanged?.Invoke(quality);
        }

        public void SetGraphicsQuality(int qualityIndex) => SetGraphicsQuality((GraphicsQuality)qualityIndex);

        private void ApplyGraphicsQuality(GraphicsQuality quality)
        {
            QualitySettings.SetQualityLevel((int)quality, true);
        }

        public void SetVolume(float master, float sfx)
        {
            MasterVolume = master;
            SfxVolume = sfx;
            PlayerPrefs.SetFloat(KeyMasterVolume, master);
            PlayerPrefs.SetFloat(KeySfxVolume, sfx);
            OnVolumeChanged?.Invoke(master, sfx);
            if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(master, sfx);
        }
    }
}
