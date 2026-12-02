using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace HH.EditorTools
{
    /// <summary>
    /// Making-of footage: records the Game view to DevLog/clips/*.mp4 (Unity Recorder) while in Play mode.
    /// Used with HH.DevTour for scripted camera clips. The DevLog folder is outside Assets, so nothing ends up in the game build.
    /// </summary>
    public static class DevLog
    {
        static RecorderController rc;
        static string current;
        public static string Folder => Path.GetFullPath("DevLog");

        [MenuItem("HH/DevLog/Start Clip", priority = 60)] static void MenuStart() => Debug.Log(StartClip("manual"));
        [MenuItem("HH/DevLog/Stop Clip", priority = 61)] static void MenuStop() => Debug.Log(StopClip());

        public static string StartClip(string name)
        {
            if (!EditorApplication.isPlaying) return "enter Play mode first";
            if (rc != null && rc.IsRecording()) StopClip();
            Directory.CreateDirectory(Path.Combine(Folder, "clips"));
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = name;
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.AudioInputSettings.PreserveAudio = true;
            current = Path.Combine(Folder, "clips", $"{DateTime.Now:yyyy-MM-dd_HHmm}_{name}");
            movie.OutputFile = current;
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = 30;
            rc = new RecorderController(settings);
            rc.PrepareRecording();
            return rc.StartRecording() ? "recording " + current : "could not start recording";
        }

        public static string StopClip()
        {
            if (rc == null || !rc.IsRecording()) return "not recording";
            rc.StopRecording();
            return "saved " + current + ".mp4";
        }

        public static bool IsRecording => rc != null && rc.IsRecording();
    }
}
