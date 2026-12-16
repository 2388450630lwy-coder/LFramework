using System;
using System.Collections.Generic;
using Game.Core.UI.Module;
using UnityEngine;

namespace Game.Core.UI.Navigation
{
    /// <summary>
    /// 在导航栈提交前切换页面。切换失败时恢复原页面和参数，新创建的实例由 UIManager 释放。
    /// </summary>
    internal sealed class UINavigationTransition
    {
        private readonly UINavigationEntry _newEntry;
        private Action<IUIModule> _pendingRefresh;

        public UINavigationPlan Plan { get; }
        public List<UINavigationEntry> Shown { get; }
        public List<UINavigationEntry> Hidden { get; }

        public UINavigationTransition(UINavigationPlan plan, List<UINavigationEntry> current, UINavigationEntry newEntry)
        {
            Plan = plan;
            _newEntry = newEntry;
            Hidden = current.FindAll(entry => entry.Module.IsShown && !plan.VisibleEntries.Contains(entry));
            Shown = plan.VisibleEntries.FindAll(entry => !entry.Module.IsShown);
        }

        public void Apply(UILayers layers, Action<IUIModule> applyArgs)
        {
            // 即将关闭的页面在提交后统一隐藏，切换期间只挂起仍在栈内的页面。
            foreach (UINavigationEntry entry in Hidden)
            {
                if (!Plan.ClosedEntries.Contains(entry))
                    entry.Module.Suspend();
            }

            foreach (UINavigationEntry entry in Shown)
            {
                if (entry == _newEntry)
                    ShowNewEntry(entry, layers);
                else
                    entry.Module.Resume();
            }

            if (_newEntry != null || applyArgs == null)
                return;

            // 刷新失败时仍需用上次的参数恢复页面，因此提交前不覆盖原参数。
            _pendingRefresh = applyArgs;
            Plan.TopEntry.Module.ReShow(applyArgs);
        }

        // 新页面和 Free 浮层从加载层移入注册图层。已在栈中的页面恢复时保留原层级和参数。
        public static void ShowNewEntry(UINavigationEntry entry, UILayers layers)
        {
            if (layers.TryGetLayer(entry.Registration.Layer, out RectTransform layer))
                entry.Module.SetParent(layer);

            entry.Module.Show(entry.ApplyArgs);
        }

        public void CommitRefresh()
        {
            if (_pendingRefresh == null)
                return;

            Plan.TopEntry.ApplyArgs = _pendingRefresh;
            if (!Shown.Contains(Plan.TopEntry))
                Shown.Add(Plan.TopEntry);
        }

        public void Rollback()
        {
            if (_pendingRefresh != null)
                Plan.TopEntry.Module.ReShow(Plan.TopEntry.ApplyArgs);

            foreach (UINavigationEntry entry in Shown)
            {
                if (entry != _newEntry && entry.Module.IsShown)
                    entry.Module.Suspend();
            }

            foreach (UINavigationEntry entry in Hidden)
            {
                if (!entry.Module.IsShown && !Plan.ClosedEntries.Contains(entry))
                    entry.Module.Resume();
            }
        }
    }
}
