using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public sealed class FsmManager : GameSingleObject<FsmManager>
    {
        private readonly Dictionary<string, IFsmInternal> _fsmMap = new();
        private readonly List<IFsmInternal> _updateList = new();

        public int FsmCount => _fsmMap.Count;

        protected override void OnInit()
        {
        }

        protected override void OnUpdate()
        {
            if (_fsmMap.Count == 0)
                return;

            float elapseSeconds = Time.deltaTime;
            float realElapseSeconds = Time.unscaledDeltaTime;

            _updateList.Clear();
            foreach (KeyValuePair<string, IFsmInternal> pair in _fsmMap)
                _updateList.Add(pair.Value);

            for (int i = 0; i < _updateList.Count; i++)
            {
                IFsmInternal fsm = _updateList[i];
                if (fsm == null || fsm.IsDestroyed)
                    continue;

                try
                {
                    fsm.Update(elapseSeconds, realElapseSeconds);
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"FsmManager.Update error. Name={fsm.Name}, Error={error}");
                }
            }
        }

        protected override void OnRelease()
        {
            DestroyAllFsms();
            _updateList.Clear();
        }

        public IFsm<TOwner> CreateFsm<TOwner>(string name, TOwner owner, params FsmState<TOwner>[] states)
            where TOwner : class
        {
            if (string.IsNullOrEmpty(name))
            {
                GameLogger.LogError("FsmManager.CreateFsm failed, name is null or empty.");
                return null;
            }

            if (owner == null)
            {
                GameLogger.LogError($"FsmManager.CreateFsm failed, owner is null. Name={name}");
                return null;
            }

            if (states == null || states.Length == 0)
            {
                GameLogger.LogError($"FsmManager.CreateFsm failed, states is empty. Name={name}");
                return null;
            }

            string key = BuildFsmKey<TOwner>(name);
            if (_fsmMap.ContainsKey(key))
            {
                GameLogger.LogError($"FsmManager.CreateFsm failed, duplicate name. Name={name}, OwnerType={typeof(TOwner).Name}");
                return null;
            }

            var fsm = new Fsm<TOwner>(name, owner, states);
            _fsmMap.Add(key, fsm);
            return fsm;
        }

        public bool DestroyFsm<TOwner>(string name) where TOwner : class
        {
            if (string.IsNullOrEmpty(name))
                return false;

            string key = BuildFsmKey<TOwner>(name);
            if (!_fsmMap.TryGetValue(key, out IFsmInternal fsm))
                return false;

            return DestroyFsmInternal(key, fsm);
        }

        public bool DestroyFsm<TOwner>(IFsm<TOwner> fsm) where TOwner : class
        {
            if (fsm == null)
                return false;

            return DestroyFsm<TOwner>(fsm.Name);
        }

        public bool HasFsm<TOwner>(string name) where TOwner : class
        {
            if (string.IsNullOrEmpty(name))
                return false;

            return _fsmMap.ContainsKey(BuildFsmKey<TOwner>(name));
        }

        public bool GetFsm<TOwner>(string name, out IFsm<TOwner> fsm) where TOwner : class
        {
            fsm = null;

            if (string.IsNullOrEmpty(name))
                return false;

            string key = BuildFsmKey<TOwner>(name);
            if (!_fsmMap.TryGetValue(key, out IFsmInternal internalFsm))
                return false;

            if (internalFsm is not IFsm<TOwner> typed)
                return false;

            fsm = typed;
            return true;
        }

        public IReadOnlyList<FsmRuntimeSnapshot> GetFsmSnapshots()
        {
            var snapshots = new List<FsmRuntimeSnapshot>(_fsmMap.Count);
            var pathBuffer = new List<Type>(8);

            foreach (KeyValuePair<string, IFsmInternal> pair in _fsmMap)
            {
                IFsmInternal fsm = pair.Value;
                if (fsm == null || fsm.IsDestroyed)
                    continue;

                pathBuffer.Clear();
                fsm.GetActiveStatePath(pathBuffer);

                var snapshot = new FsmRuntimeSnapshot
                {
                    Name = fsm.Name,
                    OwnerTypeName = fsm.OwnerType?.FullName,
                    IsRunning = fsm.IsRunning,
                    IsPaused = fsm.IsPaused,
                    CurrentStateTypeName = fsm.CurrentStateType?.FullName,
                    CurrentLeafStateTypeName = fsm.CurrentLeafStateType?.FullName
                };

                for (int i = 0; i < pathBuffer.Count; i++)
                    snapshot.ActiveStatePath.Add(pathBuffer[i].FullName);

                snapshots.Add(snapshot);
            }

            return snapshots;
        }

        private bool DestroyFsmInternal(string key, IFsmInternal fsm)
        {
            if (fsm == null)
                return false;

            _fsmMap.Remove(key);

            try
            {
                fsm.Shutdown();
            }
            catch (Exception error)
            {
                GameLogger.LogError($"FsmManager.DestroyFsm error. Name={fsm.Name}, Error={error}");
            }

            return true;
        }

        private void DestroyAllFsms()
        {
            if (_fsmMap.Count == 0)
                return;

            _updateList.Clear();
            foreach (KeyValuePair<string, IFsmInternal> pair in _fsmMap)
                _updateList.Add(pair.Value);

            _fsmMap.Clear();

            for (int i = 0; i < _updateList.Count; i++)
            {
                IFsmInternal fsm = _updateList[i];
                if (fsm == null || fsm.IsDestroyed)
                    continue;

                try
                {
                    fsm.Shutdown();
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"FsmManager.Release destroy error. Name={fsm.Name}, Error={error}");
                }
            }
        }

        private static string BuildFsmKey<TOwner>(string name)
        {
            return $"{typeof(TOwner).FullName}.{name}";
        }
    }
}
