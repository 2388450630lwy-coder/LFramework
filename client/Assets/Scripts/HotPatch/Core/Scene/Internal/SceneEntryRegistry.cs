using System.Collections.Generic;
using Game.Logger;
using LogChannel = Game.Logger.Channel;

namespace Game.Core.Internal
{
    internal sealed class SceneEntryRegistry
    {
        private readonly Dictionary<string, SceneEntry> _entries = new();

        public bool Contains(string sceneLocation)
        {
            return !string.IsNullOrEmpty(sceneLocation) && _entries.ContainsKey(sceneLocation);
        }

        public bool TryGetEntry(string sceneLocation, out SceneEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(sceneLocation))
                return false;

            return _entries.TryGetValue(sceneLocation, out entry);
        }

        public bool TryAdd(string sceneLocation, SceneEntry entry)
        {
            if (string.IsNullOrEmpty(sceneLocation) || entry == null)
                return false;

            if (_entries.ContainsKey(sceneLocation))
            {
                GameLogger.LogWarning($"SceneEntryRegistry.TryAdd ignored, location already loaded. Location={sceneLocation}", LogChannel.Resource);
                return false;
            }

            _entries.Add(sceneLocation, entry);
            return true;
        }

        public bool TryRemove(string sceneLocation, out SceneEntry entry)
        {
            entry = null;
            if (string.IsNullOrEmpty(sceneLocation))
                return false;

            return _entries.Remove(sceneLocation, out entry);
        }

        public List<string> GetLocationSnapshot()
        {
            return new List<string>(_entries.Keys);
        }

        public void Clear()
        {
            _entries.Clear();
        }
    }
}
