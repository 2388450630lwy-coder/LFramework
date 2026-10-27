using System.Collections.Generic;

namespace Game.Core.Internal
{
    internal sealed class InputBuffer
    {
        private const int DefaultCapacity = 32;
        private const int DefaultMaxFrames = 12;

        private readonly struct BufferEntry
        {
            public InputActionId ActionId { get; }
            public InputPhase Phase { get; }
            public int Frame { get; }

            public BufferEntry(InputActionId actionId, InputPhase phase, int frame)
            {
                ActionId = actionId;
                Phase = phase;
                Frame = frame;
            }
        }

        private readonly Queue<BufferEntry> _entries = new Queue<BufferEntry>();
        private readonly int _maxFrames;

        public InputBuffer(int maxFrames = DefaultMaxFrames)
        {
            _maxFrames = maxFrames;
        }

        public void Record(InputActionId actionId, InputPhase phase, int frame)
        {
            if (actionId == InputActionId.None || phase != InputPhase.Started)
                return;

            _entries.Enqueue(new BufferEntry(actionId, phase, frame));
            while (_entries.Count > DefaultCapacity)
                _entries.Dequeue();
        }

        public bool MatchSequence(IReadOnlyList<InputActionId> pattern, int currentFrame)
        {
            if (pattern == null || pattern.Count == 0 || _entries.Count == 0)
                return false;

            int matchIndex = pattern.Count - 1;
            BufferEntry[] snapshot = _entries.ToArray();

            for (int i = snapshot.Length - 1; i >= 0; i--)
            {
                BufferEntry entry = snapshot[i];
                if (currentFrame - entry.Frame > _maxFrames)
                    break;

                if (entry.ActionId != pattern[matchIndex])
                    continue;

                matchIndex--;
                if (matchIndex < 0)
                    return true;
            }

            return false;
        }

        public void Clear()
        {
            _entries.Clear();
        }
    }
}
