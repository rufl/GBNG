// Copyright 2026. Apache License 2.0. See LICENSE in the repository root.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Bridges LocalFilePicker to the Android Storage Access Framework through
/// the SafBridgeActivity Java trampoline (Assets/Plugins/Android/java).
/// The trampoline copies picked documents into
/// persistentDataPath/SafImports and drops a saf-result.txt state file that
/// Poll reads. TryOpenDocuments returns false off Android or when the Java
/// bridge is unavailable, so the caller falls back to the in-app picker.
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

  // 0 = pending, 1 = done (paths set), 2 = cancelled, 3 = error (error set).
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
      case ".voos": return "application/octet-stream";
      default: return null;
    }
  }
}
