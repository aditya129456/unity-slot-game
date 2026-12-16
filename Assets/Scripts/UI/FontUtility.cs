using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>
    /// Resolves Unity's built-in runtime font safely across Unity 2022 LTS (Arial.ttf)
    /// and Unity 6+ (LegacyRuntime.ttf) without requiring external TMP setup.
    /// </summary>
    public static class FontUtility
    {
        private static Font _cachedFont;

        public static Font GetDefaultFont()
        {
            if (_cachedFont != null)
            {
                return _cachedFont;
            }

            _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            if (_cachedFont == null)
            {
                _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }
            return _cachedFont;
        }
    }
}
