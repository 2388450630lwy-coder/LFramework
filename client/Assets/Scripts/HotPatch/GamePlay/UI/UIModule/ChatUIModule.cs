using Game.Core;
using Game.Core.UI.Module;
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

        public ChatUIModule(string guiName) : base(guiName)
        {
        }

        protected override void OnInit()
        {
            _rootGUI.LoopListView2MessageList.InitListView(SampleMessages.Length, OnGetMessageItem);
        }

        protected override void OnShow()
        {
            RefreshTabs();
            _rootGUI.LoopListView2MessageList.ResetToTop();
        }

        protected override void AddShowEventListener()
        {
            _rootGUI.BtnBack.SetClick(Hide);
            _rootGUI.BtnSend.SetClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.BtnEmoji.SetClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.UITabControlTabs.AddSelectListener(OnTabSelected);
            _rootGUI.InputInputMessage.onSubmit.AddListener(OnSubmitMessage);
        }

        protected override void RemoveShowEventListener()
        {
            _rootGUI.BtnBack.RemoveClick(Hide);
            _rootGUI.BtnSend.RemoveClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.BtnEmoji.RemoveClick(ToastHelper.ShowFeatureUnavailable);
            _rootGUI.UITabControlTabs.RemoveSelectListener(OnTabSelected);
            _rootGUI.InputInputMessage.onSubmit.RemoveListener(OnSubmitMessage);
        }

        private void RefreshTabs()
        {
            _rootGUI.SimpleListViewTabs.SetListDataSource<LocalizedTabRenderer, string>(ChatTabKeys);
            _rootGUI.UITabControlTabs.RefreshTabs(false);
            _rootGUI.UITabControlTabs.SelectTab(0, isCall: false);
        }

        private void OnTabSelected(UITab tab)
        {
            _rootGUI.LoopListView2MessageList.ResetToTop();
        }

        private LoopListViewItem2 OnGetMessageItem(LoopListView2 list, int itemIndex)
        {
            LoopListViewItem2 item = list.NewListViewItem(MessageItemName);
            RectTransform itemTransform = item.CachedRectTransform;
            if (!item.IsInitHandlerCalled)
            {
                Button claim = itemTransform.FindComponent<Button>("Reward/BubbleFrame02Blue/GameObject/Claim");
                claim.SetClick(ToastHelper.ShowFeatureUnavailable);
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
                ToastHelper.ShowFeatureUnavailable();
        }
    }
}
