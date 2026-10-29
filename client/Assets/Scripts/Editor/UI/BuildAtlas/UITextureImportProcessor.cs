using UnityEditor;

namespace Game.Editor.BuildAtlas
{
    public sealed class UITextureImportProcessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (assetImporter is TextureImporter importer)
            {
                UITextureCompressionPolicy.ConfigureTexture(importer);
            }
        }
    }
}
