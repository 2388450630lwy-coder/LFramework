using System.Collections.Generic;
using Game.Core;
using Game.Core.UI.Module;
using Game.Core.UI.SimpleListView;
using SuperScrollView;
using TMPro;
using UIComponents;
using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI
{
    public class ChatUIModule : BaseUIModule<ChatGUI>
    {
        private enum MessageKind
        {
            Received,
            Sent,
            Reward,
            JoinNotice,
            NewMessage,
            Date,
        }

        private const string MessageItemName = "MessageItem";
        private const string ActiveConversationText = "Congrats. How active are you?";

        private static readonly string[] ChatTabKeys =
        {
            "ui.common.global",
            "ui.lobby.clan",
        };

        private static readonly (MessageKind Kind, string Sender, string Time, string Text, string Profile)[]
            SampleMessages =
            {
                (MessageKind.Received, "fantayhero", "AM 08:30", "I am looking for friendly brawls",
                    "ProfileFrame01BorderDecoMint"),
                (MessageKind.Sent, "Layerlab", "AM 08:36", "I looking friends add me!", null),
                (MessageKind.Date, null, null, null, null),
                (MessageKind.NewMessage, null, null, null, null),
                (MessageKind.JoinNotice, null, null, null, null),
                (MessageKind.Received, "Dragon", "1min ago", ActiveConversationText, "ProfileFrame01Empty"),
                (MessageKind.Received, "SuperKing", "1min ago", ActiveConversationText, "ProfileFrame01BorderDecoRed"),
                (MessageKind.Reward, null, null, null, null),
                (MessageKind.Sent, "Layerlab", "AM 08:36", "Text", null),
            };

        public ChatUIModule(string moduleName) : base(moduleName)
        {
        }

        protected override void OnInit()
        {
            rootGUI.SimpleListViewTabs.SetListRenderer<ChatTabRenderer>();
            rootGUI.LoopListView2MessageList.InitListView(SampleMessages.Length, OnGetMessageItem);
        }

        protected override void OnShow()
        {
            AddEventListeners();
            RefreshTabs();
            ResetMessageList();
        }

        protected override void OnHide()
        {
            RemoveEventListeners();
        }

        protected override void OnDispose()
        {
            RemoveEventListeners();
        }

        private void AddEventListeners()
        {
            rootGUI.BtnBack.SetClick(Hide);
            rootGUI.BtnSend.SetClick(OnClickUnavailable);
            rootGUI.BtnEmoji.SetClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
            rootGUI.InputInputMessage.onSubmit.AddListener(OnSubmitMessage);
        }

        private void RemoveEventListeners()
        {
            rootGUI.BtnBack.RemoveClick(Hide);
            rootGUI.BtnSend.RemoveClick(OnClickUnavailable);
            rootGUI.BtnEmoji.RemoveClick(OnClickUnavailable);
            rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
            rootGUI.InputInputMessage.onSubmit.RemoveListener(OnSubmitMessage);
        }

        private void RefreshTabs()
        {
            rootGUI.SimpleListViewTabs.SetListDataSource(new List<string>(ChatTabKeys));
            rootGUI.UITabControlTabs.RefreshTabs(false);
            rootGUI.UITabControlTabs.SelectTab(0, isCall: false);
        }

        private void OnTabSelected(UITab tab)
        {
            ResetMessageList();
        }

        private void ResetMessageList()
        {
            LoopListView2 list = rootGUI.LoopListView2MessageList;
            list.ResetListView();
            list.MovePanelToItemIndex(0, 0f);
        }

        private LoopListViewItem2 OnGetMessageItem(LoopListView2 list, int itemIndex)
        {
            LoopListViewItem2 item = list.NewListViewItem(MessageItemName);
            RectTransform itemTransform = item.CachedRectTransform;
            if (!item.IsInitHandlerCalled)
            {
                Button claim = itemTransform.FindComponent<Button>("Reward/BubbleFrame02Blue/GameObject/Claim");
                claim.SetClick(OnClickUnavailable);
                item.IsInitHandlerCalled = true;
            }

            var message = SampleMessages[itemIndex];
            Transform activeVariant = itemTransform.Find(message.Kind.ToString());
            foreach (Transform variant in itemTransform)
                variant.gameObject.SetActive(variant == activeVariant);

            if (message.Kind is MessageKind.Received or MessageKind.Sent)
            {
                activeVariant.FindComponent<TMP_Text>("NameTime/TextName").text = message.Sender;
                activeVariant.FindComponent<TMP_Text>("NameTime/TextTime").text = message.Time;
                activeVariant.FindComponent<TMP_Text>("Bubble/Label").text = message.Text;
            }

            if (message.Kind == MessageKind.Received)
            {
                foreach (Transform profile in activeVariant.Find("Profile"))
                    profile.gameObject.SetActive(profile.name == message.Profile);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(itemTransform);
            return item;
        }

        private void OnSubmitMessage(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
                OnClickUnavailable();
        }

        private void OnClickUnavailable()
        {
            ToastHelper.InfoKey("ui.common.feature_unavailable");
        }

        private sealed class ChatTabRenderer : SimpleListView.BaseItemRenderer
        {
            private LocalizeText _selectedLabel;
            private LocalizeText _normalLabel;

            protected override void OnInit()
            {
                _selectedLabel = Transform.FindComponent<LocalizeText>("Selected/Label");
                _normalLabel = Transform.FindComponent<LocalizeText>("Normal/Label");
            }

            public override void Render(object data, int index)
            {
                if (data is not string key)
                    return;

                _selectedLabel.SetKey(key, _selectedLabel.isActiveAndEnabled);
                _normalLabel.SetKey(key, _normalLabel.isActiveAndEnabled);
            }
        }
    }
}
