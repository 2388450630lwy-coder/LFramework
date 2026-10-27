using System.Collections.Generic;

namespace Game.Core.Internal
{
    internal sealed class InputBlockerRegistry
    {
        private readonly struct BlockerEntry
        {
            public int Id { get; }
            public object Owner { get; }
            public InputBlockMask Mask { get; }
            public string Reason { get; }

            public BlockerEntry(int id, object owner, InputBlockMask mask, string reason)
            {
                Id = id;
                Owner = owner;
                Mask = mask;
                Reason = reason;
            }
        }

        private readonly List<BlockerEntry> _blockers = new List<BlockerEntry>();
        private int _nextBlockerId = 1;

        public InputBlockMask EffectiveMask
        {
            get
            {
                InputBlockMask mask = InputBlockMask.None;
                for (int i = 0; i < _blockers.Count; i++)
                    mask |= _blockers[i].Mask;

                return mask;
            }
        }

        public int Push(object owner, InputBlockMask mask, string reason)
        {
            int blockerId = _nextBlockerId++;
            _blockers.Add(new BlockerEntry(blockerId, owner, mask, reason));
            return blockerId;
        }

        public bool Pop(int blockerId)
        {
            for (int i = _blockers.Count - 1; i >= 0; i--)
            {
                if (_blockers[i].Id != blockerId)
                    continue;

                _blockers.RemoveAt(i);
                return true;
            }

            return false;
        }

        public void PopByOwner(object owner)
        {
            for (int i = _blockers.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(_blockers[i].Owner, owner))
                    continue;

                _blockers.RemoveAt(i);
            }
        }

        public bool IsBlocked(InputActionId actionId)
        {
            InputBlockMask actionMask = InputActionCatalog.GetBlockMask(actionId);
            if (actionMask == InputBlockMask.None)
                return false;

            return (EffectiveMask & actionMask) != 0;
        }

        public void Clear()
        {
            _blockers.Clear();
        }
    }
}
