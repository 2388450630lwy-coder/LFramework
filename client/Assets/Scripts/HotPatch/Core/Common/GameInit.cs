using Cysharp.Threading.Tasks;
using UnityEngine;
#if UNITY_EDITOR
using Patch;
#endif

namespace Game.Core
{
#if UNITY_EDITOR
    [DefaultExecutionOrder(1000)]
#endif
    public class GameInit : MonoBehaviour
    {
        private GameCenter _gameCenter;

        internal static GameInit Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (Instance == this)
                StartAsync().Forget();
        }

        private async UniTaskVoid StartAsync()
        {
#if UNITY_EDITOR
            await UniTask.WaitUntil(() => PatchEditorDirectPlayHelper.IsReady);
            if (!PatchEditorDirectPlayHelper.Succeeded)
                return;
#endif
            _gameCenter = new GameCenter();
        }

        internal void RestartGameCenter()
        {
            ReleaseGameCenter();
            _gameCenter = new GameCenter();
        }

        private void Update()
        {
            _gameCenter?.Update();
        }

        private void LateUpdate()
        {
            _gameCenter?.LateUpdate();
        }

        private void OnApplicationPause(bool isPaused)
        {
            _gameCenter?.OnApplicationPause(isPaused);
        }

        private void OnApplicationFocus(bool focus)
        {
            _gameCenter?.OnApplicationFocus(focus);
        }

        private void OnApplicationQuit()
        {
            ReleaseGameCenter();
        }

        private void OnDestroy()
        {
            ReleaseGameCenter();
            if (Instance == this)
                Instance = null;
        }

        private void ReleaseGameCenter()
        {
            _gameCenter?.Release();
            _gameCenter = null;
        }
    }
}
