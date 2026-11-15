using Game.Core.UI.Module;

namespace Game.Core
{
    public static class ToastHelper
    {
        public const float DefaultDuration = 1f;

        public static void Info(string message, float? duration = null)
        {
            Show(ToastType.Info, message, duration);
        }

        public static void Info(int locationId, float? duration = null)
        {
            Show(ToastType.Info, locationId, duration);
        }

        public static void Warning(string message, float? duration = null)
        {
            Show(ToastType.Warning, message, duration);
        }

        public static void Warning(int locationId, float? duration = null)
        {
            Show(ToastType.Warning, locationId, duration);
        }

        public static void Error(string message, float? duration = null)
        {
            Show(ToastType.Error, message, duration);
        }

        public static void Error(int locationId, float? duration = null)
        {
            Show(ToastType.Error, locationId, duration);
        }

        public static void FatalError(string message, float? duration = null)
        {
            Show(ToastType.FatalError, message, duration);
        }

        public static void FatalError(int locationId, float? duration = null)
        {
            Show(ToastType.FatalError, locationId, duration);
        }

        private static void Show(ToastType type, int locationId, float? duration)
        {
            if (locationId <= 0)
                return;

            Show(type, LocalizationManager.Instance.Get(locationId), duration);
        }

        private static void Show(ToastType type, string message, float? duration)
        {
            if (string.IsNullOrWhiteSpace(message) || (duration.HasValue && duration.Value <= 0f))
                return;

            UIManager.Instance.OpenFree(UIModuleName.COMMON_TOAST_MESSAGE_MODULE,
                new ToastMessage(type, message, duration), UILayerType.Loading);
        }
    }

    internal enum ToastType
    {
        Info,
        Warning,
        Error,
        FatalError,
    }

    internal readonly struct ToastMessage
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