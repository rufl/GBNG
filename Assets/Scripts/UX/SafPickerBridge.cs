// Copyright 2026. Apache License 2.0. See LICENSE in the repository root.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Bridges LocalFilePicker to the Android Storage Access Framework through
/// the SafBridgeActivity Java trampoline (Assets/Plugins/Android/java).
/// The trampoline copies picked files and imported folders into
/// persistentDataPath/SafImports and reports completion through saf-result.txt.
/// The TryOpen methods return false off Android or when the Java bridge is
/// unavailable, so the caller can use the in-app picker as a fallback.
/// </summary>
public static class SafPickerBridge
{
  const string ResultFileName = "saf-result.txt";
  const string ImportDirName = "SafImports";
  const string BridgeClass = "com.gamebuilder.saf.SafBridge";

  static string ResultFilePath
  {
    get { return Path.Combine(Application.persistentDataPath, ImportDirName, ResultFileName); }
  }

  public static bool TryOpenDocuments(string[] extensions, bool allowMultiple)
  {
#if UNITY_ANDROID && !UNITY_EDITOR
    try
    {
      string resultPath = ResultFilePath;
      if (File.Exists(resultPath)) File.Delete(resultPath);

      AndroidJavaClass playerClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
      AndroidJavaObject activity = playerClass.GetStatic<AndroidJavaObject>("currentActivity");
      if (activity == null)
      {
        playerClass.Dispose();
        return false;
      }

      AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass);
      bridge.CallStatic("openDocuments", activity, ToMimeTypes(extensions), allowMultiple);
      activity.Dispose();
      bridge.Dispose();
      playerClass.Dispose();
      return true;
    }
    catch (Exception exception)
    {
      Debug.LogError("[SafPickerBridge] launch failed, falling back to in-app picker: " +
        exception.Message);
      return false;
    }
#else
    return false;
#endif
  }

  public static bool TryOpenDirectory(string mode, string sourcePath)
  {
#if UNITY_ANDROID && !UNITY_EDITOR
    if (mode != "import" && mode != "export") return false;
    if (mode == "export" && string.IsNullOrEmpty(sourcePath)) return false;
    try
    {
      string resultPath = ResultFilePath;
      if (File.Exists(resultPath)) File.Delete(resultPath);

      AndroidJavaClass playerClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
      AndroidJavaObject activity = playerClass.GetStatic<AndroidJavaObject>("currentActivity");
      if (activity == null)
      {
        playerClass.Dispose();
        return false;
      }

      AndroidJavaClass bridge = new AndroidJavaClass(BridgeClass);
      bridge.CallStatic("openDirectory", activity, mode, sourcePath ?? string.Empty);
      activity.Dispose();
      bridge.Dispose();
      playerClass.Dispose();
      return true;
    }
    catch (Exception exception)
    {
      Debug.LogError("[SafPickerBridge] directory picker launch failed: " + exception.Message);
      return false;
    }
#else
    return false;
#endif
  }

  /// <summary>Deletes an imported SAF staging file or directory inside SafImports.</summary>
  public static void DeleteImportedPath(string path)
  {
    if (string.IsNullOrWhiteSpace(path)) return;
    try
    {
      string root = Path.GetFullPath(Path.Combine(Application.persistentDataPath, ImportDirName))
        .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
      string fullPath = Path.GetFullPath(path);
      string prefix = root + Path.DirectorySeparatorChar;
      if (!fullPath.StartsWith(prefix, StringComparison.Ordinal) ||
          string.Equals(fullPath, ResultFilePath, StringComparison.Ordinal))
      {
        return;
      }

      if (File.Exists(fullPath)) File.Delete(fullPath);
      else if (Directory.Exists(fullPath)) Directory.Delete(fullPath, true);
    }
    catch (Exception exception)
    {
      Debug.LogWarning("[SafPickerBridge] could not remove imported staging path: " + exception.Message);
    }
  }

  // 0 = pending, 1 = done (paths may be empty for directory export), 2 = cancelled, 3 = error.
  public static int Poll(out string[] paths, out string error)
  {
    paths = new string[0];
    error = null;
    string resultPath = ResultFilePath;
    if (!File.Exists(resultPath)) return 0;
    string[] lines;
    try
    {
      lines = File.ReadAllLines(resultPath);
    }
    catch (Exception)
    {
      return 0;
    }
    if (lines.Length == 0) return 0;
    try { File.Delete(resultPath); }
    catch (Exception) { }
    string state = lines[0].Trim();
    if (state == "done")
    {
      List<string> found = new List<string>();
      for (int i = 2; lines.Length > i; i++)
      {
        string path = lines[i].Trim();
        if (path.Length > 0) found.Add(path);
      }
      paths = found.ToArray();
      return 1;
    }
    if (state == "cancelled") return 2;
    error = lines.Length > 1 ? lines[1] : "SAF pick failed.";
    return 3;
  }

  static string[] ToMimeTypes(string[] extensions)
  {
    List<string> mimes = new List<string>();
    if (extensions != null)
    {
      for (int i = 0; extensions.Length > i; i++)
      {
        string mime = MimeForExtension(extensions[i]);
        if (mime == null) return new string[] { "*/*" };
        if (!mimes.Contains(mime)) mimes.Add(mime);
      }
    }
    if (mimes.Count == 0) mimes.Add("*/*");
    return mimes.ToArray();
  }

  static string MimeForExtension(string extension)
  {
    string ext = (extension ?? string.Empty).Trim().ToLowerInvariant();
    if (ext.Length > 0 && !ext.StartsWith(".")) ext = "." + ext;
    switch (ext)
    {
      case ".png": return "image/png";
      case ".jpg":
      case ".jpeg": return "image/jpeg";
      case ".gif": return "image/gif";
      case ".bmp": return "image/bmp";
      case ".webp": return "image/webp";
      case ".wav": return "audio/wav";
      case ".ogg": return "audio/ogg";
      case ".mp3": return "audio/mpeg";
      case ".flac": return "audio/flac";
      default: return null;
    }
  }
}
