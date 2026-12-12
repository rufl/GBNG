// Copyright 2026. Apache License 2.0. See LICENSE in the repository root.
using UnityEngine;

/// Applies a device-tiered quality profile on Android players before the
/// first scene loads. Desktop/Editor behavior is unchanged.
public static class AndroidPerformanceProfile
{
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void ApplyOnStartup()
  {
#if UNITY_ANDROID && !UNITY_EDITOR
    int ramMb = SystemInfo.systemMemorySize;
    int gpuMb = SystemInfo.graphicsMemorySize;
    int tier = 2;
    if (5500 > ramMb || (gpuMb > 0 && 1024 > gpuMb)) tier = 1;
    if (3000 > ramMb) tier = 0;
    Apply(tier);
    Debug.Log("[AndroidPerformanceProfile] tier=" + tier + " ramMb=" + ramMb +
      " gpuMb=" + gpuMb + " gpu=" + SystemInfo.graphicsDeviceName);
#endif
  }

  static void Apply(int tier)
  {
    QualitySettings.vSyncCount = 0;
    QualitySettings.streamingMipmapsActive = true;
    if (tier == 0)
    {
      QualitySettings.shadows = ShadowQuality.Disable;
      QualitySettings.shadowResolution = ShadowResolution.Low;
      QualitySettings.shadowDistance = 10f;
      QualitySettings.shadowCascades = 1;
      QualitySettings.pixelLightCount = 0;
      QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
      QualitySettings.antiAliasing = 0;
      QualitySettings.masterTextureLimit = 2;
      QualitySettings.lodBias = 0.5f;
      QualitySettings.particleRaycastBudget = 64;
      Application.targetFrameRate = 30;
    }
    else if (tier == 1)
    {
      QualitySettings.shadows = ShadowQuality.AllShadows;
      QualitySettings.shadowResolution = ShadowResolution.Medium;
      QualitySettings.shadowDistance = 40f;
      QualitySettings.shadowCascades = 2;
      QualitySettings.pixelLightCount = 1;
      QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
      QualitySettings.antiAliasing = 0;
      QualitySettings.masterTextureLimit = 1;
      QualitySettings.lodBias = 1f;
      QualitySettings.particleRaycastBudget = 256;
      Application.targetFrameRate = 60;
    }
    else
    {
      QualitySettings.shadows = ShadowQuality.AllShadows;
      QualitySettings.shadowResolution = ShadowResolution.High;
      QualitySettings.shadowDistance = 80f;
      QualitySettings.shadowCascades = 4;
      QualitySettings.pixelLightCount = 2;
      QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
      QualitySettings.antiAliasing = 2;
      QualitySettings.masterTextureLimit = 0;
      QualitySettings.lodBias = 1.5f;
      QualitySettings.particleRaycastBudget = 1024;
      Application.targetFrameRate = 60;
    }
  }
}