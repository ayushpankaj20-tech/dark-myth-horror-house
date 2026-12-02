using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HH.EditorTools
{
    /// <summary>
    /// Tiny file-based remote control so the build/test steps can be run without clicking:
    /// write commands into &lt;project&gt;/HHBridge/cmd.txt, results go to out.txt, console to log.txt.
    /// Commands: status | refresh | menu &lt;path&gt; | play | stop | call Type.Method args.. | clearlog
    /// </summary>
    [InitializeOnLoad]
    public static class HHBridge
    {
        static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "HHBridge"));
        static string CmdPath => Path.Combine(Dir, "cmd.txt");
        static string OutPath => Path.Combine(Dir, "out.txt");
        static string LogPath => Path.Combine(Dir, "log.txt");
        static readonly object fileLock = new object();
        static double nextCheck;

        static HHBridge()
        {
            Directory.CreateDirectory(Dir);
            PlayerSettings.runInBackground = true;
            EditorApplication.update += Tick;
            Application.logMessageReceivedThreaded += OnLog;
            CompilationPipeline.assemblyCompilationFinished += OnCompiled;
            Out($"bridge loaded (playing={EditorApplication.isPlaying})");
        }

        static void Append(string path, string line)
        {
            lock (fileLock)
            {
                try { File.AppendAllText(path, $"{DateTime.Now:HH:mm:ss} {line}\n"); } catch { }
            }
        }

        static void Out(string line) => Append(OutPath, line);

        static void OnLog(string msg, string stack, LogType type)
        {
            string s = $"[{type}] {msg}";
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                s += "\n    " + string.Join("\n    ", (stack ?? "").Split('\n').Take(4));
            Append(LogPath, s);
        }

        static void OnCompiled(string assembly, CompilerMessage[] messages)
        {
            foreach (var m in messages)
                if (m.type == CompilerMessageType.Error)
                    Append(LogPath, $"[CompileError] {Path.GetFileName(assembly)} {m.file}({m.line}): {m.message}");
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 0.25;
            if (!File.Exists(CmdPath)) return;

            string[] lines;
            try
            {
                lines = File.ReadAllLines(CmdPath);
                File.Delete(CmdPath);
            }
            catch { return; }

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                try { Run(line); }
                catch (Exception e) { Out($"ERR {line} -> {e.GetType().Name}: {e.Message}"); }
            }
        }

        static void Run(string line)
        {
            var parts = SplitArgs(line);
            string cmd = parts[0].ToLowerInvariant();
            string rest = line.Length > parts[0].Length ? line.Substring(parts[0].Length).Trim() : "";

            switch (cmd)
            {
                case "status":
                    Out($"status playing={EditorApplication.isPlaying} compiling={EditorApplication.isCompiling} scene={EditorSceneManager.GetActiveScene().path}");
                    break;
                case "refresh":
                    AssetDatabase.Refresh();
                    Out("refresh done");
                    break;
                case "menu":
                    Out($"menu '{rest}' -> {EditorApplication.ExecuteMenuItem(rest)}");
                    break;
                case "open":
                    EditorSceneManager.OpenScene(rest);
                    Out($"opened {rest}");
                    break;
                case "play":
                    EditorApplication.isPlaying = true;
                    Out("play requested");
                    break;
                case "stop":
                    EditorApplication.isPlaying = false;
                    Out("stop requested");
                    break;
                case "clearlog":
                    lock (fileLock) { File.WriteAllText(LogPath, ""); }
                    Out("log cleared");
                    break;
                case "call":
                    Out($"call {rest} -> {Call(parts.Skip(1).ToArray())}");
                    break;
                default:
                    Out($"unknown command: {line}");
                    break;
            }
        }

        static string Call(string[] p)
        {
            string full = p[0];
            int dot = full.LastIndexOf('.');
            string typeName = full.Substring(0, dot), methodName = full.Substring(dot + 1);
            var args = p.Skip(1).ToArray();

            Type type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(typeName, false))
                .FirstOrDefault(t => t != null);
            if (type == null) return $"type not found: {typeName}";

            var method = type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == methodName && m.GetParameters().Length == args.Length);
            if (method == null) return $"method not found: {methodName}/{args.Length}";

            var ps = method.GetParameters();
            var values = new object[args.Length];
            for (int i = 0; i < args.Length; i++)
                values[i] = Convert.ChangeType(args[i], ps[i].ParameterType, CultureInfo.InvariantCulture);
            var result = method.Invoke(null, values);
            return result == null ? "ok" : result.ToString();
        }

        static List<string> SplitArgs(string s)
        {
            var list = new List<string>();
            var sb = new StringBuilder();
            bool q = false;
            foreach (char c in s)
            {
                if (c == '"') { q = !q; continue; }
                if (c == ' ' && !q) { if (sb.Length > 0) { list.Add(sb.ToString()); sb.Clear(); } continue; }
                sb.Append(c);
            }
            if (sb.Length > 0) list.Add(sb.ToString());
            return list;
        }
    }
}
