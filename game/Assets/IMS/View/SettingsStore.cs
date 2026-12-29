using UnityEngine;

namespace IMS.View
{
    public sealed class SettingsStore
    {
        private const string KeySound = "ims.settings.sound";
        private const string KeyMusic = "ims.settings.music";
        private const string KeyVibration = "ims.settings.vibration";
        private const string KeyReducedMotion = "ims.settings.reduced_motion";
        private const string KeyLanguage = "ims.settings.language";

        private readonly bool _usePlayerPrefs;

        public bool SoundOn { get; private set; }
        public bool MusicOn { get; private set; }
        public bool VibrationOn { get; private set; }
        public bool ReducedMotion { get; private set; }
        public string Language { get; private set; }

        public SettingsStore(bool usePlayerPrefs = true)
        {
            _usePlayerPrefs = usePlayerPrefs;
            if (_usePlayerPrefs)
            {
                SoundOn = PlayerPrefs.GetInt(KeySound, 1) != 0;
                MusicOn = PlayerPrefs.GetInt(KeyMusic, 1) != 0;
                VibrationOn = PlayerPrefs.GetInt(KeyVibration, 1) != 0;
                ReducedMotion = PlayerPrefs.GetInt(KeyReducedMotion, 0) != 0;
                Language = PlayerPrefs.GetString(KeyLanguage, "en");
                if (string.IsNullOrEmpty(Language))
                {
                    Language = "en";
                }
            }
            else
            {
                SoundOn = true;
                MusicOn = true;
                VibrationOn = true;
                ReducedMotion = false;
                Language = "en";
            }
        }

        public void SetSound(bool on)
        {
            SoundOn = on;
            SaveBool(KeySound, on);
        }

        public void SetMusic(bool on)
        {
            MusicOn = on;
            SaveBool(KeyMusic, on);
        }

        public void SetVibration(bool on)
        {
            VibrationOn = on;
            SaveBool(KeyVibration, on);
        }

        public void SetReducedMotion(bool on)
        {
            ReducedMotion = on;
            SaveBool(KeyReducedMotion, on);
        }

        public void SetLanguage(string code)
        {
            Language = string.IsNullOrEmpty(code) ? "en" : code;
            if (_usePlayerPrefs)
            {
                PlayerPrefs.SetString(KeyLanguage, Language);
                PlayerPrefs.Save();
            }
        }

        private void SaveBool(string key, bool val)
        {
            if (_usePlayerPrefs)
            {
                PlayerPrefs.SetInt(key, val ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
