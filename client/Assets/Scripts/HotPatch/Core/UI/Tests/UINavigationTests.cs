#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core.UI.Module;
using Game.Core.UI.View;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        [TestFixture]
        public sealed class UINavigationTests
        {
            private UIManager _ui;
            private GameObject _root;
            private Panel _lobby;

            [SetUp]
            public void SetUp()
            {
                _root = CreateView("TestRoot", null);
                _ui = new UIManager();
                _ui._layers.BindUiRoot(_root);
                _ui.InitializeNavigation();
                _ui.RegisterModule<Panel>("Lobby", UILayerType.Base, navigationMode: UINavigationMode.Reset);
                _ui.RegisterModule<Panel>("Mission", UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
                _ui.RegisterModule<Panel>("Ranking", UILayerType.Middle, coverMode: UICoverMode.HidePrevious);
                _ui.RegisterModule<Panel>("Detail", UILayerType.Popup, UIInstanceMode.Multiple);
                _ui.RegisterModule<Panel>("Loading", UILayerType.Loading, navigationMode: UINavigationMode.Free);
                _lobby = (Panel)Complete(_ui.OpenAsync("Lobby"));
            }

            [TearDown]
            public void TearDown()
            {
                _ui.OnRelease();
                Panel.Pending = null;
                Panel.PendingAddress = "Mission";
                Panel.OnOpened = null;
                Child.Pending = null;
                Object.Destroy(_root);
            }

            [Test]
            public void BackResumesWithoutRepeatingShow()
            {
                _ui.Open("Mission");
                Assert.IsFalse(_lobby.IsListening);
                _ui.Open("Detail");
                _ui.Back();
                Assert.IsTrue(_ui.IsShowing("Mission"));
                _ui.Back();
                Assert.IsTrue(_lobby.IsListening);
                Assert.AreEqual(1, _lobby.ResumeCount);
                Assert.AreEqual(1, _lobby.ShowCount);
            }

            [Test]
            public void SuspendedPageKeepsItsEntryUntilClosed()
            {
                var entry = _ui._navigationEntries[0];
                _ui.Open("Mission");

                Assert.AreSame(entry, _ui._registrations["Lobby"].ActiveSingleton);
                Assert.AreEqual(1, _lobby.SuspendCount);
                Assert.AreEqual(0, _lobby.HideCount);
                Assert.IsFalse(_lobby.IsShown);

                _ui.Close(_lobby);
                Assert.IsNull(_ui._registrations["Lobby"].ActiveSingleton);
                Assert.AreEqual(1, _lobby.HideCount);
                Assert.AreEqual(0, _lobby.ResumeCount);
                Assert.AreSame(_lobby, Complete(_ui.OpenAsync("Lobby")));
                Assert.AreNotEqual(entry.Id, _ui._navigationEntries[0].Id);
                Assert.AreEqual(2, _lobby.ShowCount);
            }

            [Test]
            public void ReopeningSuspendedSingletonResumesBeforeApplyingNewData()
            {
                var mission = (Panel)Complete(_ui.OpenAsync("Mission", 42));
                _ui.Open("Ranking");
                Assert.AreSame(mission, Complete(_ui.OpenAsync("Mission", 73)));

                Assert.AreEqual(1, mission.ShowCount);
                Assert.AreEqual(1, mission.ResumeCount);
                Assert.AreEqual(42, mission.DataOnResume);
                Assert.AreEqual(73, mission.Data);
                Assert.AreEqual(1, mission.ReShowCount);
            }

            [Test]
            public void SingletonReusesEntryAndResetClosesOtherPages()
            {
                IUIModule first = Complete(_ui.OpenAsync("Mission"));
                _ui.Open("Ranking");
                Assert.AreSame(first, Complete(_ui.OpenAsync("Mission")));
                Assert.AreEqual(2, _ui._navigationEntries.Count);
                Assert.AreSame(_lobby, Complete(_ui.OpenAsync("Lobby")));
                Assert.AreEqual(1, _ui._navigationEntries.Count);
                Assert.IsNull(_ui._registrations["Mission"].ActiveSingleton);
            }

            [Test]
            public void PopupBlocksLowerViewsUntilLastInstanceCloses()
            {
                IUIModule first = Complete(_ui.OpenAsync("Detail"));
                IUIModule second = Complete(_ui.OpenAsync("Detail"));
                Assert.AreNotSame(first, second);
                Assert.IsTrue(first.IsInputBlocked);
                Assert.IsFalse(second.IsInputBlocked);
                Assert.AreSame(second, _ui._maskOwner.Module);
                _ui.Close(second);
                Assert.IsFalse(first.IsInputBlocked);
                Assert.IsTrue(((IUIModule)_lobby).IsInputBlocked);
                _ui.Back();
                Assert.IsFalse(((IUIModule)_lobby).IsInputBlocked);
                Assert.IsFalse(_ui._backMask.gameObject.activeSelf);
            }

            [Test]
            public void FreeBlockerNeedsNoMaskAndPreventsBack()
            {
                _ui.Open("Mission");
                _ui.Open("Loading");
                Assert.IsNull(_ui._maskOwner);
                _ui.Back();
                Assert.IsTrue(_ui.IsShowing("Mission"));
                _ui.Close("Loading");
                _ui.Back();
                Assert.IsTrue(_lobby.IsShown);
            }

            [Test]
            public void ConsumedBackDoesNotPop()
            {
                var mission = (Panel)Complete(_ui.OpenAsync("Mission"));
                mission.HandlesBack = true;
                _ui.Back();
                Assert.IsTrue(mission.IsShown);
            }

            [Test]
            public void QueuedOpenUsesCommittedStackAndFreeRemainsIndependent()
            {
                Panel.Pending = new UniTaskCompletionSource<GameObject>();
                var first = _ui.OpenAsync("Mission");
                var second = _ui.OpenAsync("Ranking");
                Assert.AreEqual(UniTaskStatus.Pending, second.Status);
                _ui.Open("Loading");
                Assert.IsTrue(Complete(_ui.CloseAsync("Loading")));
                Panel.Pending.TrySetResult(CreateView("Mission", null));
                Assert.IsTrue(Complete(second).IsShown);
                Assert.AreSame(Complete(first), Complete(_ui.OpenAsync(null, mode: UINavigationMode.Pop)));
            }

            [Test]
            public void CloseAllSkipsOldOpensButKeepsLaterRequests()
            {
                Panel.Pending = new UniTaskCompletionSource<GameObject>();
                var first = _ui.OpenAsync("Mission");
                var queued = _ui.OpenAsync("Ranking");
                var clear = _ui.CloseAllAsync();
                _ui.Open("Lobby");
                Panel.Pending.TrySetResult(CreateView("Mission", null));
                Assert.IsNull(Complete(first));
                Assert.IsNull(Complete(queued));
                Assert.IsTrue(Complete(clear));
                Assert.IsTrue(_ui.IsShowing("Lobby"));
                foreach (var registration in _ui._registrations.Values)
                    Assert.AreSame(registration.GUIName == "Lobby" ? _lobby : null, registration.ActiveSingleton?.Module);
            }

            [Test]
            public void LoadFailureReleasesReservationAndAllowsRetry()
            {
                Panel.Pending = new UniTaskCompletionSource<GameObject>();
                var first = _ui.OpenAsync("Mission");
                var queued = _ui.OpenAsync("Ranking");
                Panel.Pending.TrySetResult(null);
                Assert.IsNull(Complete(first));
                Assert.IsTrue(Complete(queued).IsShown);
                Panel.Pending = null;
                Assert.IsTrue(Complete(_ui.OpenAsync("Mission")).IsShown);
            }

            [Test]
            public void OnShowCanCloseItsOwnEntry()
            {
                Panel.OnOpened = panel => _ui.Close(panel);
                _ui.Open("Mission");
                Assert.IsTrue(_lobby.IsShown);
                Assert.IsNull(_ui._registrations["Mission"].ActiveSingleton);
            }

            [Test]
            public void FailedTabKeepsPreviousChildAndCanRetry()
            {
                Assert.IsTrue(Complete(_lobby.SwitchAsync<FirstTab>()));
                ISubUIModule first = _lobby.SubModules[0];
                Child.Pending = new UniTaskCompletionSource<GameObject>();
                var change = _lobby.SwitchAsync<SecondTab>();
                Assert.IsTrue(first.IsShown);
                Child.Pending.TrySetResult(null);
                Assert.IsFalse(Complete(change));
                Assert.IsTrue(first.IsShown);
                Assert.AreEqual(1, _lobby.SubModules.Count);

                Child.Pending = null;
                Assert.IsTrue(Complete(_lobby.SwitchAsync<SecondTab>()));
                Assert.IsFalse(first.IsShown);
                Assert.IsTrue(_lobby.SubModules[1].IsShown);
            }

            [Test]
            public void LateTabLoadCannotOverrideNewSelection()
            {
                Child.Pending = new UniTaskCompletionSource<GameObject>();
                var slow = _lobby.SwitchAsync<FirstTab>();
                var pending = Child.Pending;
                Child.Pending = null;
                Assert.IsTrue(Complete(_lobby.SwitchAsync<SecondTab>()));
                pending.TrySetResult(CreateView("Late", null));
                Assert.IsFalse(Complete(slow));
                Assert.AreEqual(1, _lobby.SubModules.Count);
                Assert.IsInstanceOf<SecondTab>(_lobby.SubModules[0]);
                Assert.IsTrue(_lobby.SubModules[0].IsShown);
            }

            [Test]
            public void DebugRowsTrackLoadingAndPooledInstances()
            {
                Panel.Pending = new UniTaskCompletionSource<GameObject>();
                _ui.Open("Mission");
                _ui.Open("Ranking");
                var rows = new List<(string Label, string Value)>();
                _ui.CollectDebugRows(rows);
                Assert.IsTrue(rows.Exists(row => row.Label.Contains("Mission") && row.Value.Contains("Loading")));
                Assert.IsTrue(rows.Exists(row => row.Label.Contains("Ranking") && row.Value.Contains("Queued")));
                Assert.IsFalse(rows.Exists(row => row.Label == "Untracked instance"));

                Panel.Pending.TrySetResult(CreateView("Mission", null));
                _ui.Back();
                rows.Clear();
                _ui.CollectDebugRows(rows);
                Assert.IsTrue(rows.Exists(row => row.Label == "Ranking" && row.Value == "Retained"));
                _ui.ClearIdlePool();
                Assert.IsTrue(_ui.IsShowing("Mission"));
                foreach (var registration in _ui._registrations.Values)
                    Assert.IsEmpty(registration.IdleModules);
            }

            [Test]
            public void UnblockingRestoresOriginalCanvasGroupSettings()
            {
                var group = ((IUIModule)_lobby).ViewTransform.gameObject.AddComponent<CanvasGroup>();
                group.interactable = false;
                _ui.Open("Detail");
                Assert.IsFalse(group.blocksRaycasts);
                _ui.Back();
                Assert.IsTrue(group.blocksRaycasts);
                Assert.IsFalse(group.interactable);
            }

            [Test]
            public void ClosingLoadingOverlayDiscardsLateResultAndAllowsReopen()
            {
                Panel.PendingAddress = "Loading";
                Panel.Pending = new UniTaskCompletionSource<GameObject>();
                var opening = _ui.OpenAsync("Loading");
                Assert.IsTrue(Complete(_ui.CloseAsync("Loading")));
                Panel.Pending.TrySetResult(CreateView("LateOverlay", null));
                Assert.IsNull(Complete(opening));
                Assert.IsFalse(_ui.IsShowing("Loading"));
                Assert.IsNull(_ui.BlockingOverlay);

                Panel.Pending = null;
                Assert.IsTrue(Complete(_ui.OpenAsync("Loading")).IsShown);
            }

            [Test]
            public void ReusedPageRestoresInputAndListeners()
            {
                IUIModule mission = Complete(_ui.OpenAsync("Mission"));
                _ui.Back();
                Assert.IsFalse(mission.IsListening);
                Assert.IsTrue(mission.IsInputBlocked);
                Assert.AreSame(mission, Complete(_ui.OpenAsync("Mission")));
                Assert.IsTrue(mission.IsListening);
                Assert.IsFalse(mission.IsInputBlocked);
                Assert.IsTrue(mission.ViewTransform.GetComponent<CanvasGroup>().blocksRaycasts);
            }

            [Test]
            public void ReplaceInheritsReturnEntryAndReusesExistingSingleton()
            {
                long lobbyId = _ui._navigationEntries[0].Id;
                _ui.Open("Mission");
                _ui.Open("Detail", returnEntryId: lobbyId);
                _ui.Open("Ranking", mode: UINavigationMode.Replace);
                Assert.AreEqual(3, _ui._navigationEntries.Count);
                Assert.IsFalse(_ui.IsShowing("Detail"));
                _ui.Back();
                Assert.IsTrue(_lobby.IsShown);
                Assert.AreEqual(1, _ui._navigationEntries.Count);

                IUIModule mission = Complete(_ui.OpenAsync("Mission"));
                _ui.Open("Ranking");
                Assert.AreSame(mission, Complete(_ui.OpenAsync("Mission", mode: UINavigationMode.Replace)));
                Assert.AreEqual(2, _ui._navigationEntries.Count);
            }

            [Test]
            public void SwitchAndResetKeepOnlyLatestBaseAndTarget()
            {
                _ui.RegisterModule<Panel>("Login", UILayerType.Base);
                IUIModule login = Complete(_ui.OpenAsync("Login"));
                _ui.Open("Mission");
                _ui.Open("Detail");
                Assert.IsNull(Complete(_ui.OpenAsync("Detail", mode: UINavigationMode.Switch)));
                Assert.IsTrue(_ui.IsShowing("Detail"));
                _ui.Open("Ranking", mode: UINavigationMode.Switch);
                Assert.AreEqual(2, _ui._navigationEntries.Count);
                Assert.AreSame(login, _ui._navigationEntries[0].Module);
                _ui.Open("Detail", mode: UINavigationMode.Reset);
                Assert.AreEqual(2, _ui._navigationEntries.Count);
                Assert.IsTrue(login.IsShown);
                Assert.IsTrue(_ui.IsShowing("Detail"));
                _ui.Open("Lobby");
                Assert.AreEqual(1, _ui._navigationEntries.Count);
            }

            [Test]
            public void OnlyVisibleLayersCanHidePreviousPages()
            {
                _ui.RegisterModule<Panel>("Cover", UILayerType.Popup, coverMode: UICoverMode.HidePrevious);
                _ui.RegisterModule<Panel>("Page", UILayerType.Middle);
                _ui.Open("Cover");
                Assert.IsFalse(_lobby.IsShown);
                _ui.Open("Page");
                Assert.IsTrue(_lobby.IsShown);
                Assert.IsFalse(_ui.IsShowing("Cover"));
                _ui.Open("Detail");
                Assert.IsTrue(_ui.IsShowing("Page"));
                _ui.Open("Cover");
                Assert.IsFalse(_lobby.IsShown);
                Assert.IsFalse(_ui.IsShowing("Page"));
                Assert.IsTrue(_ui.IsShowing("Cover"));
            }

            [Test]
            public void PopToDistinguishesInstancesAndIgnoresUnknownIds()
            {
                IUIModule first = Complete(_ui.OpenAsync("Detail"));
                long id = _ui._navigationEntries[^1].Id;
                IUIModule second = Complete(_ui.OpenAsync("Detail"));
                _ui.Open("Ranking");
                Assert.AreSame(second, Complete(_ui.OpenAsync("Detail", mode: UINavigationMode.PopTo)));
                Assert.IsNull(Complete(_ui.OpenAsync(null, mode: UINavigationMode.PopTo, returnEntryId: -1)));
                Assert.IsTrue(second.IsShown);
                Assert.AreSame(first, Complete(_ui.OpenAsync(null, mode: UINavigationMode.PopTo, returnEntryId: id)));
                Assert.IsTrue(second.IsDestroyed);
            }

            [Test]
            public void FailedRefreshRestoresDataAndPreviousStack()
            {
                var mission = (Panel)Complete(_ui.OpenAsync("Mission", 42));
                var ranking = (Panel)Complete(_ui.OpenAsync("Ranking"));
                Assert.Throws<InvalidOperationException>(() => Complete(_ui.OpenAsync("Mission", -1)));
                Assert.AreEqual(0, ranking.ResumeCount);
                Assert.IsFalse(mission.IsShown);
                Assert.AreEqual(42, mission.Data);
                Assert.IsTrue(_ui.IsShowing("Ranking"));
                _ui.Back();
                Assert.IsTrue(mission.IsListening);
                Assert.AreEqual(42, mission.Data);
            }

            [Test]
            public void CloseByNameRemovesOnlyLastThenCloseAllRemovesRemainingMatches()
            {
                IUIModule first = Complete(_ui.OpenAsync("Detail"));
                IUIModule second = Complete(_ui.OpenAsync("Detail"));
                _ui.Close("Detail");
                Assert.IsTrue(second.IsDestroyed);
                Assert.IsTrue(first.IsShown);
                _ui.Open("Detail");
                _ui.CloseAll("Detail");
                Assert.IsTrue(first.IsDestroyed);
                Assert.AreEqual(1, _ui._navigationEntries.Count);
                IUIModule overlay = Complete(_ui.OpenAsync("Loading"));
                Assert.IsTrue(Complete(_ui.CloseAsync(overlay)));
                Assert.IsFalse(overlay.IsShown);
            }

            [Test]
            public void DisposingParentDiscardsPendingTab()
            {
                Child.Pending = new UniTaskCompletionSource<GameObject>();
                var switching = _lobby.SwitchAsync<FirstTab>();
                var pending = (FirstTab)_lobby.SubModules[0];
                Assert.IsTrue(pending.IsLoading);
                _ui.Close(_lobby, shouldPlayExitAnim: false);
                _ui.ClearIdlePool();
                Child.Pending.TrySetResult(CreateView("Late", null));
                Assert.IsFalse(Complete(switching));
                Assert.IsTrue(pending.IsDestroyed);
                Assert.IsFalse(pending.IsLoading);
                Assert.IsFalse(pending.IsListening);
                Assert.IsNull(_lobby.SubModules);
            }

            [Test]
            public void FailedShowResumesSuspendedPageAndReleasesSingleton()
            {
                Panel.OnOpened = _ => throw new InvalidOperationException();
                Assert.Throws<InvalidOperationException>(() => Complete(_ui.OpenAsync("Mission")));
                Assert.IsTrue(_lobby.IsShown);
                Assert.IsTrue(_lobby.IsListening);
                Assert.IsFalse(((IUIModule)_lobby).IsInputBlocked);
                foreach (var registration in _ui._registrations.Values)
                    Assert.AreSame(registration.GUIName == "Lobby" ? _lobby : null, registration.ActiveSingleton?.Module);
                Panel.OnOpened = null;
                Assert.IsTrue(Complete(_ui.OpenAsync("Mission")).IsShown);
            }

            [Test]
            public void CloseAllFiltersStackAndFreeInstancesTogether()
            {
                IUIModule page = Complete(_ui.OpenAsync("Detail"));
                IUIModule overlay = Complete(_ui.OpenAsync("Detail", mode: UINavigationMode.Free));
                IUIModule loading = Complete(_ui.OpenAsync("Loading"));
                Assert.IsTrue(Complete(_ui.CloseAllAsync("Detail")));
                Assert.IsTrue(page.IsDestroyed);
                Assert.IsTrue(overlay.IsDestroyed);
                Assert.IsTrue(loading.IsShown);
                Assert.IsTrue(_lobby.IsShown);

                Assert.IsTrue(Complete(_ui.CloseAllAsync()));
                Assert.IsTrue(loading.IsShown);
                Assert.IsTrue(Complete(_ui.CloseAllAsync(shouldIncludeFree: true)));
                Assert.IsFalse(loading.IsShown);
                Assert.IsEmpty(_ui._freeEntries);
            }

            [Test]
            public void ReinitializingManagerIgnoresOldOverlayLoad()
            {
                Panel.PendingAddress = "Loading";
                var pending = Panel.Pending = new UniTaskCompletionSource<GameObject>();
                var previous = _ui.OpenAsync("Loading");
                _ui.OnRelease();

                _ui._layers.BindUiRoot(_root);
                _ui.InitializeNavigation();
                _ui.RegisterModule<Panel>("Loading", UILayerType.Loading, navigationMode: UINavigationMode.Free);
                Panel.Pending = null;
                IUIModule current = Complete(_ui.OpenAsync("Loading"));
                pending.TrySetResult(CreateView("Late", null));

                Assert.IsNull(Complete(previous));
                Assert.AreSame(current, _ui.BlockingOverlay.Module);
                Assert.AreEqual(1, _ui._freeEntries.Count);
                Assert.IsTrue(current.IsShown);
            }

            [Test]
            public void RejectedEntryRemainsPooledAndCanRetry()
            {
                var mission = (Panel)Complete(_ui.OpenAsync("Mission"));
                _ui.Back();
                mission.CanEnter = false;
                Assert.IsNull(Complete(_ui.OpenAsync("Mission")));
                Assert.IsFalse(mission.IsDestroyed);
                Assert.IsTrue(_lobby.IsShown);
                Assert.IsNull(_ui._registrations["Mission"].ActiveSingleton);
                mission.CanEnter = true;
                Assert.AreSame(mission, Complete(_ui.OpenAsync("Mission")));
            }

            [Test]
            public void ConcurrentOverlayOpensShareLoadAndApplyLatestData()
            {
                Panel.PendingAddress = "Loading";
                Panel.Pending = new UniTaskCompletionSource<GameObject>();
                var first = _ui.OpenAsync("Loading", 1);
                var second = _ui.OpenAsync("Loading", 2);
                Assert.AreEqual(UniTaskStatus.Pending, second.Status);
                Panel.Pending.TrySetResult(CreateView("Loading", null));
                var overlay = (Panel)Complete(first);
                Assert.AreSame(overlay, Complete(second));
                Assert.AreEqual(2, overlay.Data);
                Assert.AreEqual(1, overlay.ShowCount);
                Assert.IsTrue(Complete(_ui.CloseAsync(overlay)));
                Assert.IsFalse(_ui.IsShowing("Loading"));
                Assert.IsNull(_ui.BlockingOverlay);
            }

            [Test]
            public void SuspendedParentRestoresOnlyTheSelectedTab()
            {
                Assert.IsTrue(Complete(_lobby.SwitchAsync<FirstTab>()));
                Assert.IsTrue(Complete(_lobby.SwitchAsync<SecondTab>()));
                var first = (FirstTab)_lobby.SubModules[0];
                var second = (SecondTab)_lobby.SubModules[1];
                _ui.Open("Mission");
                Assert.IsFalse(first.IsListening);
                Assert.IsFalse(second.IsListening);
                _ui.Back();
                Assert.IsFalse(first.IsShown);
                Assert.IsFalse(first.IsListening);
                Assert.IsTrue(second.IsShown);
                Assert.IsTrue(second.IsListening);
            }

            [Test]
            public void TabLoadedWhileParentIsSuspendedWaitsForResume()
            {
                Child.Pending = new UniTaskCompletionSource<GameObject>();
                var change = _lobby.SwitchAsync<FirstTab>();
                _ui.Open("Mission");
                Child.Pending.TrySetResult(CreateView("Late", null));

                Assert.IsTrue(Complete(change));
                var tab = (FirstTab)_lobby.SubModules[0];
                Assert.IsFalse(tab.IsShown);
                Assert.IsFalse(tab.IsListening);

                _ui.Back();
                Assert.IsTrue(tab.IsShown);
                Assert.IsTrue(tab.IsListening);
            }

            [Test]
            public void GuiBindsComponentsOncePerRoot()
            {
                var gui = new TestGUI();
                var first = CreateView("First", _root.transform);
                var second = CreateView("Second", _root.transform);
                var main = CreateView("Main", second.transform);

                gui.Bind(first.transform);
                gui.Bind(first.transform);
                Assert.AreEqual(1, gui.BindCount);
                Assert.IsNull(gui.Main);

                gui.Bind(second.transform);
                Assert.AreEqual(2, gui.BindCount);
                Assert.AreSame(main.transform, gui.Main);
                Assert.AreSame(second, gui.GameObject);
            }

            private static T Complete<T>(UniTask<T> task)
            {
                Assert.IsTrue(task.GetAwaiter().IsCompleted);
                return task.GetAwaiter().GetResult();
            }

            private static GameObject CreateView(string name, Transform parent)
            {
                var view = new GameObject(name, typeof(RectTransform));
                view.transform.SetParent(parent, false);
                return view;
            }

            private sealed class TestGUI : BaseGUI
            {
                public int BindCount { get; private set; }

                protected override void FindComponents()
                {
                    BindCount++;
                }
            }

            private abstract class Child : SubUIModule<TestGUI>
            {
                public static UniTaskCompletionSource<GameObject> Pending;

                protected override UniTask<GameObject> InstantiateViewAsync(string address, Transform parent)
                {
                    if (Pending != null)
                        return Pending.Task;

                    return UniTask.FromResult(CreateView(address, parent));
                }
            }

            private sealed class FirstTab : Child { }
            private sealed class SecondTab : Child { }

            private sealed class Panel : BaseUIModule<TestGUI>, IShowHandler<int>
            {
                public static UniTaskCompletionSource<GameObject> Pending;
                public static string PendingAddress = "Mission";
                public static Action<Panel> OnOpened;
                private readonly string _name;

                public int Data { get; private set; }
                public int ShowCount { get; private set; }
                public int SuspendCount { get; private set; }
                public int ResumeCount { get; private set; }
                public int DataOnResume { get; private set; }
                public int ReShowCount { get; private set; }
                public int HideCount { get; private set; }
                public bool CanEnter { get; set; } = true;
                public bool HandlesBack { get; set; }
                public override float AutoDestroyTime => _name == "Detail" ? 0f : -1f;
                protected override bool HasBackMask => _name == "Detail";
                protected override bool BlocksInputBelow => HasBackMask || _name == "Loading";

                public Panel(string guiName) : base(guiName)
                {
                    _name = guiName;
                }

                protected override UniTask<GameObject> InstantiateViewAsync(string address, Transform parent)
                {
                    if (address == PendingAddress && Pending != null)
                        return Pending.Task;

                    return UniTask.FromResult(CreateView(address, parent));
                }

                public void OnShowData(int data)
                {
                    Data = data;
                }

                protected override void OnReShow()
                {
                    ReShowCount++;
                    if (Data < 0)
                        throw new InvalidOperationException();
                }

                protected override void OnShow()
                {
                    ShowCount++;
                    OnOpened?.Invoke(this);
                }

                protected override void OnSuspend()
                {
                    SuspendCount++;
                }

                protected override void OnResume()
                {
                    ResumeCount++;
                    DataOnResume = Data;
                }

                protected override void OnHide()
                {
                    HideCount++;
                }

                public async UniTask<bool> SwitchAsync<T>() where T : class, ISubUIModule, new()
                {
                    return await SwitchSubModuleAsync<T>(typeof(T).Name, _rootGUI.Transform) == SwitchResult.Shown;
                }

                public override bool TryEnter()
                {
                    return CanEnter;
                }

                public override bool TryHandleBack()
                {
                    return HandlesBack;
                }
            }
        }
    }
}
#endif
