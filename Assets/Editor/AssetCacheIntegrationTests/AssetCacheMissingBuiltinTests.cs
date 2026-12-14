using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Regression tests for the Android LOADING-screen hang: a failed builtin
// asset load used to throw before flushing AssetCache waiters, so the
// download count never dropped and the loading screen waited forever; a
// throwing load action used to kill LoadingScreenSequence silently.
public class AssetCacheMissingBuiltinTests
{
  static readonly Type AssetCacheType = Type.GetType("AssetCache, Assembly-CSharp", true);
  static readonly Type ProcessAssetType = AssetCacheType.GetNestedType("ProcessAsset", BindingFlags.Public);
  static readonly MethodInfo GetMethod = AssetCacheType.GetMethod(
    "Get", new[] { typeof(string), ProcessAssetType });
  static readonly MethodInfo GetNumActiveDownloadsMethod =
    AssetCacheType.GetMethod("GetNumActiveDownloads");

  [UnityTest]
  public IEnumerator MissingBuiltinAssetStillFlushesWaiters()
  {
    GameObject dependencies = null;
    GameObject cacheObject = null;
    try
    {
      Component cache = CreateTestCache(out cacheObject, out dependencies);
      LogAssert.Expect(LogType.Error,
        new System.Text.RegularExpressions.Regex("Failed to load builtin asset resource"));
      var result = new List<object>();
      object callback = CreateCallback(result);
      GetMethod.Invoke(cache, new object[] { "builtin:BuiltinAssets/DoesNotExistXYZ", callback });

      for (int frame = 0; frame < 120 && result.Count == 0; frame++)
      {
        yield return null;
      }

      Assert.AreEqual(1, result.Count,
        "Missing builtin asset must still invoke the callback (placeholder), not hang.");
      Assert.AreEqual(0, (int)GetNumActiveDownloadsMethod.Invoke(cache, null),
        "Download count must drop after a failed builtin load.");
    }
    finally
    {
      if (cacheObject != null) UnityEngine.Object.DestroyImmediate(cacheObject);
      if (dependencies != null) UnityEngine.Object.DestroyImmediate(dependencies);
    }
  }

  [UnityTest]
  public IEnumerator ThrowingLoadSurfacesErrorInsteadOfHanging()
  {
    GameObject instance = null;
    try
    {
      Type loadingScreenType = Type.GetType("LoadingScreen, Assembly-CSharp", true);

      GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
        "Assets/Prefabs/LoadingScreen.prefab");
      Assert.IsNotNull(prefab, "LoadingScreen prefab not found");
      instance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab);
      Assert.IsNotNull(instance);

      Component loadingScreen = instance.GetComponent(loadingScreenType);
      Assert.IsNotNull(loadingScreen, "LoadingScreen prefab has no LoadingScreen component");

      // Locate serialized widgets by the same fields LoadingScreen uses.
      TMP_Text statusText = null;
      Button cancelButton = null;
      foreach (FieldInfo field in loadingScreenType.GetFields(BindingFlags.Instance | BindingFlags.NonPublic))
      {
        object value = field.GetValue(loadingScreen);
        if (value is TMP_Text) statusText = (TMP_Text)value;
        if (value is Button) cancelButton = (Button)value;
      }
      Assert.IsNotNull(statusText, "statusText field not wired on prefab instance");
      Assert.IsNotNull(cancelButton, "cancelButton field not wired on prefab instance");

      instance.SetActive(true);

      LogAssert.Expect(LogType.Error,
        new System.Text.RegularExpressions.Regex("Failed to load:"));
      // Step the real LoadingScreenSequence manually: EditMode tests do not
      // tick MonoBehaviour coroutines on their own.
      MethodInfo sequenceMethod = loadingScreenType.GetMethod(
        "LoadingScreenSequence", BindingFlags.Instance | BindingFlags.NonPublic);
      Assert.IsNotNull(sequenceMethod);
      IEnumerator sequence = (IEnumerator)sequenceMethod.Invoke(loadingScreen, new object[] {
        (System.Action)(() => { throw new InvalidOperationException("boom-test"); })
      });
      while (sequence.MoveNext())
      {
      }

      Assert.IsTrue(statusText.text.Contains("boom-test"),
        $"Throwing load must show its error on the loading screen, got: '{statusText.text}'");
      Assert.IsTrue(cancelButton.gameObject.activeSelf,
        "Throwing load must offer an OK/dismiss button instead of hanging forever.");
      yield return null;
    }
    finally
    {
      if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
    }
  }

  static Component CreateTestCache(out GameObject cacheObject, out GameObject dependencies)
  {
    Type builtinPrefabLibraryType = Type.GetType("BuiltinPrefabLibrary, Assembly-CSharp", true);
    Type workshopAssetSourceType = Type.GetType("WorkshopAssetSource, Assembly-CSharp", true);

    dependencies = new GameObject("AssetCache test dependencies");
    dependencies.SetActive(false);
    Component builtinPrefabLibrary = dependencies.AddComponent(builtinPrefabLibraryType);
    Component workshopAssetSource = dependencies.AddComponent(workshopAssetSourceType);

    cacheObject = new GameObject("AssetCache test");
    cacheObject.SetActive(false);
    Component cache = cacheObject.AddComponent(AssetCacheType);
    SetField(cache, "builtinPrefabLibrary", builtinPrefabLibrary);
    SetField(cache, "steamWorkshop", workshopAssetSource);
    cacheObject.SetActive(true);
    return cache;
  }

  static void SetField(object target, string fieldName, object value)
  {
    FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
    Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}");
    field.SetValue(target, value);
  }

  static Delegate CreateCallback(List<object> results)
  {
    Type entryType = ProcessAssetType.GetMethod("Invoke").GetParameters()[0].ParameterType;
    ParameterExpression entry = Expression.Parameter(entryType, "entry");
    MethodInfo add = typeof(List<object>).GetMethod("Add");
    Expression body = Expression.Call(Expression.Constant(results), add, Expression.Convert(entry, typeof(object)));
    return Expression.Lambda(ProcessAssetType, body, entry).Compile();
  }
}
