using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class AndroidBuildReadinessCheck
{
  const string V8PluginPath = "Assets/Plugins/V8InUnity/libv8_in_unity.so";
  const string AndroidV8PluginPath = "Assets/Plugins/Android/libs/arm64-v8a/libv8_in_unity.so";
  const string AndroidAssimpPluginPath = "Assets/Plugins/Android/libs/arm64-v8a/libassimp.so";
  const string CefPackage = "dev.voltstro.unitywebbrowser.engine.cef";
  const string LinuxCefPackage = "dev.voltstro.unitywebbrowser.engine.cef.linux.x64";
  const string WindowsCefPackage = "dev.voltstro.unitywebbrowser.engine.cef.win.x64";

  [MenuItem("Tools/Game Builder/Android/Check build readiness")]
  static void CheckBuildReadiness()
  {
    var blockers = new StringBuilder();
    var limitations = new StringBuilder();
    var details = new StringBuilder();
    string projectRoot = Directory.GetParent(Application.dataPath).FullName;
    string androidV8Path = Path.Combine(projectRoot, AndroidV8PluginPath.Replace('/', Path.DirectorySeparatorChar));
    if (!File.Exists(androidV8Path))
    {
      blockers.AppendLine("Android ARM64 V8 plugin is missing: " + AndroidV8PluginPath);
    }
    else
    {
      byte[] elfHeader = new byte[20];
      using (FileStream stream = File.OpenRead(androidV8Path))
      {
        stream.Read(elfHeader, 0, elfHeader.Length);
      }
      // e_machine at offset 18 (little-endian): 183 == EM_AARCH64.
      if (BitConverter.ToUInt16(elfHeader, 18) != 183)
      {
        blockers.AppendLine("Android V8 plugin is not an AArch64 ELF binary: " + AndroidV8PluginPath);
      }
      PluginImporter androidV8Importer = AssetImporter.GetAtPath(AndroidV8PluginPath) as PluginImporter;
      if (androidV8Importer == null || !androidV8Importer.GetCompatibleWithPlatform(BuildTarget.Android))
      {
        blockers.AppendLine("Android ARM64 V8 plugin is not enabled for Android in its PluginImporter settings.");
      }
    }
    string androidAssimpPath = Path.Combine(projectRoot, AndroidAssimpPluginPath.Replace('/', Path.DirectorySeparatorChar));
    if (!File.Exists(androidAssimpPath))
    {
      blockers.AppendLine("Android ARM64 Assimp plugin is missing: " + AndroidAssimpPluginPath);
    }
    else
    {
      byte[] assimpElfHeader = new byte[20];
      using (FileStream stream = File.OpenRead(androidAssimpPath))
      {
        stream.Read(assimpElfHeader, 0, assimpElfHeader.Length);
      }
      if (BitConverter.ToUInt16(assimpElfHeader, 18) != 183)
      {
        blockers.AppendLine("Android Assimp plugin is not an AArch64 ELF binary: " + AndroidAssimpPluginPath);
      }
      PluginImporter androidAssimpImporter = AssetImporter.GetAtPath(AndroidAssimpPluginPath) as PluginImporter;
      if (androidAssimpImporter == null || !androidAssimpImporter.GetCompatibleWithPlatform(BuildTarget.Android))
      {
        blockers.AppendLine("Android ARM64 Assimp plugin is not enabled for Android in its PluginImporter settings.");
      }
    }
    PluginImporter v8Importer = AssetImporter.GetAtPath(V8PluginPath) as PluginImporter;
    if (v8Importer == null)
    {
      limitations.AppendLine("Linux x86_64 V8 plugin is missing: " + V8PluginPath);
    }

    string manifestPath = Path.Combine(projectRoot, "Packages", "manifest.json");
    string manifest = File.ReadAllText(manifestPath);
    if (manifest.Contains(CefPackage) || manifest.Contains(LinuxCefPackage) || manifest.Contains(WindowsCefPackage))
    {
      limitations.AppendLine("Monaco/CEF is unavailable; Android uses the built-in code editor.");
    }
    limitations.AppendLine("Android editing supports single-finger selection and two-finger camera pan/pinch; validate gestures on ARM64 devices.");
    limitations.AppendLine("Android Assimp model imports use the ARM64 libassimp plugin; validate model import on ARM64 devices.");

    details.AppendLine("Android build readiness check");
    if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
    {
      blockers.AppendLine("ARM64 is not enabled in Android Player Settings.");
    }
    else
    {
      details.AppendLine("ARM64 target is enabled.");
    }
    if (36 > (int)PlayerSettings.Android.targetSdkVersion)
    {
      blockers.AppendLine("Android target SDK is below 36 (current Google Play submission requirement).");
    }
    else
    {
      details.AppendLine("Android target SDK " + (int)PlayerSettings.Android.targetSdkVersion + " is set.");
    }
    if (!PlayerSettings.Android.useCustomKeystore)
    {
      limitations.AppendLine("Android build uses the debug keystore; configure a release keystore before Play upload.");
    }
    else
    {
      details.AppendLine("Custom Android keystore is configured.");
      string keystoreName = PlayerSettings.Android.keystoreName ?? string.Empty;
      if (keystoreName.Length > 0 && !keystoreName.Contains("{inproject}"))
      {
        string keystorePath = Path.IsPathRooted(keystoreName) ? keystoreName
          : Path.Combine(projectRoot, keystoreName.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(keystorePath))
        {
          blockers.AppendLine("Configured Android keystore file is missing: " + keystoreName);
        }
      }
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
