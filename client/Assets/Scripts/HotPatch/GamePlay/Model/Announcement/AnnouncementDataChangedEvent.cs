namespace Game.GamePlay.Model
{
    public readonly struct AnnouncementDataChangedEvent
    {
        public string ReadItemId { get; }

        public AnnouncementDataChangedEvent(string readItemId)
        {
            ReadItemId = readItemId;
        }
    }
}
