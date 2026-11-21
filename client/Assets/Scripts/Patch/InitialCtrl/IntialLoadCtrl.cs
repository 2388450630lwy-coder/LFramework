using Patch;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InitialLoadCtrl
{
    private const string UiLoadName = "HotfixLoadingGUI";
    private const string SliderPath = "Main/Progress/Slider";
    private const string ProgressTitlePath = "Main/Progress/ProgressTitle";
    private const string ProgressTextPath = "Main/Progress/ProgressText";
    private const float ProgressCompleteThreshold = 0.95f;
    private const float ProgressSnapEpsilon = 0.001f;
    private const float ProgressLerpFactor = 0.1f;
    private const string ZeroProgressText = "0%";
    private const string CompleteProgressText = "100%";

    private GameObject _rootObj;
    private Slider _slider;
    private TMP_Text _title;
    private TMP_Text _text;
    private float _origProgress;
    private float _targetProgress;
    private bool _isChange;
    private AssetUnload _assetUnload;

    public InitialLoadCtrl()
    {
        if (InitialCtrl.UICanvas == null)
            return;

        _rootObj = InitialCtrl.UICanvas.transform.Find(UiLoadName)?.gameObject;
        if (_rootObj == null)
            return;

        _assetUnload = _rootObj.GetComponent<AssetUnload>();
        _assetUnload?.CollectAsset(_rootObj);

        _slider = _rootObj.transform.Find(SliderPath)?.GetComponent<Slider>();
        _title = _rootObj.transform.Find(ProgressTitlePath)?.GetComponent<TMP_Text>();
        _text = _rootObj.transform.Find(ProgressTextPath)?.GetComponent<TMP_Text>();
        PatchBootstrapL10n.ApplyFonts(_title);
        PatchBootstrapL10n.ApplyFonts(_text);
    }

    public void Update()
    {
        if (_slider == null || _text == null || !_isChange)
            return;

        _origProgress = Mathf.Lerp(_origProgress, _targetProgress, ProgressLerpFactor);
        if (_targetProgress >= 1f && _origProgress >= ProgressCompleteThreshold)
        {
            _origProgress = 1f;
            _isChange = false;
        }
        else if (Mathf.Abs(_targetProgress - _origProgress) <= ProgressSnapEpsilon)
        {
            _origProgress = _targetProgress;
            _isChange = false;
        }

        _slider.value = _origProgress;
        if (_origProgress >= 1f)
            _text.SetText(CompleteProgressText);
        else
            _text.SetText("{0:2}%", _origProgress * 100f);
    }

    public void ResetLoading()
    {
        _isChange = false;
        _targetProgress = 0f;
        _origProgress = 0f;

        if (_slider != null)
            _slider.value = 0f;

        if (_text != null)
            _text.SetText(ZeroProgressText);
    }

    public void SetProgress(float progress)
    {
        float clampedProgress = Mathf.Clamp01(progress);
        if (clampedProgress < _origProgress)
        {
            _origProgress = clampedProgress;
            if (_slider != null)
                _slider.value = clampedProgress;
        }

        _targetProgress = clampedProgress;
        _isChange = true;
    }

    public void SetLoadTitle(string text)
    {
        if (_title == null)
            return;

        _title.SetText(text);
    }

    public void Dispose()
    {
        if (_assetUnload != null)
        {
            _assetUnload.UnloadAsset();
            _assetUnload = null;
        }

        if (_rootObj != null)
        {
            Object.Destroy(_rootObj);
            _rootObj = null;
        }

        _slider = null;
        _title = null;
        _text = null;
    }

    public void Release()
    {
        Dispose();
    }
}
