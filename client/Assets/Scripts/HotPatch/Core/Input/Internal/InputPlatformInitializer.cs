using UnityEngine;

namespace Game.Core.Internal
{
    internal readonly struct PlatformInputDefaults
    {
        public ControlSchemeId DefaultScheme { get; }
        public bool ShowMobileHud { get; }
        public GamepadBrand GamepadBrand { get; }

        public PlatformInputDefaults(ControlSchemeId defaultScheme, bool showMobileHud, GamepadBrand gamepadBrand = GamepadBrand.Unknown)
        {
            DefaultScheme = defaultScheme;
            ShowMobileHud = showMobileHud;
            GamepadBrand = gamepadBrand;
        }
    }

    internal static class InputPlatformInitializer
    {
        public static PlatformInputDefaults GetDefaults()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.Android:
                case RuntimePlatform.IPhonePlayer:
                    return new PlatformInputDefaults(ControlSchemeId.Touch, true);

                case RuntimePlatform.PS4:
                case RuntimePlatform.PS5:
                    return new PlatformInputDefaults(ControlSchemeId.Gamepad, false, GamepadBrand.PlayStation);

                default:
                    return new PlatformInputDefaults(ControlSchemeId.KeyboardMouse, false);
            }
        }
    }
}
