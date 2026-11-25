using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class ResourceInstanceTracker
    {
        private readonly Dictionary<EntityId, InstanceInfo> _instances = new();

        public void Track(GameObject instance, ResHandle handle)
        {
            if (instance == null)
                return;

            _instances[instance.GetEntityId()] = new InstanceInfo(instance, handle);
        }

        public ResHandle Untrack(GameObject instance)
        {
            _instances.Remove(instance.GetEntityId(), out InstanceInfo info);
            return info.Handle;
        }

        public int GetInstanceCount(string packageName, string location)
        {
            int count = 0;
            foreach (InstanceInfo info in _instances.Values)
            {
                if (info.Instance == null)
                    continue;

                if (info.Handle.PackageName == packageName && info.Handle.Location == location)
                    count++;
            }

            return count;
        }

        public void DestroyAllInstances()
        {
            foreach (InstanceInfo info in _instances.Values)
            {
                if (info.Instance != null)
                    Object.Destroy(info.Instance);
            }

            _instances.Clear();
        }

        private readonly struct InstanceInfo
        {
            public GameObject Instance { get; }
            public ResHandle Handle { get; }

            public InstanceInfo(GameObject instance, ResHandle handle)
            {
                Instance = instance;
                Handle = handle;
            }
        }
    }
}
