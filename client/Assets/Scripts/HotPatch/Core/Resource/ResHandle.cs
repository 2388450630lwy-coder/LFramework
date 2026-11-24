using UnityEngine;

namespace Game.Core
{
    public readonly struct ResHandle
    {
        private readonly Internal.ResourceEntry _entry;

        internal ResHandle(Internal.ResourceEntry entry)
        {
            _entry = entry;
        }

        internal static ResHandle Invalid => default;

        internal Internal.ResourceEntry Entry => _entry;

        public bool IsValid => _entry != null && _entry.IsAlive;

        public string PackageName => _entry?.PackageName;

        public string Location => _entry?.Location;

        public Object Asset => _entry?.Asset;
    }
}
