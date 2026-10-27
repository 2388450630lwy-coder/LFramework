namespace Game.Core.Internal
{
    internal static class InputPromptResolver
    {
        private const string BrandPlayStation = "PS";
        private const string BrandXbox = "Xbox";
        private const string BrandSwitch = "Switch";
        private const string BrandGeneric = "Generic";

        public static string ResolveIconPath(InputActionId actionId, ControlSchemeId scheme, GamepadBrand brand)
        {
            string actionKey = actionId.ToString();

            if (scheme == ControlSchemeId.Touch)
                return $"{InputBindingNames.IconRoot}/Touch/{actionKey}";

            if (scheme == ControlSchemeId.Gamepad)
                return $"{InputBindingNames.IconRoot}/{ResolveBrandKey(brand)}/{actionKey}";

            return $"{InputBindingNames.IconRoot}/Keyboard/{actionKey}";
        }

        public static string ResolveDisplayText(InputActionId actionId, ControlSchemeId scheme, GamepadBrand brand)
        {
            if (scheme == ControlSchemeId.Gamepad && brand == GamepadBrand.PlayStation)
                return ResolvePlayStationDisplayText(actionId);

            if (scheme == ControlSchemeId.KeyboardMouse)
                return ResolveKeyboardDisplayText(actionId);

            return actionId.ToString();
        }

        private static string ResolveBrandKey(GamepadBrand brand)
        {
            switch (brand)
            {
                case GamepadBrand.PlayStation:
                    return BrandPlayStation;
                case GamepadBrand.Xbox:
                    return BrandXbox;
                case GamepadBrand.Switch:
                    return BrandSwitch;
                default:
                    return BrandGeneric;
            }
        }

        private static string ResolvePlayStationDisplayText(InputActionId actionId)
        {
            switch (actionId)
            {
                case InputActionId.Attack:
                    return "Cross";
                case InputActionId.HeavyAttack:
                    return "Square";
                case InputActionId.Dodge:
                    return "Circle";
                case InputActionId.Interact:
                    return "Triangle";
                default:
                    return actionId.ToString();
            }
        }

        private static string ResolveKeyboardDisplayText(InputActionId actionId)
        {
            switch (actionId)
            {
                case InputActionId.Attack:
                    return "J / LMB";
                case InputActionId.Dodge:
                    return "Space";
                case InputActionId.Interact:
                    return "F";
                default:
                    return actionId.ToString();
            }
        }
    }
}
