namespace Game.Core
{
    public readonly struct LanguageChangedEvent
    {
        public GameLanguage PreviousLanguage { get; }
        public GameLanguage CurrentLanguage { get; }

        public LanguageChangedEvent(GameLanguage previousLanguage, GameLanguage currentLanguage)
        {
            PreviousLanguage = previousLanguage;
            CurrentLanguage = currentLanguage;
        }
    }
}
