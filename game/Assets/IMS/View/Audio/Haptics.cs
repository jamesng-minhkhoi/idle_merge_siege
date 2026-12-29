namespace IMS.View
{
    /// <summary>
    /// Lightweight haptic feedback wrapper.
    /// Respects SettingsStore.VibrationOn.
    /// Intentionally does NOT call Handheld.Vibrate() because on Android that
    /// auto-injects android.permission.VIBRATE into the manifest.
    /// </summary>
    public static class Haptics
    {
        private static SettingsStore _settings;

        public static void Bind(SettingsStore settings)
        {
            _settings = settings;
        }

        public static bool IsEnabled
        {
            get { return _settings != null && _settings.VibrationOn; }
        }

        public static void PlayLight()
        {
            if (!IsEnabled)
            {
                return;
            }
            // No-op without native plugin so Android stays permission-free (no VIBRATE permission).
        }

        public static void PlayStrong()
        {
            if (!IsEnabled)
            {
                return;
            }
            // No-op without native plugin so Android stays permission-free (no VIBRATE permission).
        }
    }
}
