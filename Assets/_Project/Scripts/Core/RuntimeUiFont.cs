using TMPro;
using UnityEngine;

namespace GameTrial.Core
{
    /// <summary>
    /// Resolves a usable TMP font even before TMP Essential Resources are imported.
    /// </summary>
    public static class RuntimeUiFont
    {
        static TMP_FontAsset _cached;

        public static TMP_FontAsset Get()
        {
            if (_cached != null)
            {
                return _cached;
            }

            TMP_FontAsset settingsFont = null;
            try
            {
                if (TMP_Settings.instance != null)
                {
                    settingsFont = TMP_Settings.defaultFontAsset;
                }
            }
            catch (System.Exception)
            {
                settingsFont = null;
            }

            if (settingsFont != null)
            {
                _cached = settingsFont;
                return _cached;
            }

            Font builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (builtin == null)
            {
                builtin = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }

            if (builtin != null)
            {
                _cached = TMP_FontAsset.CreateFontAsset(builtin);
            }

            return _cached;
        }

        public static void Apply(TMP_Text text)
        {
            if (text == null)
            {
                return;
            }

            TMP_FontAsset font = Get();
            if (font != null)
            {
                text.font = font;
            }
        }
    }
}
