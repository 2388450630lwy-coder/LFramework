using UnityEngine;
using Game.Logger;

namespace Debugger
{
    public class FpsCounter
    {
        private float _updateInterval;
        private float _curFps;
        private int _frames;
        private float _accumulator;//累加器
        private float _timeLeft;

        public FpsCounter(float updateInterval)
        {
            if (updateInterval < 0)
            {
                GameLogger.LogError("Update interval is invalid.");
                return;
            }
            _updateInterval = updateInterval;
            Reset();
        }

        public float UpdateInterval
        {
            get
            {
                return _updateInterval;
            }
            set
            {
                if (value <= 0f)
                {
                    GameLogger.LogError("Update interval is invalid.");
                    return;
                }

                _updateInterval = value;
                Reset();
            }
        }

        public float CurrentFps
        {
            get
            {
                return _curFps;
            }
        }

        public void Update(float elapseSeconds, float realElapseSeconds)
        {
            _frames++;
            _accumulator += realElapseSeconds;
            _timeLeft -= realElapseSeconds;
            if (_timeLeft < 0f)
            {
                _curFps = _accumulator > 0f ? _frames / _accumulator : 0f;
                _accumulator = 0f;
                _frames = 0;
                _timeLeft = _updateInterval;
            }
        }

        private void Reset()
        {
            _curFps = 0.0f;
            _frames = 0;
            _accumulator = 0.0f;
            _timeLeft = 0.0f;
        }

        public void OnDispose()
        {
            Reset();
        }
    }
}