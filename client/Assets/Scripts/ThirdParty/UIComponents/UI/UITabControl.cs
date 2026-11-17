using System;
using System.Collections.Generic;
using UnityEngine;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UITabControl", 11)]
    public class UITabControl : MonoBehaviour
    {
        public UITab defaultTab;
        public bool isClickSwitch = true;
        public bool needSelectDefault = true;
        public bool AwakeRefreshIncludeInActive = true;

        private readonly List<UITab> _tabList = new();
        private Func<UITab, bool> _preSelectCall;
        private Action<UITab> _selectCall;
        private int _currIndex = -1;
        private UITab _curSelectTab;

        public IReadOnlyList<UITab> TabList => _tabList;
        public int CurTabIdx => _currIndex;

        private void Awake()
        {
            RefreshTabs(AwakeRefreshIncludeInActive);
        }

        private void Start()
        {
            if (needSelectDefault)
                SelectTab(defaultTab);
        }

        private bool OnPreClickTab(UITab tab)
        {
            return _preSelectCall?.Invoke(tab) ?? true;
        }

        private void OnClickTab(UITab tab)
        {
            if (!isClickSwitch)
                return;

            SelectTab(tab);
        }

        public void RefreshTabs(bool includeInActive = true)
        {
            Reset(GetComponentsInChildren<UITab>(includeInActive));
        }

        public void Reset(UITab[] tabs, UITab defTab = null)
        {
            Clear();
            Add(tabs);

            if (defTab != null)
                defaultTab = defTab;

            SelectTab(defaultTab);
        }

        public void Add(UITab tab)
        {
            tab.Init(_tabList.Count, OnPreClickTab, OnClickTab);
            tab.SetSelect(false);
            _tabList.Add(tab);
        }

        public void Add(UITab[] tabs)
        {
            int count = _tabList.Count;
            for (int i = 0; i < tabs.Length; i++)
            {
                UITab tab = tabs[i];
                tab.Init(i + count, OnPreClickTab, OnClickTab);
                tab.SetSelect(false);
            }

            _tabList.AddRange(tabs);
        }

        public void Remove(UITab tab)
        {
            if (tab.Index == _currIndex)
            {
                _currIndex = -1;
                _curSelectTab = null;
            }

            tab.Dispose();
            _tabList.Remove(tab);
        }

        public void Clear()
        {
            for (int i = 0; i < _tabList.Count; i++)
                _tabList[i].Dispose();

            _tabList.Clear();
            _currIndex = -1;
            _curSelectTab = null;
        }

        public void SelectTab(UITab tab, bool isCall = true, bool judge = true)
        {
            if (tab == null)
                return;

            SelectTab(tab.Index, isCall, judge);
        }

        public void SelectTab(int index, bool isCall = true, bool judge = true)
        {
            if (index < 0 || index >= _tabList.Count)
                return;

            _curSelectTab?.SetSelect(false);

            if (judge)
            {
                if (_tabList[index].CanSelect())
                {
                    _curSelectTab = _tabList[index];
                    _curSelectTab.SetSelect(true);
                    _currIndex = index;
                }
            }
            else
            {
                _curSelectTab = _tabList[index];
                _curSelectTab.SetSelect(true);
                _currIndex = index;
            }

            if (isCall)
                _selectCall?.Invoke(_tabList[index]);
        }

        public void UnSelectTab(bool isCall = true)
        {
            for (int i = 0; i < _tabList.Count; i++)
                _tabList[i].SetSelect(false);

            _currIndex = -1;
            _curSelectTab = null;

            if (isCall)
                _selectCall?.Invoke(null);
        }

        public void AddPreSelectListener(Func<UITab, bool> action)
        {
            if (action != null)
            {
                _preSelectCall -= action;
                _preSelectCall += action;
            }
        }

        public void RemovePreSelectListener(Func<UITab, bool> action)
        {
            if (_preSelectCall != null && action != null)
                _preSelectCall -= action;
        }

        public void AddSelectListener(Action<UITab> action)
        {
            if (action != null)
            {
                _selectCall -= action;
                _selectCall += action;
            }
        }

        public void RemoveSelectListener(Action<UITab> action)
        {
            if (_selectCall != null && action != null)
                _selectCall -= action;
        }

        public void RemoveAllSelectListener()
        {
            _selectCall = null;
        }

        public void RemoveAllPreSelectListener()
        {
            _preSelectCall = null;
        }
    }
}