using System;
using System.Collections.Generic;

namespace Game.Core
{
    public sealed class FsmRuntimeSnapshot
    {
        public string Name;
        public string OwnerTypeName;
        public bool IsRunning;
        public bool IsPaused;
        public string CurrentStateTypeName;
        public string CurrentLeafStateTypeName;
        public List<string> ActiveStatePath = new();
    }
}
