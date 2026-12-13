using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

public static class Localization
{
  public const string EnglishLocale = "en-US";
  public const string BritishEnglishLocale = "en-GB";
  public const string PortugueseLocale = "pt-BR";
  public const string EuropeanPortugueseLocale = "pt-PT";
  public const string SpanishLocale = "es-ES";
  public const string GermanLocale = "de-DE";
  public const string ItalianLocale = "it-IT";
  public const string FrenchLocale = "fr-FR";
  public const string SimplifiedChineseLocale = "zh-CN";
  public const string JapaneseLocale = "ja-JP";
  public const string KoreanLocale = "ko-KR";
  public const string PolishLocale = "pl-PL";
  public const string RussianLocale = "ru-RU";
  public const string TurkishLocale = "tr-TR";
  public const string DutchLocale = "nl-NL";

  const string LocalePreference = "GameBuilder.Locale";

  static bool initialized;
  static string currentLocale;
  static Dictionary<string, string> english;
  static Dictionary<string, string> britishEnglish;
  static Dictionary<string, string> portuguese;
  static Dictionary<string, string> europeanPortuguese;
  static Dictionary<string, string> spanish;
  static Dictionary<string, string> german;
  static Dictionary<string, string> italian;
  static Dictionary<string, string> french;
  static Dictionary<string, string> simplifiedChinese;
  static Dictionary<string, string> japanese;
  static Dictionary<string, string> korean;
  static Dictionary<string, string> polish;
  static Dictionary<string, string> russian;
  static Dictionary<string, string> turkish;
  static Dictionary<string, string> dutch;
  static Dictionary<string, string> englishKeys;

  public static event Action Changed;

  public static string CurrentLocale
  {
    get
    {
      Initialize();
      return currentLocale;
    }
  }

  public static void SetLocale(string locale)
  {
    if (!IsSupported(locale))
    {
      throw new ArgumentException("Unsupported locale: " + locale, nameof(locale));
    }

    Initialize();
    bool changed = currentLocale != locale;
    currentLocale = locale;
    PlayerPrefs.SetString(LocalePreference, locale);
    PlayerPrefs.Save();
    if (changed)
    {
      Changed?.Invoke();
    }
  }

  public static string Get(string key)
  {
    if (key == null) throw new ArgumentNullException(nameof(key));
    Initialize();
    return Lookup(key);
  }

  public static bool IsKnownText(string englishText)
  {
    Initialize();
    return englishText != null
      && englishKeys.TryGetValue(englishText, out string key)
      && key != null;
  }

  public static string Text(string englishText)
  {
    Initialize();
    if (englishText == null)
    {
      return englishText;
    }

    if (currentLocale == EnglishLocale)
    {
      return englishText;
    }

    // A duplicated English label has no unambiguous contextual key.
    if (englishKeys.TryGetValue(englishText, out string key) && key != null)
    {
      return Lookup(key);
    }
    return englishText;
  }

  static string Lookup(string key)
  {
    Dictionary<string, string> catalog = currentLocale == BritishEnglishLocale
      ? britishEnglish
      : currentLocale == PortugueseLocale
        ? portuguese
        : currentLocale == EuropeanPortugueseLocale
          ? europeanPortuguese
          : currentLocale == SpanishLocale
            ? spanish
            : currentLocale == GermanLocale ? german
              : currentLocale == ItalianLocale ? italian
                : currentLocale == FrenchLocale ? french
                  : currentLocale == SimplifiedChineseLocale ? simplifiedChinese
                    : currentLocale == JapaneseLocale ? japanese
                    : currentLocale == KoreanLocale ? korean
                      : currentLocale == PolishLocale ? polish
                        : currentLocale == RussianLocale ? russian
                          : currentLocale == TurkishLocale ? turkish
                            : currentLocale == DutchLocale ? dutch : english;
    return catalog.TryGetValue(key, out string translated) ? translated : key;

  }
  static bool IsSupported(string locale)
  {
    return locale == EnglishLocale || locale == BritishEnglishLocale
      || locale == PortugueseLocale || locale == EuropeanPortugueseLocale
      || locale == SpanishLocale || locale == GermanLocale || locale == ItalianLocale
      || locale == FrenchLocale || locale == SimplifiedChineseLocale
      || locale == JapaneseLocale || locale == KoreanLocale
      || locale == PolishLocale || locale == RussianLocale
      || locale == TurkishLocale || locale == DutchLocale;

  }
  static void Initialize()
  {
    if (initialized) return;

    var loadedEnglish = LoadCatalog(EnglishLocale, out string englishError);
    var loadedBritishEnglish = LoadCatalog(BritishEnglishLocale, out string britishEnglishError);
    var loadedPortuguese = LoadCatalog(PortugueseLocale, out string portugueseError);
    var loadedEuropeanPortuguese = LoadCatalog(EuropeanPortugueseLocale, out string europeanPortugueseError);
    var loadedSpanish = LoadCatalog(SpanishLocale, out string spanishError);
    var loadedGerman = LoadCatalog(GermanLocale, out string germanError);
    var loadedItalian = LoadCatalog(ItalianLocale, out string italianError);
    var loadedFrench = LoadCatalog(FrenchLocale, out string frenchError);
    var loadedSimplifiedChinese = LoadCatalog(SimplifiedChineseLocale, out string simplifiedChineseError);
    var loadedJapanese = LoadCatalog(JapaneseLocale, out string japaneseError);
    var loadedKorean = LoadCatalog(KoreanLocale, out string koreanError);
    var loadedPolish = LoadCatalog(PolishLocale, out string polishError);
    var loadedRussian = LoadCatalog(RussianLocale, out string russianError);
    var loadedTurkish = LoadCatalog(TurkishLocale, out string turkishError);
    var loadedDutch = LoadCatalog(DutchLocale, out string dutchError);
    var reverse = new Dictionary<string, string>(loadedEnglish.Count, StringComparer.Ordinal);
    foreach (var entry in loadedEnglish)
    {
      if (reverse.ContainsKey(entry.Value))
      {
        reverse[entry.Value] = null;
      }
      else
      {
        reverse.Add(entry.Value, entry.Key);
      }
    }

    string savedLocale = PlayerPrefs.GetString(LocalePreference, "");
    currentLocale = IsSupported(savedLocale)
      ? savedLocale
      : Application.systemLanguage == SystemLanguage.Portuguese ? PortugueseLocale : EnglishLocale;
    english = loadedEnglish;
    britishEnglish = loadedBritishEnglish;
    portuguese = loadedPortuguese;
    europeanPortuguese = loadedEuropeanPortuguese;
    spanish = loadedSpanish;
    german = loadedGerman;
    italian = loadedItalian;
    french = loadedFrench;
    simplifiedChinese = loadedSimplifiedChinese;
    japanese = loadedJapanese;
    korean = loadedKorean;
    polish = loadedPolish;
    russian = loadedRussian;
    turkish = loadedTurkish;
    dutch = loadedDutch;
    englishKeys = reverse;
    initialized = true;

    // Publish all state before diagnostics: log handlers may call back into this API.
    // Initial selection is not a change event, so pre-scene subscribers remain intact.
    if (englishError != null) Debug.LogError(englishError);
    if (britishEnglishError != null) Debug.LogWarning(britishEnglishError);
    if (portugueseError != null) Debug.LogWarning(portugueseError);
    if (europeanPortugueseError != null) Debug.LogWarning(europeanPortugueseError);
    if (spanishError != null) Debug.LogWarning(spanishError);
    if (germanError != null) Debug.LogWarning(germanError);
    if (italianError != null) Debug.LogWarning(italianError);
    if (frenchError != null) Debug.LogWarning(frenchError);
    if (simplifiedChineseError != null) Debug.LogWarning(simplifiedChineseError);
    if (japaneseError != null) Debug.LogWarning(japaneseError);
    if (koreanError != null) Debug.LogWarning(koreanError);
    if (polishError != null) Debug.LogWarning(polishError);
    if (russianError != null) Debug.LogWarning(russianError);
    if (turkishError != null) Debug.LogWarning(turkishError);
    if (dutchError != null) Debug.LogWarning(dutchError);

  }
  static Dictionary<string, string> LoadCatalog(string locale, out string error)
  {
    string path = "Translations/" + locale;
    var asset = Resources.Load<TextAsset>(path);
    error = null;
    if (asset == null)
    {
      error = "Localization catalog is missing: Resources/" + path + ".json";
      return new Dictionary<string, string>(StringComparer.Ordinal);
    }

    try
    {
      var catalog = new Dictionary<string, string>(StringComparer.Ordinal);
      using (var source = new StringReader(asset.text))
      using (var reader = new JsonTextReader(source) { DateParseHandling = DateParseHandling.None })
      {
        if (!reader.Read() || reader.TokenType != JsonToken.StartObject)
        {
          throw new JsonReaderException("Expected an object of string values.");
        }
        while (reader.Read() && reader.TokenType != JsonToken.EndObject)
        {
          if (reader.TokenType != JsonToken.PropertyName)
          {
            throw new JsonReaderException("Expected a catalog key.");
          }
          string key = (string)reader.Value;
          if (!reader.Read() || reader.TokenType != JsonToken.String)
          {
            throw new JsonReaderException("Catalog value must be a string: " + key);
          }
          if (catalog.ContainsKey(key))
          {
            throw new JsonReaderException("Duplicate catalog key: " + key);
          }
          catalog.Add(key, (string)reader.Value);
        }
        if (reader.TokenType != JsonToken.EndObject || reader.Read())
        {
          throw new JsonReaderException("Expected exactly one complete catalog object.");
        }
      }
      if (locale == EnglishLocale && catalog.Count == 0)
      {
        throw new JsonReaderException("The required English catalog is empty.");
      }
      return catalog;
    }
    catch (JsonException exception)
    {
      error = "Invalid localization catalog Resources/" + path + ".json: " + exception.Message;
      return new Dictionary<string, string>(StringComparer.Ordinal);
    }
  }

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
  static void Reset()
  {
    initialized = false;
    currentLocale = null;
    english = null;
    britishEnglish = null;
    portuguese = null;
    europeanPortuguese = null;
    spanish = null;
    german = null;
    italian = null;
    french = null;
    simplifiedChinese = null;
    japanese = null;
    korean = null;
    polish = null;
    russian = null;
    turkish = null;
    dutch = null;
    englishKeys = null;
    Changed = null;
  }
}
