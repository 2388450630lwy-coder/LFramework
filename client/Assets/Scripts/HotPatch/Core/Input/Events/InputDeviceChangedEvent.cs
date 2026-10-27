namespace Game.Core
{
    public readonly struct InputDeviceChangedEvent
    {
        public InputDeviceType PreviousDevice { get; }
        public InputDeviceType CurrentDevice { get; }
        public ControlSchemeId CurrentScheme { get; }
        public GamepadBrand CurrentGamepadBrand { get; }

        public InputDeviceChangedEvent(InputDeviceType previousDevice, InputDeviceType currentDevice,
            ControlSchemeId currentScheme, GamepadBrand currentGamepadBrand)
        {
            PreviousDevice = previousDevice;
            CurrentDevice = currentDevice;
            CurrentScheme = currentScheme;
            CurrentGamepadBrand = currentGamepadBrand;
        }
    }
}
