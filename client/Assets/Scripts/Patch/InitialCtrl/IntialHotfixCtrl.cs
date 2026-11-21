using System;
using Patch;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InitialHotfixCtrl
{
    private const string UiHotfixName = "HotfixConfirmGUI";
    private const string ExitBtnPath = "Main/Panel/BtnGroup/ExitBtn";
    private const string ConfirmBtnPath = "Main/Panel/BtnGroup/ConfirmBtn";
    private const string ExitTextPath = ExitBtnPath + "/Text";
    private const string ConfirmTextPath = ConfirmBtnPath + "/Text";
    private const string CloseBtnPath = "Main/Panel/CloseBtn";
    private const string MessagePath = "Main/Panel/Message";
    private const string TitlePath = "Main/Panel/Title";

    private GameObject _rootObj;
    private Button _exitBtn;
    private Button _closeBtn;
    private Button _confirmBtn;
    private TMP_Text _exitTxt;
    private TMP_Text _confirmTxt;
    private TMP_Text _messageTxt;
    private TMP_Text _titleTxt;
    private AssetUnload _assetUnload;
    private Action _exitAction;
    private Action _closeAction;
    private Action _confirmAction;

    public InitialHotfixCtrl()
    {
        if (InitialCtrl.UICanvas == null)
            return;

        _rootObj = InitialCtrl.UICanvas.transform.Find(UiHotfixName)?.gameObject;
        if (_rootObj == null)
            return;

        _assetUnload = _rootObj.GetComponent<AssetUnload>();
        _assetUnload?.CollectAsset(_rootObj);

        _exitBtn = _rootObj.transform.Find(ExitBtnPath)?.GetComponent<Button>();
        _confirmBtn = _rootObj.transform.Find(ConfirmBtnPath)?.GetComponent<Button>();
        _closeBtn = _rootObj.transform.Find(CloseBtnPath)?.GetComponent<Button>();
        _exitTxt = _rootObj.transform.Find(ExitTextPath)?.GetComponent<TMP_Text>();
        _confirmTxt = _rootObj.transform.Find(ConfirmTextPath)?.GetComponent<TMP_Text>();
        _messageTxt = _rootObj.transform.Find(MessagePath)?.GetComponent<TMP_Text>();
        _titleTxt = _rootObj.transform.Find(TitlePath)?.GetComponent<TMP_Text>();
        AddListeners();
        PatchBootstrapL10n.ApplyFonts(_titleTxt);
        PatchBootstrapL10n.ApplyFonts(_messageTxt);
    }

    public void ShowMessageBox(string title, string message, Action onConfirm = null,
        Action onCancel = null, Action onClose = null, string confirmButtonKey = PatchLocalizationKey.HotfixConfirmButton)
    {
        SetMessageBoxText(title, message, confirmButtonKey);

        _confirmAction = onConfirm;
        _exitAction = onCancel;
        _closeAction = onClose;

        if (_confirmBtn != null)
            _confirmBtn.gameObject.SetActive(onConfirm != null);

        if (_exitBtn != null)
            _exitBtn.gameObject.SetActive(onCancel != null);

        if (_closeBtn != null)
            _closeBtn.gameObject.SetActive(onClose != null);

        if (_rootObj != null)
            _rootObj.SetActive(true);
    }

    public void Dispose()
    {
        RemoveListeners();

        if (_assetUnload != null)
        {
            _assetUnload.UnloadAsset();
            _assetUnload = null;
        }

        if (_rootObj != null)
        {
            UnityEngine.Object.Destroy(_rootObj);
            _rootObj = null;
        }

        ClearPendingActions();
    }

    public void Release()
    {
        Dispose();
    }

    private void OnClickExitBtn()
    {
        Action action = _exitAction;
        ClearPendingActions();
        HideMessageBox();
        action?.Invoke();
    }

    private void OnClickConfirmBtn()
    {
        Action action = _confirmAction;
        ClearPendingActions();
        HideMessageBox();
        action?.Invoke();
    }

    private void OnClickCloseBtn()
    {
        Action action = _closeAction;
        ClearPendingActions();
        HideMessageBox();
        action?.Invoke();
    }

    private void HideMessageBox()
    {
        if (_rootObj != null)
            _rootObj.SetActive(false);
    }

    private void AddListeners()
    {
        if (_exitBtn != null)
            _exitBtn.onClick.AddListener(OnClickExitBtn);
        if (_closeBtn != null)
            _closeBtn.onClick.AddListener(OnClickCloseBtn);
        if (_confirmBtn != null)
            _confirmBtn.onClick.AddListener(OnClickConfirmBtn);
    }

    private void RemoveListeners()
    {
        if (_exitBtn != null)
            _exitBtn.onClick.RemoveListener(OnClickExitBtn);
        if (_closeBtn != null)
            _closeBtn.onClick.RemoveListener(OnClickCloseBtn);
        if (_confirmBtn != null)
            _confirmBtn.onClick.RemoveListener(OnClickConfirmBtn);
    }

    private void ClearPendingActions()
    {
        _exitAction = null;
        _closeAction = null;
        _confirmAction = null;
    }

    private void SetMessageBoxText(string title, string message, string confirmButtonKey)
    {
        if (_titleTxt != null)
            _titleTxt.text = title;

        if (_messageTxt != null)
            _messageTxt.text = message;

        if (_confirmTxt != null)
            _confirmTxt.text = PatchBootstrapL10n.Get(confirmButtonKey);

        if (_exitTxt != null)
            _exitTxt.text = PatchBootstrapL10n.Get(PatchLocalizationKey.HotfixViewButton);
    }
}
