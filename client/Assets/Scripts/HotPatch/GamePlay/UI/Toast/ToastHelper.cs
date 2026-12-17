using Game.Core;
using Game.Core.UI.Module;

namespace Game.GamePlay.UI
{
    public static class ToastHelper
    {
        public const float DefaultDuration = 1f;

        public static void Info(string message, float? duration = null)
        {
            Show(ToastType.Info, message, duration);
        }

        public static void InfoKey(string key, float? duration = null)
        {
            ShowKey(ToastType.Info, key, duration);
        }

        internal static void ShowFeatureUnavailable()
        {
            InfoKey(LocalizationKey.UiCommonFeatureUnavailable);
        }

        public static void Warning(string message, float? duration = null)
        {
            Show(ToastType.Warning, message, duration);
        }

        public static void WarningKey(string key, float? duration = null)
        {
            ShowKey(ToastType.Warning, key, duration);
        }

        public static void Error(string message, float? duration = null)
        {
            Show(ToastType.Error, message, duration);
        }

        public static void ErrorKey(string key, float? duration = null)
        {
            ShowKey(ToastType.Error, key, duration);
        }

        public static void FatalError(string message, float? duration = null)
        {
            Show(ToastType.FatalError, message, duration);
        }

        public static void FatalErrorKey(string key, float? duration = null)
        {
            ShowKey(ToastType.FatalError, key, duration);
        }

        private static void ShowKey(ToastType type, string key, float? duration)
        {
            if (string.IsNullOrEmpty(key))
                return;

            Show(type, LocalizationManager.Instance.Get(key), duration);
        }

        private static void Show(ToastType type, string message, float? duration)
        {
            if (string.IsNullOrWhiteSpace(message) || (duration.HasValue && duration.Value <= 0f))
                return;

            UIManager.Instance?.Open(UIModuleName.COMMON_TOAST_MESSAGE_MODULE, new ToastMessage(type, message, duration));
        }
    }

    internal enum ToastType
    {
        Info,
        Warning,
        Error,
        FatalError,
    }

    internal readonly struct ToastMessage : IUIData
    {
        public ToastType Type { get; }
        public string Message { get; }
        public float? Duration { get; }

        public ToastMessage(ToastType type, string message, float? duration)
        {
            Type = type;
            Message = message;
            Duration = duration;
        }
    }
}
