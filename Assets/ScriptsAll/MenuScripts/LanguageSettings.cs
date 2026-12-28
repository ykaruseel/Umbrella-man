
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

public class LanguageSettings : MonoBehaviour
{
    [SerializeField] private TMP_Text languageText;
    [SerializeField] private TMP_FontAsset latinFont;
    [SerializeField] private TMP_FontAsset cyrillicFont;

    private List<Locale> locales;
    private int currentIndex;

    private const string LanguageKey = "SelectedLanguage";

    private IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;

        locales = LocalizationSettings.AvailableLocales.Locales;

        string savedLanguage = PlayerPrefs.GetString(
            LanguageKey,
            LocalizationSettings.SelectedLocale.Identifier.Code
        );

        currentIndex = locales.FindIndex(
            locale => locale.Identifier.Code == savedLanguage
        );

        if (currentIndex < 0)
            currentIndex = 0;

        ApplyLanguage();
    }

    public void NextLanguage()
    {
        currentIndex = (currentIndex + 1) % locales.Count;
        ApplyLanguage();
    }

    public void PreviousLanguage()
    {
        currentIndex--;

        if (currentIndex < 0)
            currentIndex = locales.Count - 1;

        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        Locale selectedLocale = locales[currentIndex];

        LocalizationSettings.SelectedLocale = selectedLocale;

        string languageCode = selectedLocale.Identifier.Code;

        switch (languageCode)
        {
            case "en":
                languageText.text = "English";
                languageText.font = latinFont;
                break;

            case "pl":
                languageText.text = "Polski";
                languageText.font = latinFont;
                break;

            case "ru":
                languageText.text = "Русский";
                languageText.font = cyrillicFont;
                break;

            case "uk":
                languageText.text = "Українська";
                languageText.font = cyrillicFont;
                break;
        }

        PlayerPrefs.SetString(LanguageKey, languageCode);
        PlayerPrefs.Save();
    }
}
