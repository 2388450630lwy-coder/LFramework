using UnityEngine;

namespace Patch
{
    public sealed class GameSdkRoot : MonoBehaviour
    {
        private static GameSdkRoot _instance;

        private void Awake()
        {
            if (_instance != null)
            {
                // Android 按名称查找 GameSDK，因此在延迟销毁前先停用重复对象。
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }
    }
}
