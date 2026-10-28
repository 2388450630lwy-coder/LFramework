using UnityEngine;
using UnityEngine.Serialization;

namespace LayerLab.CasualGame
{
    public class PanelView : MonoBehaviour
    {
        [FormerlySerializedAs("otherPanels")]
        [SerializeField] private GameObject[] _otherPanels;

        public void OnEnable()
        {
            SetOtherPanelsActive(true);
        }

        public void OnDisable()
        {
            SetOtherPanelsActive(false);
        }

        private void SetOtherPanelsActive(bool isActive)
        {
            if (_otherPanels == null)
            {
                return;
            }

            foreach (GameObject panel in _otherPanels)
            {
                if (panel != null)
                {
                    panel.SetActive(isActive);
                }
            }
        }
    }
}
