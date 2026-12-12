using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class AndroidBuildReadinessCheck
{
  const string V8PluginPath = "Assets/Plugins/V8InUnity/libv8_in_unity.so";
  const string CefPackage = "dev.voltstro.unitywebbrowser.engine.cef";
  const string LinuxCefPackage = "dev.voltstro.unitywebbrowser.engine.cef.linux.x64";
  const string WindowsCefPackage = "dev.voltstro.unitywebbrowser.engine.cef.win.x64";

  [MenuItem("Tools/Game Builder/Android/Check build readiness")]
  static void CheckBuildReadiness()
  {
    var blockers = new StringBuilder();
    var limitations = new StringBuilder();
    var details = new StringBuilder();
    PluginImporter v8Importer = AssetImporter.GetAtPath(V8PluginPath) as PluginImporter;

    if (v8Importer == null)
    {
      blockers.AppendLine("V8 native plugin is missing: " + V8PluginPath);
    }
    else if (!v8Importer.GetCompatibleWithPlatform(BuildTarget.Android))
    {
      blockers.AppendLine("V8 native plugin is not enabled for Android. The project currently contains only its Linux x86_64 binary.");
    }

    string projectRoot = Directory.GetParent(Application.dataPath).FullName;
    string manifestPath = Path.Combine(projectRoot, "Packages", "manifest.json");
    string manifest = File.ReadAllText(manifestPath);
    if (manifest.Contains(CefPackage) || manifest.Contains(LinuxCefPackage) || manifest.Contains(WindowsCefPackage))
    {
      limitations.AppendLine("Monaco/CEF is unavailable; Android uses the built-in code editor.");
    }
    limitations.AppendLine("Android editing supports single-finger selection and two-finger camera pan/pinch; validate gestures on ARM64 devices.");
    limitations.AppendLine("Android does not have a configured Assimp native library; Assimp-based local model imports will produce missing-asset placeholders.");

    details.AppendLine("Android build readiness check");
    if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
    {
      blockers.AppendLine("ARM64 is not enabled in Android Player Settings.");
    }
    else
    {
      details.AppendLine("ARM64 target is enabled.");
    }
    if (blockers.Length > 0)
    {
      details.AppendLine("Blocking dependencies:");
      details.Append(blockers);
    }
    if (limitations.Length > 0)
    {
      details.AppendLine("Feature limitations:");
      details.Append(limitations);
    }
    if (blockers.Length == 0)
    {
      Debug.Log(details.ToString());
    }
    else
    {
      details.AppendLine("Do not treat an APK build as a functional Android editor until blocking runtime dependencies are provided and tested on ARM64.");
      Debug.LogError(details.ToString());
    }
    EditorUtility.DisplayDialog("Android build readiness", details.ToString(), "OK");
  }
}
