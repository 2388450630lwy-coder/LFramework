namespace Game.Core
{
    public interface ISdkLanguageProvider
    {
        bool TryGetRecommendedLanguage(out GameLanguage language);
    }
}
