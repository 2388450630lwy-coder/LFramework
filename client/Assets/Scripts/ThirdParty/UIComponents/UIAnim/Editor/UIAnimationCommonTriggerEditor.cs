using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UIComponents;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimationCommonTrigger))]
    public partial class UIAnimationCommonTriggerEditor : UnityEditor.Editor
    {
        private const string SimulateRootName = "UIAnimSimulateRoot";

        private static GameObject _uiAnimSimulateRootObj;

        private UIAnimationCommonTrigger _commonTrigger;
        private bool _isEditorUpdateHooked;

        private readonly List<UIAnimationCommonTrigger.UIAnimTrigger_UIAnim> _delayedUiAnimList = new();
        private double _uiAnimStartTime;

        private readonly Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim, AnimationClip> _unityAnimClips = new();
        private double _previousAnimationSampleTime;
        private float _animationElapsedTime;
        private float _maxAnimationTime;
        private bool _isPlayingUnityAnim;

        private bool _isPlayingFx;
        private float _maxFxTime;
        private double _previousFxSampleTime;
        private float _fxElapsedTime;
        private readonly Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_FxObject, List<ParticleSystem>> _fxParticles = new();
        private readonly Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_FxObject, List<Animation>> _fxAnimations = new();

        private void OnEnable()
        {
            ClearAllEditorAnims();
            _commonTrigger = target as UIAnimationCommonTrigger;
            CacheInspectorProperties();
            if (_commonTrigger?.TriggerList == null)
                return;

            foreach (var trigger in _commonTrigger.TriggerList)
            {
                if (trigger == null)
                    continue;

                trigger.OnTypeChange = OnTriggerTypeChange;
                trigger.OnPreview = OnTriggerPreviewClicked;
                trigger.OnReset = OnTriggerResetClicked;
                trigger.OnFinish = OnTriggerFinishClicked;
            }
        }

        private void OnDisable()
        {
            ClearAllEditorAnims();
            _commonTrigger = target as UIAnimationCommonTrigger;
            if (_commonTrigger?.TriggerList != null)
            {
                foreach (var trigger in _commonTrigger.TriggerList)
                {
                    if (trigger == null)
                        continue;

                    trigger.OnTypeChange = null;
                    trigger.OnPreview = null;
                    trigger.OnReset = null;
                    trigger.OnFinish = null;
                }
            }

            UnhookEditorUpdate();
            if (_uiAnimSimulateRootObj != null)
                GameObject.DestroyImmediate(_uiAnimSimulateRootObj);

            if (AnimationMode.InAnimationMode())
                AnimationMode.StopAnimationMode();

            ClearInspectorListCache();
        }

        public override void OnInspectorGUI()
        {
            if (serializedObject == null || target == null || Event.current == null)
                return;

            serializedObject.Update();
            DrawCustomInspector();
            serializedObject.ApplyModifiedProperties();
            WireInspectorAfterDraw();
        }

        private void HookEditorUpdate()
        {
            if (_isEditorUpdateHooked || Application.isPlaying)
                return;

            EditorApplication.update += EditorUpdate;
            _isEditorUpdateHooked = true;
        }

        private void UnhookEditorUpdate()
        {
            if (!_isEditorUpdateHooked)
                return;

            EditorApplication.update -= EditorUpdate;
            _isEditorUpdateHooked = false;
        }

        private void TryUnhookEditorUpdateAfterPreview()
        {
            if (_isPlayingUnityAnim || _isPlayingFx || _delayedUiAnimList.Count > 0)
                return;

            UnhookEditorUpdate();
        }

        private void OnTriggerPreviewClicked(UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            Debug.Log("Preview animation: " + trigger.triggerType);
            if (Application.isPlaying)
            {
                _commonTrigger.PlayOneTriggerEvent(trigger);
                return;
            }

            OnTriggerResetClicked(trigger);
            PreviewEditorUiAnims(trigger);
            PreviewEditorUnityAnims(trigger);
            PreviewEditorFx(trigger);
        }

        private void OnTriggerResetClicked(UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            if (Application.isPlaying)
            {
                _commonTrigger.ResetOneTriggerEvent(trigger);
                return;
            }

            ClearAllEditorAnims();
            StopTriggerCommon(trigger, true);
        }

        private void OnTriggerFinishClicked(UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            if (Application.isPlaying)
            {
                _commonTrigger.FinishOneTriggerEvent(trigger);
                return;
            }

            ClearAllEditorAnims();
            StopTriggerCommon(trigger, false);
        }

        private void OnTriggerTypeChange(UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            if (trigger.triggerType != CommonTriggerType.OnClick)
                return;

            MaskableGraphic graphic = _commonTrigger.GetComponent<MaskableGraphic>();
            if (graphic != null)
                return;

            bool shouldAddGraphic = EditorUtility.DisplayDialog("Hint",
                "Click events require a Graphic. Add one?", "OK", "Cancel");
            if (shouldAddGraphic)
                _commonTrigger.gameObject.AddComponent<UIImage>();
            else
                trigger.triggerType = CommonTriggerType.OnEnable;
        }

        private void ClearAllEditorAnims()
        {
            ClearSimulateRoot();
            _delayedUiAnimList.Clear();
            _isPlayingUnityAnim = false;
            _unityAnimClips.Clear();
            _isPlayingFx = false;
            _fxParticles.Clear();
            _fxAnimations.Clear();
            TryUnhookEditorUpdateAfterPreview();
        }

        private void StopTriggerCommon(UIAnimationCommonTrigger.UIAnimTrigger trigger, bool isReset = true)
        {
            ClearAllEditorAnims();
            if (trigger.unityAnimationList.Count > 0)
            {
                foreach (var unityAnimTrigger in trigger.unityAnimationList)
                {
                    if (unityAnimTrigger == null || unityAnimTrigger.animation == null)
                        continue;

                    EnsureTargetClip(unityAnimTrigger);
                    if (unityAnimTrigger.targetClip == null)
                        continue;

                    AnimationState state = unityAnimTrigger.animation[unityAnimTrigger.targetClip.name];
                    unityAnimTrigger.animation.Play(state.name);
                    state.normalizedTime = isReset ? 0 : 1;
                    unityAnimTrigger.animation.Sample();
                    state.enabled = false;
                }
            }

            if (trigger.fxObjectList.Count > 0)
            {
                foreach (var fxTrigger in trigger.fxObjectList)
                {
                    if (fxTrigger == null)
                        continue;

                    var particleList = fxTrigger.fxObject.GetComponentsInChildren<ParticleSystem>();
                    var animationList = fxTrigger.fxObject.GetComponentsInChildren<Animation>();
                    foreach (var particle in particleList)
                        particle.Simulate(isReset ? 0f : particle.GetParticleDuration());

                    foreach (var animation in animationList)
                    {
                        if (animation.clip == null)
                            continue;

                        AnimationState state = animation[animation.clip.name];
                        animation.Play(state.name);
                        state.normalizedTime = isReset ? 0 : 1;
                        animation.Sample();
                        state.enabled = false;
                    }
                }
            }

            if (trigger.uiTotalCommanderList.Count == 0)
                return;

            foreach (var uiAnimTrigger in trigger.uiTotalCommanderList)
            {
                if (uiAnimTrigger.uiTotalCommander)
                    ResetOrFinishUIAnim(uiAnimTrigger, isReset);
            }
        }

        private void PreviewEditorUiAnims(UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            if (trigger.uiTotalCommanderList == null || trigger.uiTotalCommanderList.Count == 0)
                return;

            foreach (var uiAnimTrigger in trigger.uiTotalCommanderList)
            {
                if (uiAnimTrigger == null || !uiAnimTrigger.uiTotalCommander)
                    continue;

                if (uiAnimTrigger.delay <= 0)
                {
                    PreviewOneUIAnim(uiAnimTrigger);
                    continue;
                }

                uiAnimTrigger.uiTotalCommander.EmpReset();
                // UIAnimatorMovementRelative 仅 Play 时第一帧正确
                foreach (var uiAnimator in uiAnimTrigger.uiTotalCommander.AllUIAnimators)
                {
                    if (uiAnimator is UIAnimatorMovementRelative)
                        uiAnimator.Play();
                }

                _delayedUiAnimList.Add(uiAnimTrigger);
                _uiAnimStartTime = EditorApplication.timeSinceStartup;
                HookEditorUpdate();
            }
        }

        private void PreviewEditorUnityAnims(UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            if (trigger.unityAnimationList.Count == 0)
                return;

            _maxAnimationTime = 0;
            _unityAnimClips.Clear();
            foreach (var unityAnimTrigger in trigger.unityAnimationList)
            {
                if (!unityAnimTrigger.animation)
                    continue;

                EnsureTargetClip(unityAnimTrigger);
                if (unityAnimTrigger.targetClip == null)
                    continue;

                _unityAnimClips.Add(unityAnimTrigger, unityAnimTrigger.targetClip);
                float endTime = unityAnimTrigger.targetClip.length + unityAnimTrigger.delay;
                if (endTime > _maxAnimationTime)
                    _maxAnimationTime = endTime;
            }

            if (_unityAnimClips.Count == 0)
                return;

            _previousAnimationSampleTime = EditorApplication.timeSinceStartup;
            _animationElapsedTime = 0;
            _isPlayingUnityAnim = true;
            HookEditorUpdate();
        }

        private void PreviewEditorFx(UIAnimationCommonTrigger.UIAnimTrigger trigger)
        {
            if (trigger.fxObjectList.Count == 0)
                return;

            _fxParticles.Clear();
            _fxAnimations.Clear();
            _maxFxTime = 0;
            foreach (var fxTrigger in trigger.fxObjectList)
            {
                if (fxTrigger == null)
                    continue;

                // 非运行状态下 prefab 不做预览
                if (fxTrigger.fxObject.transform.parent == null)
                {
                    Debug.LogErrorFormat("{0}是prefab，非未运行状态下不能预览效果", fxTrigger.fxObject.name);
                    continue;
                }

                var particleList = fxTrigger.fxObject.GetComponentsInChildren<ParticleSystem>();
                var animations = fxTrigger.fxObject.GetComponentsInChildren<Animation>();
                foreach (var particle in particleList)
                {
                    particle.Simulate(0);
                    if (!_fxParticles.ContainsKey(fxTrigger))
                        _fxParticles[fxTrigger] = new List<ParticleSystem> { particle };
                    else
                        _fxParticles[fxTrigger].Add(particle);
                }

                foreach (var animation in animations)
                {
                    if (animation.clip == null)
                    {
                        Debug.LogFormat("{0}的Animation默认clip为空", animation.gameObject);
                        continue;
                    }

                    if (!_fxAnimations.ContainsKey(fxTrigger))
                        _fxAnimations[fxTrigger] = new List<Animation> { animation };
                    else
                        _fxAnimations[fxTrigger].Add(animation);
                }

                float particleDuration = GetMaxParticleDuration(particleList) + fxTrigger.delay;
                float animationDuration = GetMaxAnimationDuration(animations) + fxTrigger.delay;
                _maxFxTime = particleDuration > animationDuration ? particleDuration : animationDuration;
            }

            if (_fxParticles.Count == 0 && _fxAnimations.Count == 0)
                return;

            _previousFxSampleTime = EditorApplication.timeSinceStartup;
            _fxElapsedTime = 0;
            _isPlayingFx = true;
            HookEditorUpdate();
        }

        private static void EnsureTargetClip(UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim unityAnimTrigger)
        {
            if (unityAnimTrigger.targetClip != null || unityAnimTrigger.animation == null)
                return;

            AnimationClip[] clips = AnimationUtility.GetAnimationClips(unityAnimTrigger.animation.gameObject);
            if (clips.Length == 0)
                return;

            unityAnimTrigger.targetClip = unityAnimTrigger.animation.clip != null ? unityAnimTrigger.animation.clip : clips[0];
        }

        private void PreviewOneUIAnim(UIAnimationCommonTrigger.UIAnimTrigger_UIAnim uiAnimTrigger)
        {
            GameObject uiAnimObject = uiAnimTrigger.uiTotalCommander.gameObject;
            if (uiAnimObject != _commonTrigger.gameObject && PrefabUtility.IsPartOfPrefabAsset(uiAnimObject))
            {
                GameObject uiAnimInstance = GameObject.Instantiate(uiAnimObject);
                uiAnimInstance.transform.parent = GetUIAnimSimulateRoot().transform;
                UIAnimatorTotalCommander uiAnimatorInstance = uiAnimInstance.GetComponent<UIAnimatorTotalCommander>();
                uiAnimatorInstance.Target = _commonTrigger.gameObject;
                if (!_commonTrigger.ForceUIAnimTargetSelf)
                    Debug.LogError("Prefab 类型的 UIAnim 应把目标设为 Trigger 所在 GameObject。");

                uiAnimatorInstance.EmpPlay();
                return;
            }

            if (_commonTrigger.ForceUIAnimTargetSelf)
                uiAnimTrigger.uiTotalCommander.Target = _commonTrigger.gameObject;

            uiAnimTrigger.uiTotalCommander.EmpPlay();
        }

        private void ResetOrFinishUIAnim(UIAnimationCommonTrigger.UIAnimTrigger_UIAnim uiAnimTrigger,
            bool isReset = true)
        {
            GameObject uiAnimObject = uiAnimTrigger.uiTotalCommander.gameObject;
            if (uiAnimObject != _commonTrigger.gameObject && PrefabUtility.IsPartOfPrefabAsset(uiAnimObject))
            {
                GameObject uiAnimInstance = GameObject.Instantiate(uiAnimObject);
                uiAnimInstance.transform.parent = GetUIAnimSimulateRoot().transform;
                UIAnimatorTotalCommander uiAnimatorInstance = uiAnimInstance.GetComponent<UIAnimatorTotalCommander>();
                if (_commonTrigger.ForceUIAnimTargetSelf)
                    uiAnimatorInstance.Target = _commonTrigger.gameObject;

                if (isReset)
                    uiAnimatorInstance.EmpReset();
                else
                    uiAnimatorInstance.EmpFinish();
                return;
            }

            if (_commonTrigger.ForceUIAnimTargetSelf)
                uiAnimTrigger.uiTotalCommander.Target = _commonTrigger.gameObject;

            if (isReset)
                uiAnimTrigger.uiTotalCommander.EmpReset();
            else
                uiAnimTrigger.uiTotalCommander.EmpFinish();
        }

        private static GameObject GetUIAnimSimulateRoot()
        {
            if (_uiAnimSimulateRootObj != null)
                return _uiAnimSimulateRootObj;

            _uiAnimSimulateRootObj = GameObject.Find(SimulateRootName);
            if (_uiAnimSimulateRootObj != null)
                return _uiAnimSimulateRootObj;

            GameObject root = new GameObject(SimulateRootName);
            _uiAnimSimulateRootObj = root;
            return _uiAnimSimulateRootObj;
        }

        private static void ClearSimulateRoot()
        {
            if (_uiAnimSimulateRootObj == null)
                return;

            Transform childTrans = _uiAnimSimulateRootObj.transform;
            for (int i = childTrans.childCount - 1; i >= 0; i--)
                GameObject.DestroyImmediate(childTrans.GetChild(i).gameObject);
        }

        private void EditorUpdate()
        {
            PlayDelayedUIAnimator();
            PlayAnimation();
            PlayFxObject();
        }

        private void PlayDelayedUIAnimator()
        {
            if (_delayedUiAnimList.Count == 0)
                return;

            for (int i = _delayedUiAnimList.Count - 1; i >= 0; i--)
            {
                if (EditorApplication.timeSinceStartup - _uiAnimStartTime < _delayedUiAnimList[i].delay)
                    continue;

                PreviewOneUIAnim(_delayedUiAnimList[i]);
                _delayedUiAnimList.RemoveAt(i);
            }

            if (_delayedUiAnimList.Count == 0)
                TryUnhookEditorUpdateAfterPreview();
        }

        private void PlayAnimation()
        {
            if (!_isPlayingUnityAnim)
                return;

            double delta = EditorApplication.timeSinceStartup - _previousAnimationSampleTime;
            _previousAnimationSampleTime = EditorApplication.timeSinceStartup;
            if (!AnimationMode.InAnimationMode())
                AnimationMode.StartAnimationMode();

            foreach (var pair in _unityAnimClips)
            {
                UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim animTrigger = pair.Key;
                AnimationClip animClip = pair.Value;
                float animTime = Mathf.Clamp(_animationElapsedTime - animTrigger.delay, 0, animClip.length);
                if (animTime > 0)
                    AnimationMode.SampleAnimationClip(animTrigger.animation.gameObject, animClip, animTime);
            }

            _animationElapsedTime += (float)delta;
            if (_animationElapsedTime < _maxAnimationTime)
                return;

            _animationElapsedTime = 0;
            _isPlayingUnityAnim = false;
            _unityAnimClips.Clear();
            TryUnhookEditorUpdateAfterPreview();
        }

        private void PlayFxObject()
        {
            if (!_isPlayingFx)
                return;

            double delta = EditorApplication.timeSinceStartup - _previousFxSampleTime;
            _previousFxSampleTime = EditorApplication.timeSinceStartup;
            if (!AnimationMode.InAnimationMode())
                AnimationMode.StartAnimationMode();

            foreach (var item in _fxParticles)
            {
                if (_fxElapsedTime - item.Key.delay <= 0)
                    continue;

                item.Value.ForEach(particle =>
                {
                    particle.Simulate((float)delta, false, false, true);
                    SceneView.lastActiveSceneView.camera.Render();
                });
            }

            foreach (var item in _fxAnimations)
            {
                item.Value.ForEach(animation =>
                {
                    float animTime = Mathf.Clamp(_fxElapsedTime - item.Key.delay, 0, animation.clip.length);
                    AnimationMode.SampleAnimationClip(animation.gameObject, animation.clip, animTime);
                });
            }

            _fxElapsedTime += (float)delta;
            if (_fxElapsedTime < _maxFxTime)
                return;

            _fxElapsedTime = 0;
            _isPlayingFx = false;
            _fxParticles.Clear();
            _fxAnimations.Clear();
            TryUnhookEditorUpdateAfterPreview();
        }

        private float GetMaxParticleDuration(ParticleSystem[] particleSystems)
        {
            float maxDuration = 0;
            foreach (ParticleSystem particle in particleSystems)
            {
                float duration = particle.GetParticleDuration();
                if (duration > maxDuration)
                    maxDuration = duration;
            }

            return maxDuration;
        }

        private float GetMaxAnimationDuration(Animation[] animations)
        {
            float maxDuration = 0;
            foreach (Animation animation in animations)
            {
                float duration = animation.clip.length;
                if (duration > maxDuration)
                    maxDuration = duration;
            }

            return maxDuration;
        }
    }
}
