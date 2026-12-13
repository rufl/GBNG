using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class LanguageSelector : MonoBehaviour
{
  static readonly List<WeakReference<LanguageSelector>> instances = new List<WeakReference<LanguageSelector>>();

  Button button;
  TMP_Text tmpLabel;
  Text legacyLabel;
  bool listening;

  public Button Button => button;

  // The caller supplies the owning UI container. A LayoutGroup positions this
  // button normally; for a free-layout container call PlaceAt after Install.
  public static LanguageSelector Install(Transform parent, Button styleSource)
  {
    if (parent == null) throw new ArgumentNullException(nameof(parent));
    if (styleSource == null) throw new ArgumentNullException(nameof(styleSource));
    for (int i = 0; i < parent.childCount; i++)
    {
      var existing = parent.GetChild(i).GetComponent<LanguageSelector>();
      if (existing != null)
      {
        existing.RefreshLabel();
        return existing;
      }
    }

    var root = new GameObject("LanguageSelector", typeof(RectTransform));
    root.SetActive(false);
    root.layer = parent.gameObject.layer;
    var rect = (RectTransform)root.transform;
    rect.SetParent(parent, false);
    CopyRect((RectTransform)styleSource.transform, rect);

    var selector = root.AddComponent<LanguageSelector>();
    Graphic targetGraphic = null;
    CopyVisuals((RectTransform)styleSource.transform, rect, styleSource.targetGraphic, selector, ref targetGraphic);
    selector.button = root.AddComponent<Button>();
    selector.button.transition = styleSource.transition == Selectable.Transition.Animation
      ? Selectable.Transition.ColorTint : styleSource.transition;
    selector.button.colors = styleSource.colors;
    selector.button.spriteState = styleSource.spriteState;
    selector.button.interactable = true;
    selector.button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
    selector.button.onClick.AddListener(selector.CycleLanguage);

    if (selector.tmpLabel == null && selector.legacyLabel == null)
    {
      var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
      labelObject.layer = root.layer;
      var labelRect = (RectTransform)labelObject.transform;
      labelRect.SetParent(rect, false);
      labelRect.anchorMin = Vector2.zero;
      labelRect.anchorMax = Vector2.one;
      labelRect.offsetMin = new Vector2(8, 4);
      labelRect.offsetMax = new Vector2(-8, -4);
      var label = labelObject.GetComponent<TextMeshProUGUI>();
      label.font = TMP_Settings.defaultFontAsset;
      label.fontSize = 24;
      label.color = Color.white;
      label.alignment = TextAlignmentOptions.Center;
      selector.tmpLabel = label;
    }

    if (selector.tmpLabel != null)
    {
      selector.tmpLabel.gameObject.SetActive(true);
      selector.tmpLabel.enableAutoSizing = true;
      selector.tmpLabel.fontSizeMin = Mathf.Min(12, selector.tmpLabel.fontSize);
      selector.tmpLabel.fontSizeMax = Mathf.Max(selector.tmpLabel.fontSize, selector.tmpLabel.fontSizeMin);
      selector.tmpLabel.textWrappingMode = TextWrappingModes.NoWrap;
      selector.tmpLabel.overflowMode = TextOverflowModes.Ellipsis;
      selector.tmpLabel.raycastTarget = false;
    }
    else
    {
      selector.legacyLabel.gameObject.SetActive(true);
      selector.legacyLabel.resizeTextForBestFit = true;
      selector.legacyLabel.resizeTextMinSize = Mathf.Min(12, selector.legacyLabel.fontSize);
      selector.legacyLabel.resizeTextMaxSize = Mathf.Max(selector.legacyLabel.fontSize, selector.legacyLabel.resizeTextMinSize);
      selector.legacyLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
      selector.legacyLabel.verticalOverflow = VerticalWrapMode.Truncate;
      selector.legacyLabel.raycastTarget = false;
    }

    Graphic labelGraphic = selector.tmpLabel != null ? (Graphic)selector.tmpLabel : selector.legacyLabel;
    for (Transform ancestor = labelGraphic.transform; ancestor != rect; ancestor = ancestor.parent)
      ancestor.gameObject.SetActive(true);
    selector.button.targetGraphic = targetGraphic != null ? targetGraphic : labelGraphic;
    selector.button.targetGraphic.raycastTarget = true;

    var layout = root.AddComponent<LayoutElement>();
    var sourceRect = (RectTransform)styleSource.transform;
    float height = LayoutUtility.GetPreferredHeight(sourceRect);
    if (height <= 0) height = sourceRect.rect.height;
    float width = LayoutUtility.GetPreferredWidth(sourceRect);
    if (width <= 0) width = sourceRect.rect.width;
    layout.minWidth = 0;
    layout.preferredWidth = width;
    layout.minHeight = height;
    layout.preferredHeight = height;
    layout.flexibleWidth = 0;
    layout.flexibleHeight = 0;

    selector.RefreshLabel();
    root.SetActive(true);
    return selector;
  }

  // Coordinates are in the supplied parent's existing canvas space, not screen
  // pixels. Explicit placement opts this button out of a parent LayoutGroup.
  public void PlaceAt(Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 sizeDelta)
  {
    var layout = GetComponent<LayoutElement>();
    if (layout != null) layout.ignoreLayout = true;
    var rect = (RectTransform)transform;
    rect.anchorMin = anchorMin;
    rect.anchorMax = anchorMax;
    rect.pivot = pivot;
    rect.sizeDelta = sizeDelta;
    rect.anchoredPosition = anchoredPosition;
    rect.localRotation = Quaternion.identity;
    rect.localScale = Vector3.one;
  }

  static void CopyRect(RectTransform source, RectTransform destination)
  {
    destination.anchorMin = source.anchorMin;
    destination.anchorMax = source.anchorMax;
    destination.pivot = source.pivot;
    destination.sizeDelta = source.sizeDelta;
    destination.anchoredPosition3D = source.anchoredPosition3D;
    destination.localRotation = source.localRotation;
    destination.localScale = source.localScale;
  }

  // Copy only visual UI data into fresh objects. Instantiating the source could
  // execute app scripts or retain persistent click handlers before removal.
  static void CopyVisuals(RectTransform source, RectTransform destination, Graphic sourceTarget, LanguageSelector selector, ref Graphic targetGraphic)
  {
    var sourceImage = source.GetComponent<Image>();
    if (sourceImage != null)
    {
      var image = destination.gameObject.AddComponent<Image>();
      image.sprite = sourceImage.sprite;
      image.overrideSprite = sourceImage.overrideSprite;
      image.type = sourceImage.type;
      image.preserveAspect = sourceImage.preserveAspect;
      image.fillCenter = sourceImage.fillCenter;
      image.fillMethod = sourceImage.fillMethod;
      image.fillAmount = sourceImage.fillAmount;
      image.fillClockwise = sourceImage.fillClockwise;
      image.fillOrigin = sourceImage.fillOrigin;
      image.pixelsPerUnitMultiplier = sourceImage.pixelsPerUnitMultiplier;
      CopyGraphic(sourceImage, image);
      if (sourceImage == sourceTarget) targetGraphic = image;
    }
    var sourceRawImage = source.GetComponent<RawImage>();
    if (sourceRawImage != null)
    {
      var image = destination.gameObject.AddComponent<RawImage>();
      image.texture = sourceRawImage.texture;
      image.uvRect = sourceRawImage.uvRect;
      CopyGraphic(sourceRawImage, image);
      if (sourceRawImage == sourceTarget) targetGraphic = image;
    }
    var sourceTmp = source.GetComponent<TextMeshProUGUI>();
    if (sourceTmp != null)
    {
      var label = destination.gameObject.AddComponent<TextMeshProUGUI>();
      label.text = "";
      label.font = sourceTmp.font;
      label.fontSharedMaterial = sourceTmp.fontSharedMaterial;
      label.fontSize = sourceTmp.fontSize;
      label.fontStyle = sourceTmp.fontStyle;
      label.fontWeight = sourceTmp.fontWeight;
      label.alignment = sourceTmp.alignment;
      label.margin = sourceTmp.margin;
      label.characterSpacing = sourceTmp.characterSpacing;
      label.wordSpacing = sourceTmp.wordSpacing;
      label.lineSpacing = sourceTmp.lineSpacing;
      label.paragraphSpacing = sourceTmp.paragraphSpacing;
      label.richText = sourceTmp.richText;
      label.color = sourceTmp.color;
      label.maskable = sourceTmp.maskable;
      label.raycastTarget = sourceTmp.raycastTarget;
      if (selector.tmpLabel == null && selector.legacyLabel == null) selector.tmpLabel = label;
      if (sourceTmp == sourceTarget) targetGraphic = label;
    }
    var sourceText = source.GetComponent<Text>();
    if (sourceText != null)
    {
      var label = destination.gameObject.AddComponent<Text>();
      label.text = "";
      label.font = sourceText.font;
      label.fontSize = sourceText.fontSize;
      label.fontStyle = sourceText.fontStyle;
      label.alignment = sourceText.alignment;
      label.lineSpacing = sourceText.lineSpacing;
      label.supportRichText = sourceText.supportRichText;
      CopyGraphic(sourceText, label);
      if (selector.tmpLabel == null && selector.legacyLabel == null) selector.legacyLabel = label;
      if (sourceText == sourceTarget) targetGraphic = label;
    }
    for (int i = 0; i < source.childCount; i++)
    {
      var child = source.GetChild(i) as RectTransform;
      if (child == null || child.GetComponent<Selectable>() != null) continue;
      var clone = new GameObject(child.name, typeof(RectTransform));
      clone.layer = destination.gameObject.layer;
      var cloneRect = (RectTransform)clone.transform;
      cloneRect.SetParent(destination, false);
      CopyRect(child, cloneRect);
      CopyVisuals(child, cloneRect, sourceTarget, selector, ref targetGraphic);
      clone.SetActive(child.gameObject.activeSelf);
    }
  }

  static void CopyGraphic(Graphic source, Graphic destination)
  {
    destination.color = source.color;
    destination.material = source.material;
    destination.raycastTarget = source.raycastTarget;
    if (source is MaskableGraphic sourceMask && destination is MaskableGraphic destinationMask)
      destinationMask.maskable = sourceMask.maskable;
  }

  void CycleLanguage()
  {
    string[] locales =
    {
      Localization.EnglishLocale,
      Localization.BritishEnglishLocale,
      Localization.SpanishLocale,
      Localization.EuropeanPortugueseLocale,
      Localization.PortugueseLocale,
      Localization.GermanLocale,
      Localization.ItalianLocale,
      Localization.FrenchLocale,
      Localization.SimplifiedChineseLocale,
      Localization.JapaneseLocale,
      Localization.KoreanLocale,
      Localization.PolishLocale,
      Localization.RussianLocale,
      Localization.TurkishLocale,
      Localization.DutchLocale
    };
    int current = Array.IndexOf(locales, Localization.CurrentLocale);
    Localization.SetLocale(locales[(current + 1 + locales.Length) % locales.Length]);
  }

  void RefreshLabel()
  {
    string language = Localization.CurrentLocale == Localization.BritishEnglishLocale ? "English (UK)"
      : Localization.CurrentLocale == Localization.SpanishLocale ? "Español"
      : Localization.CurrentLocale == Localization.EuropeanPortugueseLocale ? "Português (Portugal)"
      : Localization.CurrentLocale == Localization.PortugueseLocale ? "Português (Brasil)"
      : Localization.CurrentLocale == Localization.GermanLocale ? "Deutsch"
      : Localization.CurrentLocale == Localization.ItalianLocale ? "Italiano"
      : Localization.CurrentLocale == Localization.FrenchLocale ? "Français"
      : Localization.CurrentLocale == Localization.SimplifiedChineseLocale ? "简体中文"
      : Localization.CurrentLocale == Localization.JapaneseLocale ? "日本語"
      : Localization.CurrentLocale == Localization.KoreanLocale ? "한국어"
      : Localization.CurrentLocale == Localization.PolishLocale ? "Polski"
      : Localization.CurrentLocale == Localization.RussianLocale ? "Русский"
      : Localization.CurrentLocale == Localization.TurkishLocale ? "Türkçe"
      : Localization.CurrentLocale == Localization.DutchLocale ? "Nederlands"
      : "English";
    string label = Localization.Get("language_selector_label").Replace("{language}", language);
    if (tmpLabel != null) tmpLabel.text = label;
    if (legacyLabel != null) legacyLabel.text = label;
  }

  void Awake()
  {
    instances.Add(new WeakReference<LanguageSelector>(this));
  }

  void OnEnable()
  {
    RefreshLabel();
    if (listening) return;
    Localization.Changed += RefreshLabel;
    listening = true;
  }

  void OnDisable()
  {
    StopListening();
  }

  void StopListening()
  {
    if (!listening) return;
    Localization.Changed -= RefreshLabel;
    listening = false;
  }

  void OnDestroy()
  {
    StopListening();
    if (button != null) button.onClick.RemoveListener(CycleLanguage);
  }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void Reconnect()
  {
    // Keep active selectors connected when both domain and scene reload are off.
    for (int i = instances.Count - 1; i >= 0; i--)
    {
      if (!instances[i].TryGetTarget(out var selector) || selector == null)
      {
        instances.RemoveAt(i);
        continue;
      }
      selector.StopListening();
      if (selector.isActiveAndEnabled) selector.OnEnable();
    }
  }
}
