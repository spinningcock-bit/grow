using UnityEngine;

namespace Grow.Core
{
    public static class DisplaySettings
    {
        const string PrefKey = "Grow.DisplayMode";

        public enum Mode
        {
            Windowed = 0,
            Fullscreen = 1
        }

        public static Mode CurrentMode
        {
            get => (Mode)PlayerPrefs.GetInt(PrefKey, (int)Mode.Windowed);
            set
            {
                PlayerPrefs.SetInt(PrefKey, (int)value);
                PlayerPrefs.Save();
                Apply(value);
            }
        }

        public static void ApplySaved()
        {
            Apply(CurrentMode);
        }

        public static void Apply(Mode mode)
        {
            switch (mode)
            {
                case Mode.Fullscreen:
                    Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                    Screen.fullScreen = true;
                    break;
                default:
                    Screen.fullScreenMode = FullScreenMode.Windowed;
                    Screen.fullScreen = false;
                    if (Screen.width < 1280)
                    {
                        Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
                    }

                    break;
            }
        }
    }
}