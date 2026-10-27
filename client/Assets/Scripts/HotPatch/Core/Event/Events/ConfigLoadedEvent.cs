namespace Game.Core
{
    public readonly struct ConfigLoadedEvent
    {
        public int ItemTableCount { get; }
        public int RewardTableCount { get; }

        public ConfigLoadedEvent(int itemTableCount, int rewardTableCount)
        {
            ItemTableCount = itemTableCount;
            RewardTableCount = rewardTableCount;
        }
    }
}
