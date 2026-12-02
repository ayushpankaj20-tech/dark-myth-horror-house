using System;
using UnityEngine;

namespace HH
{
    /// <summary>Player settings (saved with PlayerPrefs): volumes, mouse, field of view, brightness, hints, fullscreen.</summary>
    public static class GameSettings
    {
        public static float Master = 1f, Music = 0.6f, Effects = 1f, Sensitivity = 1f, Fov = 70f, Brightness = 0.5f;
        public static bool InvertY, Hints = true, Fullscreen = true;
        public static event Action Changed;
        static bool loaded;
        static Color baseAmbient; static bool haveBase;

        public static void Load()
        {
            if (!loaded)
            {
                loaded = true;
                Master = PlayerPrefs.GetFloat("hh_master", 1f); Music = PlayerPrefs.GetFloat("hh_music", 0.6f); Effects = PlayerPrefs.GetFloat("hh_fx", 1f);
                Sensitivity = PlayerPrefs.GetFloat("hh_sens", 1f); Fov = PlayerPrefs.GetFloat("hh_fov", 70f); Brightness = PlayerPrefs.GetFloat("hh_bright2", 0.5f);
                InvertY = PlayerPrefs.GetInt("hh_invert", 0) == 1; Hints = PlayerPrefs.GetInt("hh_hints", 1) == 1; Fullscreen = PlayerPrefs.GetInt("hh_full", 1) == 1;
            }
            haveBase = false;   // a new scene: remember its own ambient light again
            Apply();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("hh_master", Master); PlayerPrefs.SetFloat("hh_music", Music); PlayerPrefs.SetFloat("hh_fx", Effects);
            PlayerPrefs.SetFloat("hh_sens", Sensitivity); PlayerPrefs.SetFloat("hh_fov", Fov); PlayerPrefs.SetFloat("hh_bright2", Brightness);
            PlayerPrefs.SetInt("hh_invert", InvertY ? 1 : 0); PlayerPrefs.SetInt("hh_hints", Hints ? 1 : 0); PlayerPrefs.SetInt("hh_full", Fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }

        public static void Apply()
        {
            AudioListener.volume = Master;
            Darkness.Refresh();   // ambient light: Brightness, and much darker in the basement
            var pc = PlayerController.Instance;
            if (pc) { var cam = pc.GetComponentInChildren<Camera>(); if (cam) cam.fieldOfView = Fov; }
#if !UNITY_WEBGL
            if (Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
#endif
            Changed?.Invoke();
        }
    }
}
