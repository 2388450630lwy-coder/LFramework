#define UNITY_DIALOGS
using UnityEngine;
using System.Collections.Generic;

#if UNITY_EDITOR && UNITY_DIALOGS
using UnityEditor;
#endif


namespace Game.Logger
{
    [System.Flags]
    public enum Channel : uint
    {
        Default             = 1 << 0,
        Patch               = 1 << 1,
        Resource            = 1 << 2,
        NetWork             = 1 << 3,
        UI                  = 1 << 4,
        Localization        = 1 << 5,
        Audio               = 1 << 6,
    }

    public enum Priority
    {
        Info,
        Warning,
        Error,
        FatalError,
    }

    public class GameLogger
    {
        public const Channel AllChannels = (Channel) ~0u;


        private static GameLogger instance;
        private static GameLogger Instance
        {
            get
            {
                return instance ?? (instance = new GameLogger());
            }

        }

        private GameLogger()
        {
            _channels 	= AllChannels;
        }

        private Channel _channels;

        public delegate void OnLogFunc(Channel channel, Priority priority, string message);
        private static OnLogFunc _onLog;
        private static readonly object _onLogLock = new object();

        /// <summary>
        /// 日志事件。使用 AddLogListener / RemoveLogListener 管理订阅，
        /// 避免因订阅者未取消订阅导致的内存泄漏。
        /// </summary>
        public static event OnLogFunc OnLog
        {
            add
            {
                lock (_onLogLock)
                {
                    _onLog += value;
                }
            }
            remove
            {
                lock (_onLogLock)
                {
                    _onLog -= value;
                }
            }
        }

        #region Channel Control

        public static void ResetChannels()
        {
            Instance._channels = AllChannels;
        }

        public static void AddChannel(Channel channelToAdd)
        {
            Instance._channels |= channelToAdd;
        }

        public static void RemoveChannel(Channel channelToRemove)
        {
            Instance._channels &= ~channelToRemove;
        }

        public static void ToggleChannel(Channel channelToToggle)
        {
            Instance._channels ^= channelToToggle;
        }

        public static bool IsChannelActive(Channel channelToCheck)
        {
            return (Instance._channels & channelToCheck) == channelToCheck;
        }


        public static void SetChannels(Channel channelsToSet)
        {
            Instance._channels = channelsToSet;
        }
        #endregion

        #region Logging Functions

        public static void Log(string message, Channel logChannel = Channel.Default, params object[] args)
        {
            if (!IsChannelActive(logChannel))
                return;

            FinalLog(logChannel, Priority.Info, args != null && args.Length > 0 ? string.Format(message, args) : message);
        }

        public static void LogWarning(string message, Channel logChannel = Channel.Default, params object[] args)
        {
            if (!IsChannelActive(logChannel))
                return;

            FinalLog(logChannel, Priority.Warning, args != null && args.Length > 0 ? string.Format(message, args) : message);
        }

        public static void LogError(string message, Channel logChannel = Channel.Default, params object[] args)
        {
            if (!IsChannelActive(logChannel))
                return;

            FinalLog(logChannel, Priority.Error, args != null && args.Length > 0 ? string.Format(message, args) : message);
        }

        public static void LogFatalError(string message, Channel logChannel = Channel.Default, params object[] args)
        {
            if (!IsChannelActive(logChannel))
                return;

            FinalLog(logChannel, Priority.FatalError, args != null && args.Length > 0 ? string.Format(message, args) : message);
        }

        private static void FinalLog(Channel logChannel, Priority priority, string message)
        {
            string finalMessage = ConstructFinalString(logChannel, priority, message, (priority != Priority.FatalError));

#if UNITY_EDITOR && UNITY_DIALOGS
            if (priority == Priority.FatalError)
            {
                bool ignore = EditorUtility.DisplayDialog("Fatal error", finalMessage, "Ignore", "Break");
                if (!ignore)
                {
                    Debug.Break();
                }
            }
#endif
            switch (priority)
            {
                case Priority.FatalError:
                    finalMessage = ConstructFinalString(logChannel, priority, message, true);
                    Debug.LogError(finalMessage);
                    break;
                case Priority.Error:
                    Debug.LogError(finalMessage);
                    break;

                case Priority.Warning:
                    Debug.LogWarning(finalMessage);
                    break;

                case Priority.Info:
                    Debug.Log(finalMessage);
                    break;
            }

            OnLogFunc handler;
            lock (_onLogLock)
            {
                handler = _onLog;
            }
            handler?.Invoke(logChannel, priority, finalMessage);
        }
        #endregion

        private static string ConstructFinalString(Channel logChannel, Priority priority, string message, bool shouldColour)
        {
            string priorityColour   = priorityToColour[priority];

            if(!channelToColour.TryGetValue(logChannel, out var channelColour))
            {
                channelColour = "white";
                Debug.LogErrorFormat("Please add colour for channel {0}", logChannel);
            }

            if(shouldColour)
            {
                return string.Format("<b><color={0}>[{1}] </color></b> <color={2}>{3}</color>", channelColour, logChannel, priorityColour, message);
            }

            return string.Format("[{0}] {1}", logChannel, message);
        }

        /// <summary>
        /// Map a channel to a colour, using Unity's rich text system
        /// </summary>
        private static readonly Dictionary<Channel, string> channelToColour = new Dictionary<Channel, string>
        {
            { Channel.Default,      "white" },
            { Channel.Patch,        "lightblue" },
            { Channel.Resource,     "blue" },
            { Channel.NetWork,      "green" },
            { Channel.UI,           "purple" },
            { Channel.Localization, "brown" },
            { Channel.Audio,        "teal" },
        };

        private static readonly Dictionary<Priority, string> priorityToColour = new Dictionary<Priority, string>
        {
            { Priority.Info,        "white" },
            { Priority.Warning,     "orange" },
            { Priority.Error,       "red" },
            { Priority.FatalError,  "red" },
        };
    }
}
