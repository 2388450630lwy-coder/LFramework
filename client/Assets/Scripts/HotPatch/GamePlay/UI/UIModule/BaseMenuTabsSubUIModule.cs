using Game.Core;
using Game.Core.UI.Module;
using UIComponents;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public class BaseMenuTabsSubUIModule : SubUIModule<BaseMenuTabsGUI>
    {
        private enum MenuTab
        {
            Shop,
            Collection,
            PreBattle,
            Bag,
            Dungeon,
        }

        private string _openedModuleName;

        protected override void OnInit()
        {
        }

        protected override void OnDispose()
        {
        }

        protected override void OnShow()
        {
            ReturnToLobby();
        }

        protected override void OnParentHide()
        {
            ReturnToLobby();
        }

        protected override void AddShowEventListener()
        {
            UITabControl tabs = rootGUI.UITabControlBaseMenuTabs;
            tabs.AddPreSelectListener(OnPreSelectTab);
            tabs.AddSelectListener(OnTabSelected);
            for (int i = 0; i < tabs.TabList.Count; i++)
                tabs.TabList[i].AddReclickListener(OnTabReclick);
        }

        protected override void RemoveShowEventListener()
        {
            UITabControl tabs = rootGUI.UITabControlBaseMenuTabs;
            tabs.RemovePreSelectListener(OnPreSelectTab);
            tabs.RemoveSelectListener(OnTabSelected);
            for (int i = 0; i < tabs.TabList.Count; i++)
                tabs.TabList[i].RemoveReclickListener(OnTabReclick);
        }

        private bool OnPreSelectTab(UITab tab)
        {
            if (tab != null && (MenuTab)tab.Index == MenuTab.Dungeon)
            {
                ToastHelper.Info("副本功能即将开放");
                return false;
            }

            return true;
        }

        private void OnTabSelected(UITab tab)
        {
            if (tab == null)
                return;

            switch ((MenuTab)tab.Index)
            {
                case MenuTab.Shop:
                    OpenPage(UIModuleName.SHOP_MODULE);
                    break;
                case MenuTab.Collection:
                    OpenPage(UIModuleName.COLLECTION_MODULE);
                    break;
                case MenuTab.PreBattle:
                    OpenPage(UIModuleName.EQUIPMENT_MODULE);
                    break;
                case MenuTab.Bag:
                    OpenPage(UIModuleName.BAG_MODULE);
                    break;
            }
        }

        private void OnTabReclick(UITab tab)
        {
            ReturnToLobby();
        }

        private void OpenPage(string moduleName)
        {
            CloseOpenedPage();
            UIManager.Instance.OpenAbove(moduleName);
            _openedModuleName = moduleName;
            SetLobbyContentVisible(false);
        }

        private void ReturnToLobby()
        {
            SetLobbyContentVisible(true);
            CloseOpenedPage();
            rootGUI.UITabControlBaseMenuTabs.UnSelectTab(false);
        }

        private void CloseOpenedPage()
        {
            if (string.IsNullOrEmpty(_openedModuleName))
                return;

            string moduleName = _openedModuleName;
            _openedModuleName = null;
            if (UIModuleManager.IsOpen(moduleName))
                UIManager.Instance.Close(moduleName);
        }

        private void SetLobbyContentVisible(bool isVisible)
        {
            rootGUI.Transform.parent.Find("Main").gameObject.SetActive(isVisible);
        }
    }
}
