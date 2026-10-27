using UnityEngine;

namespace Game.Core
{
    public class GameInit : MonoBehaviour
    {
        private GameCenter _gameCenter;

        private void Start()
        {
            _gameCenter = new GameCenter();
        }

        private void Update()
        {
            _gameCenter?.Update();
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
        }

        private void ReleaseGameCenter()
        {
            _gameCenter?.Release();
            _gameCenter = null;
        }
    }
}
