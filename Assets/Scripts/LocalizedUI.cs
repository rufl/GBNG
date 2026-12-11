using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bind only application-owned UI roots, never project or world content.
[DisallowMultipleComponent]
public sealed class LocalizedUI : MonoBehaviour
{
  static readonly List<WeakReference<LocalizedUI>> roots = new List<WeakReference<LocalizedUI>>();
  static bool subscribed;

  readonly Dictionary<Graphic, LabelBinding> labels = new Dictionary<Graphic, LabelBinding>();
  readonly Dictionary<TMP_Dropdown, TmpDropdownBinding> tmpDropdowns = new Dictionary<TMP_Dropdown, TmpDropdownBinding>();
  readonly Dictionary<Dropdown, DropdownBinding> dropdowns = new Dictionary<Dropdown, DropdownBinding>();

  sealed class LabelBinding
  {
    public Graphic target;
    public string source;
    public string last;
    public string key;
    public bool stale;

    public void Apply()
    {
      if (stale || target == null) return;
      if (!CanBindLabel(target)) { stale = true; return; }
      string current = target is TMP_Text tmp ? tmp.text : ((Text)target).text;
      if (current != source && current != last) { stale = true; return; }
      string translated = key == null ? Localization.Text(source) : Localization.Get(key);
      if (current != translated)
      {
        if (target is TMP_Text text) text.text = translated;
        else ((Text)target).text = translated;
      }
      last = translated;
    }
  }

  sealed class OptionBinding<T> where T : class
  {
    public T option;
    public int index;
    public string source;
    public string last;
    public bool stale;

    public bool Translate(T currentOption, string current, out string translated)
    {
      translated = current;
      if (stale) return false;
      if (!ReferenceEquals(option, currentOption) || (current != source && current != last))
      {
        stale = true;
        return false;
      }
      translated = Localization.Text(source);
      last = translated;
      return current != translated;
    }
  }

  sealed class TmpDropdownBinding
  {
    public TMP_Dropdown target;
    public readonly List<OptionBinding<TMP_Dropdown.OptionData>> options = new List<OptionBinding<TMP_Dropdown.OptionData>>();

    public void Apply()
    {
      if (target == null) return;
      bool changed = false;
      string caption = target.value >= 0 && target.value < target.options.Count ? target.options[target.value]?.text ?? "" : "";
      bool refreshCaption = target.captionText == null || target.captionText.text == caption;
      foreach (var binding in options)
      {
        if (binding.index >= target.options.Count) { binding.stale = true; continue; }
        var option = target.options[binding.index];
        if (binding.Translate(option, option == null ? null : option.text, out string value))
        {
          option.text = value;
          changed = true;
        }
      }
      if (changed)
      {
        target.Hide();
        if (refreshCaption) target.RefreshShownValue();
      }
    }
  }

  sealed class DropdownBinding
  {
    public Dropdown target;
    public readonly List<OptionBinding<Dropdown.OptionData>> options = new List<OptionBinding<Dropdown.OptionData>>();

    public void Apply()
    {
      if (target == null) return;
      bool changed = false;
      string caption = target.value >= 0 && target.value < target.options.Count ? target.options[target.value]?.text ?? "" : "";
      bool refreshCaption = target.captionText == null || target.captionText.text == caption;
      foreach (var binding in options)
      {
        if (binding.index >= target.options.Count) { binding.stale = true; continue; }
        var option = target.options[binding.index];
        if (binding.Translate(option, option == null ? null : option.text, out string value))
        {
          option.text = value;
          changed = true;
        }
      }
      if (changed)
      {
        target.Hide();
        if (refreshCaption) target.RefreshShownValue();
      }
    }
  }

  public static void Bind(GameObject root)
  {
    if (root == null) return;
    var binding = root.GetComponent<LocalizedUI>();
    if (binding == null) binding = root.AddComponent<LocalizedUI>();
    binding.Register();
    binding.Capture();
    binding.Apply();
  }

  // Explicit contextual keys may replace an existing automatic binding.
  public static void SetKey(TMP_Text text, string key)
  {
    if (text == null) return;
    if (string.IsNullOrEmpty(key)) throw new ArgumentException("A localization key is required.", nameof(key));
    if (!CanBindLabel(text)) return;
    var owner = FindOwner(text);
    if (owner == null)
    {
      owner = text.GetComponent<LocalizedUI>();
      if (owner == null) owner = text.gameObject.AddComponent<LocalizedUI>();
      owner.Register();
    }
    var binding = new LabelBinding { target = text, source = text.text, last = text.text, key = key };
    owner.labels[text] = binding;
    binding.Apply();
  }

  void Capture()
  {
    foreach (var text in GetComponentsInChildren<TextMeshProUGUI>(true)) CaptureLabel(text, text.text);
    foreach (var text in GetComponentsInChildren<Text>(true)) CaptureLabel(text, text.text);
    foreach (var dropdown in GetComponentsInChildren<TMP_Dropdown>(true))
    {
      if (HasDropdownOwner(dropdown)) continue;
      var binding = new TmpDropdownBinding { target = dropdown };
      for (int i = 0; i < dropdown.options.Count; i++)
      {
        var option = dropdown.options[i];
        if (option != null && Localization.IsKnownText(option.text))
          binding.options.Add(new OptionBinding<TMP_Dropdown.OptionData> { option = option, index = i, source = option.text, last = option.text });
      }
      tmpDropdowns.Add(dropdown, binding);
    }
    foreach (var dropdown in GetComponentsInChildren<Dropdown>(true))
    {
      if (HasDropdownOwner(dropdown)) continue;
      var binding = new DropdownBinding { target = dropdown };
      for (int i = 0; i < dropdown.options.Count; i++)
      {
        var option = dropdown.options[i];
        if (option != null && Localization.IsKnownText(option.text))
          binding.options.Add(new OptionBinding<Dropdown.OptionData> { option = option, index = i, source = option.text, last = option.text });
      }
      dropdowns.Add(dropdown, binding);
    }
  }

  void CaptureLabel(Graphic text, string source)
  {
    if (!CanBindLabel(text) || FindOwner(text) != null || !Localization.IsKnownText(source)) return;
    labels.Add(text, new LabelBinding { target = text, source = source, last = source });
  }

  static bool CanBindLabel(Graphic text)
  {
    for (Transform ancestor = text.transform; ancestor != null; ancestor = ancestor.parent)
    {
      if (ancestor.GetComponent<LanguageSelector>() != null) return false;
      var tmpInput = ancestor.GetComponent<TMP_InputField>();
      if (tmpInput != null && tmpInput.textComponent == text) return false;
      var input = ancestor.GetComponent<InputField>();
      if (input != null && input.textComponent == text) return false;
      // Captions and template labels are owned by their dropdown's option list.
      var tmpDropdown = ancestor.GetComponent<TMP_Dropdown>();
      if (tmpDropdown != null && (tmpDropdown.captionText == text || tmpDropdown.itemText == text)) return false;
      var dropdown = ancestor.GetComponent<Dropdown>();
      if (dropdown != null && (dropdown.captionText == text || dropdown.itemText == text)) return false;
    }
    return true;
  }

  static LocalizedUI FindOwner(Graphic target)
  {
    foreach (var reference in roots)
      if (reference.TryGetTarget(out var root) && root != null && root.labels.ContainsKey(target)) return root;
    return null;
  }

  static bool HasDropdownOwner(Component target)
  {
    foreach (var reference in roots)
    {
      if (!reference.TryGetTarget(out var root) || root == null) continue;
      if (target is TMP_Dropdown tmp && root.tmpDropdowns.ContainsKey(tmp)) return true;
      if (target is Dropdown dropdown && root.dropdowns.ContainsKey(dropdown)) return true;
    }
    return false;
  }

  void Apply()
  {
    foreach (var binding in labels.Values) binding.Apply();
    foreach (var binding in tmpDropdowns.Values) binding.Apply();
    foreach (var binding in dropdowns.Values) binding.Apply();
  }

  void Register()
  {
    bool found = false;
    for (int i = roots.Count - 1; i >= 0; i--)
    {
      if (!roots[i].TryGetTarget(out var root) || root == null) roots.RemoveAt(i);
      else if (root == this) found = true;
    }
    if (!found) roots.Add(new WeakReference<LocalizedUI>(this));
    if (!subscribed)
    {
      Localization.Changed += OnLocaleChanged;
      subscribed = true;
    }
  }

  // A weak registry lets never-activated roots receive updates without an event
  // retaining them: Unity does not promise OnDestroy for such objects.
  static void OnLocaleChanged()
  {
    for (int i = roots.Count - 1; i >= 0; i--)
    {
      if (!roots[i].TryGetTarget(out var root) || root == null) roots.RemoveAt(i);
      else root.Apply();
    }
    UnsubscribeIfEmpty();
  }

  static void UnsubscribeIfEmpty()
  {
    if (roots.Count != 0 || !subscribed) return;
    Localization.Changed -= OnLocaleChanged;
    subscribed = false;
  }

  void OnDestroy()
  {
    for (int i = roots.Count - 1; i >= 0; i--)
      if (!roots[i].TryGetTarget(out var root) || root == null || root == this) roots.RemoveAt(i);
    UnsubscribeIfEmpty();
  }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void Reset()
  {
    Localization.Changed -= OnLocaleChanged;
    subscribed = false;
  }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void Reconnect()
  {
    // Scene reload can also be disabled; retained roots keep their authored
    // sources and reconnect only after all subsystem resets have finished.
    OnLocaleChanged();
    if (roots.Count == 0) return;
    Localization.Changed -= OnLocaleChanged;
    Localization.Changed += OnLocaleChanged;
    subscribed = true;
  }
}
