using System.Collections.Generic;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class ResourceInstanceTracker
    {
        private readonly Dictionary<EntityId, InstanceInfo> _instances = new();

        public void Track(GameObject instance, string packageName, string location)
        {
            if (instance == null)
                return;

            _instances[instance.GetEntityId()] = new InstanceInfo(instance, packageName, location);
        }

        public void Untrack(GameObject instance)
        {
            if (instance == null)
                return;

            _instances.Remove(instance.GetEntityId());
        }

        public int GetInstanceCount(string packageName, string location)
        {
            int count = 0;
            foreach (InstanceInfo info in _instances.Values)
            {
                if (info.Instance == null)
                    continue;

                if (info.PackageName == packageName && info.Location == location)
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

        private sealed class InstanceInfo
        {
            public GameObject Instance;
            public string PackageName;
            public string Location;

            public InstanceInfo(GameObject instance, string packageName, string location)
            {
                Instance = instance;
                PackageName = packageName;
                Location = location;
            }
        }
    }
}
