/*
 * Copyright 2026.
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System;
using System.IO;
using UnityEngine;

// Resolves files and directories under Application.streamingAssetsPath to
// real filesystem paths. On desktop/Editor the streaming assets are a real
// directory and paths are returned unchanged. In an Android player the
// assets live inside the APK (the streamingAssetsPath is a jar: URL), so
// File/Directory/native reads cannot use them directly: requested files or
// directory trees are copied synchronously to
// Application.persistentDataPath/StreamingAssets on first use and served
// from there on later calls. The cache is wiped when Application.version
// changes. All calls must happen on the Unity main thread.
public static class StreamingAssets
{
  const string CacheDirectoryName = "StreamingAssets";
  const string VersionMarkerFileName = ".streaming-assets-version";

  static bool extractionInitialized;
#if UNITY_ANDROID && !UNITY_EDITOR
  static AndroidJavaObject assetManager;
#endif

  public static bool NeedsExtraction
  {
    get
    {
#if UNITY_ANDROID && !UNITY_EDITOR
      return true;
#else
      return false;
#endif
    }
  }

  // Root directory that mirrors Application.streamingAssetsPath. Files
  // under it only exist after Resolve has extracted their subtree, so
  // prefer Resolve for concrete files/directories.
  public static string CacheRoot
  {
    get
    {
      return NeedsExtraction
        ? Path.Combine(Application.persistentDataPath, CacheDirectoryName)
        : Application.streamingAssetsPath;
    }
  }

  public static string Resolve(params string[] segments)
  {
    string relativePath = Normalize(string.Join("/", segments));
    if (!NeedsExtraction)
    {
      return Path.Combine(Application.streamingAssetsPath, ToLocalPath(relativePath));
    }

    EnsureExtractionInitialized();
    string destinationPath = Path.Combine(CacheRoot, ToLocalPath(relativePath));
    if (File.Exists(destinationPath))
    {
      return destinationPath;
    }

    Extract(relativePath);
    return destinationPath;
  }

  static string Normalize(string path)
  {
    return (path ?? string.Empty).Replace('\\', '/').Trim('/');
  }

  static string ToLocalPath(string slashPath)
  {
    return slashPath.Replace('/', Path.DirectorySeparatorChar);
  }

#if UNITY_ANDROID && !UNITY_EDITOR
  static void EnsureExtractionInitialized()
  {
    if (extractionInitialized)
    {
      return;
    }
    extractionInitialized = true;

    string cacheRoot = CacheRoot;
    Directory.CreateDirectory(cacheRoot);
    string markerPath = Path.Combine(cacheRoot, VersionMarkerFileName);
    string currentVersion = File.Exists(markerPath) ? File.ReadAllText(markerPath) : null;
    if (!string.Equals(currentVersion, Application.version, StringComparison.Ordinal))
    {
      foreach (string entry in Directory.GetFileSystemEntries(cacheRoot))
      {
        if (Directory.Exists(entry))
        {
          Directory.Delete(entry, recursive: true);
        }
        else
        {
          File.Delete(entry);
        }
      }
      File.WriteAllText(markerPath, Application.version);
    }

    var playerClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
    AndroidJavaObject activity = playerClass.GetStatic<AndroidJavaObject>("currentActivity");
    assetManager = activity.Call<AndroidJavaObject>("getAssets");
    activity.Dispose();
    playerClass.Dispose();
  }

  static void Extract(string assetPath)
  {
    string destinationPath = Path.Combine(CacheRoot, ToLocalPath(assetPath));
    string[] entries = null;
    try
    {
      entries = assetManager.Call<string[]>("list", assetPath);
    }
    catch (Exception e)
    {
      Debug.LogError($"StreamingAssets: list('{assetPath}') failed, treating as file: {e.Message}");
    }
    if (entries != null && entries.Length > 0)
    {
      Directory.CreateDirectory(destinationPath);
      foreach (string entry in entries)
      {
        Extract(assetPath + "/" + entry);
      }
      return;
    }

    AndroidJavaObject input = null;
    try
    {
      input = assetManager.Call<AndroidJavaObject>("open", assetPath);
    }
    catch (Exception e)
    {
      // Do not create a directory at a file's destination: callers then try
      // to read the directory as a file and fail with a confusing error.
      Debug.LogError($"StreamingAssets: could not open '{assetPath}' from APK: {e.Message}");
      return;
    }

    try
    {
      string parent = Path.GetDirectoryName(destinationPath);
      if (!string.IsNullOrEmpty(parent))
      {
        Directory.CreateDirectory(parent);
      }
      var buffered = new AndroidJavaObject("java.io.BufferedInputStream", input);
      try
      {
        using (var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write))
        {
          byte[] buffer = new byte[8192];
          int read;
          while ((read = buffered.Call<int>("read", buffer)) > 0)
          {
            output.Write(buffer, 0, read);
          }
        }
      }
      finally
      {
        buffered.Dispose();
      }
    }
    finally
    {
      input.Dispose();
    }
  }
#else
  static void EnsureExtractionInitialized() { }

  static void Extract(string assetPath) { }
#endif
}
