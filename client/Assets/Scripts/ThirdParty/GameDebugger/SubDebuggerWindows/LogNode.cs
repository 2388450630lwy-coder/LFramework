using System;
using UnityEngine;
using Game.Logger;

namespace Debugger
{
    public class LogNode
    {
        private DateTime _logTime;
        private int _logFrameCount;
        private LogType _logType;
        private string _logMessage;
        private string _stackTrack;
        private Channel _channel;

        public LogNode()
        {
            _logTime = default(DateTime);
            _logFrameCount = 0;
            _logType = LogType.Error;
            _logMessage = null;
            _stackTrack = null;
            _channel = Channel.Default;
        }

        public DateTime LogTime => _logTime;
        public int LogFrameCount => _logFrameCount;
        public LogType LogType => _logType;
        public string LogMessage => _logMessage;
        public string StackTrack => _stackTrack;
        public Channel Channel => _channel;

        /// <param name="channel">所属 Logger Channel，默认 Default。</param>
        public static LogNode Create(LogType logType, string logMessage, string stackTrack,
            Channel channel = Channel.Default)
        {
            LogNode logNode = new LogNode();
            logNode._logTime = DateTime.UtcNow;
            logNode._logFrameCount = Time.frameCount;
            logNode._logType = logType;
            logNode._logMessage = logMessage;
            logNode._stackTrack = stackTrack;
            logNode._channel = channel;
            return logNode;
        }

        public void Clear()
        {
            _logTime = default(DateTime);
            _logFrameCount = 0;
            _logType = LogType.Error;
            _logMessage = null;
            _stackTrack = null;
            _channel = Channel.Default;
        }
    }
}