using cfg;
using Game.Core;
using Game.Core.UI.Atlas;
using Game.Core.UI.Module;
using Game.GamePlay.Model;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public sealed class ItemDisplay : MonoBehaviour
    {
        [SerializeField]
        private Image _qualityFrame;

        [SerializeField]
        private Image _icon;

        [SerializeField]
        private TMP_Text _count;

        private Button _button;
        private int _itemId;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.SetClick(OnClick);
        }

        private void OnDestroy()
        {
            _button.RemoveClick(OnClick);
        }

        public void SetItem(Item item)
        {
            SetItemVisual(item);
            _count.gameObject.SetActive(false);
        }

        public void SetItem(Item item, long count)
        {
            SetItemVisual(item);
            SetCount(count);
        }

        public void SetCount(long count)
        {
            _count.gameObject.SetActive(true);
            _count.text = count.ToString();
        }

        private void SetItemVisual(Item item)
        {
            _itemId = item.Id;
            _qualityFrame.SetSprite(ItemHelper.GetQualityFramePath(item.Quality));
            _icon.SetSprite(item.Icon);
        }

        private void OnClick()
        {
            if (_itemId <= 0)
                return;

            UIManager.Instance.Open(UIModuleName.ITEM_DETAIL_MODULE, new ItemDetailData(_itemId));
        }
    }
}
