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
      blockers.AppendLine("The configured Monaco browser uses desktop CEF packages; no Android CEF engine is declared.");
    }

    details.AppendLine("Android build readiness check");
    if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
    {
      blockers.AppendLine("ARM64 is not enabled in Android Player Settings.");
    }
    else
    {
      details.AppendLine("ARM64 target is enabled.");
    }
    if (blockers.Length == 0)
    {
      details.AppendLine("No V8 or CEF blockers were detected by this check.");
      Debug.Log(details.ToString());
      EditorUtility.DisplayDialog("Android build readiness", details.ToString(), "OK");
      return;
    }

    details.AppendLine("Blocking dependencies:");
    details.Append(blockers);
    details.AppendLine("Do not treat an APK build as a functional Android editor until these native dependencies are provided and tested on ARM64.");
    Debug.LogError(details.ToString());
    EditorUtility.DisplayDialog("Android build readiness", details.ToString(), "OK");
  }
}
