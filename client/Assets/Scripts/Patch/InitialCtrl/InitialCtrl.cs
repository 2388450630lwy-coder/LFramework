using System;
using Patch;
using UnityEngine;

public static class InitialCtrl
{
    private static string _uiCanvasName = "UICanvas";
    private static GameObject _uiCanvas;
    public static GameObject UICanvas => _uiCanvas;
    private static InitialLoadCtrl _InitialLoadCtrl;
    private static InitialHotfixCtrl _InitialHotfixCtrl;

    public static void Initialize()
    {
        _uiCanvas = GameObject.Find(_uiCanvasName);
        _InitialLoadCtrl = new InitialLoadCtrl();
        _InitialHotfixCtrl = new InitialHotfixCtrl();
    }

    public static void SetProgress(float progress)
    {
        _InitialLoadCtrl?.SetProgress(progress);
    }

    public static void SetLoadTitle(string text)
    {
        _InitialLoadCtrl?.SetLoadTitle(text);
    }

    public static void ResetLoading()
    {
        _InitialLoadCtrl?.ResetLoading();
    }

    public static void ShowMessageBox(string title, string message, Action onConfirm = null,
        Action onCancel = null, Action onClose = null, string confirmButtonKey = PatchLocalizationKey.HotfixConfirmButton)
    {
        _InitialHotfixCtrl?.ShowMessageBox(title, message, onConfirm, onCancel, onClose, confirmButtonKey);
    }

    public static void OnUpdate()
    {
        _InitialLoadCtrl?.Update();
    }

    public static void Dispose()
    {
        PatchBootstrapL10n.ReleaseFonts();
        _InitialLoadCtrl?.Release();
        _InitialHotfixCtrl?.Release();
        _InitialLoadCtrl = null;
        _InitialHotfixCtrl = null;
    }

    public static void OnRelease()
    {
        Dispose();
    }
}