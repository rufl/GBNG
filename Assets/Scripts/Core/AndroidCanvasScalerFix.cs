// Copyright 2026. Apache License 2.0. See LICENSE in the repository root.
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Several shipped canvases use ConstantPixelSize scaling, which renders
/// UI at physical pixels and is unusable at phone densities. On Android
/// players, retune those scalers to ScaleWithScreenSize at scene load.
/// Runtime-instantiated canvases are not retroactively fixed.
/// </summary>
public static class AndroidCanvasScalerFix
{
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void Hook()
  {
#if UNITY_ANDROID && !UNITY_EDITOR
    SceneManager.sceneLoaded += OnSceneLoaded;
    Debug.Log("[AndroidCanvasScalerFix] ConstantPixelSize canvases will be retuned at scene load.");
#endif
  }

  static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
  {
    CanvasScaler[] found = Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include);
    int fixedCount = 0;
    for (int i = 0; found.Length > i; i++)
    {
      CanvasScaler scaler = found[i];
      if (scaler == null) continue;
      if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ConstantPixelSize) continue;
      scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
      scaler.referenceResolution = new Vector2(1920f, 1080f);
      scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
      scaler.matchWidthOrHeight = 0.5f;
      fixedCount++;
    }
    if (fixedCount > 0)
    {
      Debug.Log("[AndroidCanvasScalerFix] retuned " + fixedCount + " scaler(s) in scene " + scene.name);
    }
  }
}
