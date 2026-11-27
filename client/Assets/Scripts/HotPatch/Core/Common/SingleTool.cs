using System;
using Game.Logger;

namespace Game.Core
{
    public class SingleTool
    {
        private SingleCase[] _singleCases;

        public SingleTool(int maxCount)
        {
            _singleCases = new SingleCase[maxCount];
        }

        public void Init()
        {
            for (int i = 0; i < _singleCases.Length; i++)
            {
                var single = _singleCases[i];
                if (single == null)
                    continue;

                try
                {
                    single.Init();
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"Init Singles[{i}] Error {error}");
                }
            }
        }

        public void OnLaunchOver()
        {
            for (int i = 0; i < _singleCases.Length; i++)
            {
                var single = _singleCases[i];
                if (single == null)
                    continue;

                try
                {
                    single.OnLaunchOver();
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"LaunchOver Singles[{i}] Error {error}");
                }
            }
        }

        public void OnApplicationPause(bool isPaused)
        {
            for (int i = 0; i < _singleCases.Length; i++)
            {
                var single = _singleCases[i];
                if (single == null)
                    continue;

                try
                {
                    single.OnApplicationPause(isPaused);
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"ApplicationPause Singles[{i}] Error {error}");
                }
            }
        }

        public void OnApplicationFocus(bool focus)
        {
            for (int i = 0; i < _singleCases.Length; i++)
            {
                var single = _singleCases[i];
                if (single == null)
                    continue;

                try
                {
                    single.OnApplicationFocus(focus);
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"ApplicationFocus Singles[{i}] Error {error}");
                }
            }
        }

        public void Update()
        {
            for (int i = 0; i < _singleCases.Length; i++)
            {
                var single = _singleCases[i];
                if (single == null)
                    continue;

                try
                {
                    single.Update();
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"Update Singles[{i}] Error {error}");
                }
            }
        }

        public void LateUpdate()
        {
            for (int i = 0; i < _singleCases.Length; i++)
            {
                var single = _singleCases[i];
                if (single == null)
                    continue;

                single.LateUpdate();
            }
        }

        public void Release()
        {
            // 逆序释放，确保依赖后释放的先释放
            for (int i = _singleCases.Length - 1; i >= 0; i--)
            {
                var single = _singleCases[i];
                if (single == null)
                    continue;

                try
                {
                    single.Release();
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"Release Singles[{i}] Error {error}");
                }
                finally
                {
                    _singleCases[i] = null;
                }
            }
        }

        public TObject AddSingle<TObject>(GameManagerName name) where TObject : SingleCase, new()
        {
            return AddSingle<TObject>((int)name);
        }

        public TObject AddSingle<TObject>(int index) where TObject : SingleCase, new()
        {
            if (index < 0 || index >= _singleCases.Length)
                return null;

            if (_singleCases[index] != null)
                GameLogger.LogWarning($"Single at index {index} already exists, overwriting.");

            TObject obj = new TObject();
            _singleCases[index] = obj;
            return obj;
        }
    }
}
