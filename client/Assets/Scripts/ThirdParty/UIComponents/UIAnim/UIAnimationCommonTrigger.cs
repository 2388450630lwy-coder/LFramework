using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Coffee.UIExtensions;

namespace UIComponents.UIAnim
{
    public enum CommonTriggerType
    {
        // 系统事件
        // 生命周期事件挂在本 Trigger 上：OnEnable、OnStart、OnClick、OnPointerDown 等
        OnEnable = 0,
        OnClick = 1,
        OnStart = 2,
        OnToggleOn = 3,
        OnToggleOff = 4,
        OnPointerDown = 5,
        OnPointerUp = 6,
        OnDisable = 7,

        // 自定义事件
        Custom1 = 101,
        Custom2 = 102,
        Custom3 = 103,
        Custom4 = 104,
        Custom5 = 105,
        Custom6 = 106,
        Custom7 = 107,
        Custom8 = 108,
        Custom9 = 109,
        Custom10 = 110,
        Custom11 = 111,
        Custom12 = 112,
        Custom13 = 113,
        Custom14 = 114,
        Custom15 = 115,
    }
    
    [AddComponentMenu("UIComponents.UIAnim/UIAnimationCommonTrigger")]
    public partial class UIAnimationCommonTrigger : MonoBehaviour, IPointerClickHandler
    {
        #region 触发器数据结构定义
        [Serializable]
        public class UIAnimTrigger_UIAnim
        {
            public UIAnimatorTotalCommander uiTotalCommander;
            public float delay;
        }

        [Serializable]
        public class UIAnimTrigger_UnityAnim
        {
            public Animation animation;
            public AnimationClip targetClip;
            public float delay;

#if UNITY_EDITOR
            public List<AnimationClip> GetAllClips()
            {
                List<AnimationClip> clips = new List<AnimationClip>();

                if (animation != null)
                {
                    AnimationClip[] allClips = UnityEditor.AnimationUtility.GetAnimationClips(animation.gameObject);
                    foreach (var clip in allClips)
                    {
                        if (clip.legacy)
                            clips.Add(clip);
                    }
                }

                return clips;
            }

            public void OnAniChanged()
            {
                if (animation != null)
                {
                    List<AnimationClip> clips = GetAllClips();
                    if (clips != null && clips.Count > 0)
                        targetClip = clips[0].legacy ? clips[0] : null;
                }
                else
                    targetClip = null;
            }
#endif
        }

        [Serializable]
        public class UIAnimTrigger_FxObject
        {
            public GameObject fxObject;
            public float delay;
            public FxUIDepthType fxLayer = FxUIDepthType.Front;
        }

        // 特效相对 UI 的层级
        public enum FxUIDepthType
        {
            Front = 0,
            Behind = 1,
            Default = 2,
        }

        // 音效
        [Serializable]
        public class UIAnimTrigger_SoundObject
        {
            public string wwiseEvent;
            public float delay;
        }

        [Serializable]
        public class UIAnimTrigger
        {
            [HideInInspector]
            public bool useTimeScale = true;
            [HideInInspector]
            public float playSpeed = 1f;

            public CommonTriggerType triggerType;
            public string customTriggerName;
            public bool IsResetToInitialAfterDisable = true;
            
            public Action<UIAnimTrigger> OnTypeChange;
            public Action<UIAnimTrigger> OnPreview;
            public Action<UIAnimTrigger> OnReset;
            public Action<UIAnimTrigger> OnFinish;

            public void TypeChange()
            {
                OnTypeChange?.Invoke(this);
            }

            public void Preview()
            {
                OnPreview?.Invoke(this);
            }

            public void Reset()
            {
                OnReset?.Invoke(this);
            }

            public void Finish()
            {
                OnFinish?.Invoke(this);
            }

            public List<UIAnimTrigger_UIAnim> uiTotalCommanderList;
            public List<UIAnimTrigger_UnityAnim> unityAnimationList;
            public List<UIAnimTrigger_FxObject> fxObjectList;
            public List<UIAnimTrigger_SoundObject> soundList;
        }

        public enum InitBeginOrEndEnum
        {
            Begin = 0,
            End = 1,
        }

        [Serializable]
        public class InitStateSetterItem
        {
            public UIAnimatorTotalCommander uiTotalCommander;
            public InitBeginOrEndEnum BeginOrEndEnum = InitBeginOrEndEnum.Begin;

            public Action OnBeginEndChange;

            public void BeginEndChanged()
            {
                OnBeginEndChange?.Invoke();
            }
        }

        #endregion

        public bool ForceUIAnimTargetSelf = false;

        // 播放某 Type 时是否停止正在播放的同 Type 动画
        public bool StopPlayingTypeAnims { get; set; } = false;

        public List<InitStateSetterItem> InitStateItemList = new List<InitStateSetterItem>();

        public void InitUIState()
        {
            if (InitStateItemList != null && InitStateItemList.Count > 0)
            {
                foreach (var initStateItem in InitStateItemList)
                {
                    if (initStateItem.uiTotalCommander != null)
                    {
                        if (initStateItem.BeginOrEndEnum == InitBeginOrEndEnum.Begin)
                            initStateItem.uiTotalCommander.ResetAll();
                        else
                            initStateItem.uiTotalCommander.FinishAll();
                    }
                }
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();

                UnityEditor.EditorApplication.delayCall = () =>
                {
                    UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
                };
            }
#endif
        }

        public List<UIAnimTrigger> TriggerList = new List<UIAnimTrigger>();

        private const float EnableAnimMinInterval = 0.1f;

        private readonly HashSet<CommonTriggerType> _initedTypes = new();

        // 播放时缓存类型与结束回调，避免重复播放；当前动画结束后再触发回调。
        private readonly Dictionary<CommonTriggerType, List<Coroutine>> _timerCoroutineHandlers = new();
        private readonly HashSet<CommonTriggerType> _playingTypes = new();
        private float _lastEnableAnimTime = float.NegativeInfinity;


        private CommonTriggerType GetTriggerTypeByCustomName(string customName)
        {
            CommonTriggerType result = CommonTriggerType.Custom15;

            if (!string.IsNullOrEmpty(customName))
            {
                foreach (var trigger in TriggerList)
                {
                    if (trigger.customTriggerName == customName)
                    {
                        result = trigger.triggerType;
                        break;
                    }
                }
            }
            else
            {
                Debug.LogWarning("Anim trigger custom name is null!");
            }

            return result;
        }


        // 初始化：处理 Prefab 类型动画实例化与挂载
        private void InitTypeAnims(CommonTriggerType triggerType)
        {
            if (!_initedTypes.Contains(triggerType))
            {
                foreach (var item in TriggerList)
                {
                    if (item.triggerType == triggerType)
                    {
                        foreach (var uiAnimTrigger in item.uiTotalCommanderList)
                        {
                            if (uiAnimTrigger.uiTotalCommander != null
                                && uiAnimTrigger.uiTotalCommander.gameObject != gameObject
                                && uiAnimTrigger.uiTotalCommander.transform.parent == null)
                            {
                                GameObject originUIAnimObj = uiAnimTrigger.uiTotalCommander.gameObject;
                                var uiAnimObj = GameObject.Instantiate(originUIAnimObj);
                                uiAnimObj.transform.parent = transform;
                                uiAnimObj.name = originUIAnimObj.name;
                                var uiAnimCommander = uiAnimObj.GetComponent<UIAnimatorTotalCommander>();
                                if (ForceUIAnimTargetSelf)
                                {
                                    uiAnimCommander.Target = gameObject;
                                }
                                else
                                {
                                    Debug.LogError("Prefab 类型的 UIAnim 应把目标设为 Trigger 所在 GameObject。");
                                    uiAnimCommander.Target = gameObject;
                                }

                                // 用实例化后的动画替换 Prefab 引用
                                uiAnimTrigger.uiTotalCommander = uiAnimCommander;
                            }
                        }

                        foreach (var fxTrigger in item.fxObjectList)
                        {
                            if (fxTrigger.fxObject != null)
                            {
                                // 挂载特效 Prefab
                                if (fxTrigger.fxObject.transform.parent == null)
                                {
                                    // 特效在 UI 前：挂到自己 Transform 下
                                    Transform fxParent = transform;

                                    // 特效在 UI 后：需要多挂一层
                                    if (fxTrigger.fxLayer == FxUIDepthType.Behind)
                                    {
                                        int siblingIndex = transform.GetSiblingIndex();
                                        GameObject genFxParentObj = new GameObject(fxTrigger.fxObject.name + "_Root");
                                        genFxParentObj.layer = gameObject.layer;
                                        genFxParentObj.transform.parent = transform.parent;
                                        genFxParentObj.transform.SetSiblingIndex(siblingIndex);

                                        fxParent = genFxParentObj.transform;
                                        fxParent.Reset();
                                        fxParent.transform.position = transform.position;
                                    }

                                    // 若 Inspector 挂的是 Prefab 则先实例化
                                    GameObject originFxObj = fxTrigger.fxObject;
                                    RectTransform rectTra = originFxObj.GetComponent<RectTransform>();
                                    GameObject fxObject = GameObject.Instantiate(originFxObj, fxParent);
                                    fxObject.name = fxTrigger.fxObject.name;

                                    // UGUI 点击响应
                                    if (rectTra == null)
                                        fxObject.transform.Reset();

                                    // 实例化后将特效替换 Prefab 引用
                                    fxTrigger.fxObject = fxObject;
                                }

                                // 若特效带 UIParticle，设置层级
                                var uiParticle = fxTrigger.fxObject.GetComponent<UIParticle>();
                                if (uiParticle == null)
                                {
                                    uiParticle = fxTrigger.fxObject.AddComponent<UIParticle>();
                                    uiParticle.ignoreCanvasScaler = false;
                                    uiParticle.scale = 1f;
                                    uiParticle.RefreshParticles();
                                }

                                fxTrigger.fxObject.SetActive(false);
                            }
                        }
                    }
                }

                _initedTypes.Add(triggerType);
            }
        }

        // 获取指定类型动画时长（UIAnimator 与 Animation 取最大）
        public float GetTriggerTypeAnimLength(CommonTriggerType triggerType)
        {
            float result = 0;

            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType == triggerType)
                {
                    foreach (var uiAnimTrigger in trigger.uiTotalCommanderList)
                    {
                        if (uiAnimTrigger != null && uiAnimTrigger.uiTotalCommander != null)
                        {
                            var uiAnimLength = uiAnimTrigger.delay + uiAnimTrigger.uiTotalCommander.GetAnimationLength();
                            if (uiAnimLength > result)
                            {
                                result = uiAnimLength;
                            }
                        }
                    }

                    foreach (var unityAnimTrigger in trigger.unityAnimationList)
                    {
                        if (unityAnimTrigger != null && unityAnimTrigger.animation != null)
                        {

                            AnimationClip targetClip = unityAnimTrigger.targetClip;
                            // 按 clip 长度
                            if (targetClip == null)
                                targetClip = unityAnimTrigger.animation.clip;

                            if (targetClip == null)
                                continue;

                            var unityAnimLength = unityAnimTrigger.delay + targetClip.length;
                            if (unityAnimLength > result)
                            {
                                result = unityAnimLength;
                            }
                        }
                    }

                    // 暂未实现：按总时长结束回调
                    foreach (var fxObjTrigger in trigger.fxObjectList)
                    {
                        if (fxObjTrigger != null && fxObjTrigger.fxObject != null)
                        {
                            Animation[] animations = fxObjTrigger.fxObject.GetComponentsInChildren<Animation>();
                            foreach (var ani in animations)
                            {
                                if (ani.clip == null)
                                    continue;

                                float aniLength = fxObjTrigger.delay + ani.clip.length;
                                if (aniLength > result)
                                    result = aniLength;
                            }
                        }    
                   
                    }
                }
            }

            return result;
        }

        // 使用 TimeScale 时 PlaySpeed 才生效。
        public void PlayAll(CommonTriggerType triggerType, Action onFinishCallBack = null, float playSpeed = 1f,
            bool useTimeScale = true)
        {
            SetTriggerPlaySpeed(triggerType, playSpeed, useTimeScale);
            Play(triggerType, onFinishCallBack, playSpeed, useTimeScale);
        }

        public void PlayAllByCustomName(string triggerCustomName, Action onFinishCallBack = null,
            float playSpeed = 1f, bool useTimeScale = true)
        {
            PlayAll(GetTriggerTypeByCustomName(triggerCustomName), onFinishCallBack, playSpeed, useTimeScale);
        }


        private void CheckStopPlaying(CommonTriggerType triggerType)
        {
            if (StopPlayingTypeAnims)
            {
                foreach (var playingType in _playingTypes)
                    FinishAll(playingType);
                _playingTypes.Clear();

                _playingTypes.Add(triggerType);
            }
        }


        // 播放指定类型的所有动画
        private void Play(CommonTriggerType triggerType, Action onFinishCallBack, float playSpeed, bool useTimeScale)
        {
            ResetTimerHandlers(triggerType);
            InitTypeAnims(triggerType);
            CheckStopPlaying(triggerType);

            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType == triggerType)
                {
                    PlayOneTriggerEvent(trigger);
                }
            }

            if (onFinishCallBack != null)
            {
                var animLength = GetTriggerTypeAnimLength(triggerType);

                if (playSpeed > 0)
                {
                    animLength = animLength / playSpeed;
                }

                RegisterTimerHandler(triggerType, Defer.Seconds(animLength, () =>
                {
                    onFinishCallBack.InvokeSafely();
                }, useTimeScale));

            }
        }

        public void SetTriggerPlaySpeed(CommonTriggerType triggerType, float playSpeed, bool useTimeScale)
        {
            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType == triggerType)
                {
                    trigger.playSpeed = playSpeed;
                    trigger.useTimeScale = useTimeScale;
                }
            }
        }

        // 重置指定类型的所有动画到初始状态
        public void ResetAll(CommonTriggerType triggerType, bool isFromDisable = false)
        {
            ResetTimerHandlers(triggerType);
            InitTypeAnims(triggerType);
            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType == triggerType)
                {
                    if (isFromDisable)
                    {
                        if (trigger.IsResetToInitialAfterDisable)
                            ResetOneTriggerEvent(trigger);
                    }
                    else
                    {
                        ResetOneTriggerEvent(trigger);
                    }
                }
            }
        }

        public void ResetAllByCustomName(string triggerCustomName)
        {
            ResetAll(GetTriggerTypeByCustomName(triggerCustomName));
        }

        public void SetCommonTriggerDelay(CommonTriggerType type, float delay)
        {
            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType != type)
                    continue;

                foreach (var uiAnim in trigger.uiTotalCommanderList)
                    uiAnim.delay = delay;
            }
        }

        public UIAnimatorMovement GetTargetMoveMentAnimator(CommonTriggerType type, Transform trans)
        {
            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType != type)
                    continue;

                foreach (var uiAnim in trigger.uiTotalCommanderList)
                {
                    foreach (var animator in uiAnim.uiTotalCommander.AllUIAnimators)
                    {
                        if (animator is UIAnimatorMovement movement && movement.Target.transform == trans)
                            return movement;
                    }
                }
            }

            return null;
        }

        // 结束指定类型的所有动画到完成状态
        public void FinishAll(CommonTriggerType triggerType)
        {
            ResetTimerHandlers(triggerType);
            InitTypeAnims(triggerType);
            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType == triggerType)
                {
                    FinishOneTriggerEvent(trigger);
                }
            }
        }

        public void FinishAllByCustomName(string triggerCustomName)
        {
            FinishAll(GetTriggerTypeByCustomName(triggerCustomName));
        }

        // 播放一个 Trigger 下的动画（UIAnim + UnityAnim + Fx）
        public void PlayOneTriggerEvent(UIAnimTrigger trigger)
        {
            // 非 Init 状态：点预览不会 Init，在此补 Init
            InitTypeAnims(trigger.triggerType);

            ResetOneTriggerEvent(trigger);

            // 播放 UI 动画
            if (trigger.uiTotalCommanderList != null && trigger.uiTotalCommanderList.Count > 0)
            {
                foreach (var uiAnimTrigger in trigger.uiTotalCommanderList)
                {
                    if (uiAnimTrigger.uiTotalCommander != null)
                    {
                        if (uiAnimTrigger.delay > 0)
                        {
                            RegisterTimerHandler(trigger.triggerType,
                                Defer.Seconds(uiAnimTrigger.delay / trigger.playSpeed, () =>
                                {
                                    PlayUiAnim(trigger, uiAnimTrigger);
                                }, trigger.useTimeScale));
                        }
                        else
                        {
                            PlayUiAnim(trigger, uiAnimTrigger);
                        }
                    }
                }
            }

            // 播放 Unity 动画
            if (trigger.unityAnimationList != null && trigger.unityAnimationList.Count > 0)
            {
                foreach (var unityAnimTrigger in trigger.unityAnimationList)
                {
                    if (unityAnimTrigger.animation != null)
                    {
                        AnimationClip targetClip = unityAnimTrigger.targetClip;
                        // 按 clip 长度
                        if (targetClip == null)
                            targetClip = unityAnimTrigger.animation.clip;

                        if (targetClip == null)
                            continue;

                        AnimationState state = unityAnimTrigger.animation[targetClip.name];
                        if (state == null)
                            continue;

                        state.speed = trigger.playSpeed;
                        if (!trigger.useTimeScale)
                        {
                            state.speed = Time.timeScale == 0 ? 0 : state.speed / Time.timeScale;
                        }

                        if (unityAnimTrigger.delay > 0)
                        {
                            RegisterTimerHandler(trigger.triggerType,
                                Defer.Seconds(unityAnimTrigger.delay / trigger.playSpeed, () =>
                                {
                                    unityAnimTrigger.animation.Play(targetClip.name, PlayMode.StopAll);
                                }, trigger.useTimeScale));
                        }
                        else
                        {
                            unityAnimTrigger.animation.Play(targetClip.name, PlayMode.StopAll);
                        }
                    }
                }
            }

            // 播放特效
            if (trigger.fxObjectList != null && trigger.fxObjectList.Count > 0)
            {
                foreach (var fxTrigger in trigger.fxObjectList)
                {
                    if (fxTrigger.fxObject != null)
                    {
                        if (fxTrigger.delay > 0)
                        {
                            RegisterTimerHandler(trigger.triggerType,
                                Defer.Seconds(fxTrigger.delay / trigger.playSpeed, () =>
                                {
                                    PlayFxObject(trigger, fxTrigger);
                                }, trigger.useTimeScale));
                        }
                        else
                        {
                            PlayFxObject(trigger, fxTrigger);
                        }
                    }
                }
            }

            if (trigger.soundList != null && trigger.soundList.Count > 0)
            {
                foreach (var soundObject in trigger.soundList)
                {
                    if (string.IsNullOrEmpty(soundObject.wwiseEvent))
                        continue;

                    // Wwise 播放尚未接入，延迟回调先留空。
                    if (soundObject.delay <= 0)
                        continue;

                    RegisterTimerHandler(trigger.triggerType,
                        Defer.Seconds(soundObject.delay / trigger.playSpeed, () =>
                        {
                        }, trigger.useTimeScale));
                }
            }
        }

        private void PlayUiAnim(UIAnimTrigger owner, UIAnimTrigger_UIAnim uiAnimTrigger)
        {
            if (ForceUIAnimTargetSelf)
                uiAnimTrigger.uiTotalCommander.Target = gameObject;

            uiAnimTrigger.uiTotalCommander.PlaySpeed = owner.playSpeed;
            uiAnimTrigger.uiTotalCommander.UseTimeScale = owner.useTimeScale;
            uiAnimTrigger.uiTotalCommander.PlayAll();
        }

        private void PlayFxObject(UIAnimTrigger owner, UIAnimTrigger_FxObject fxTrigger)
        {
            GameObject fxObject = fxTrigger.fxObject;

            Animation[] animations = fxObject.GetComponentsInChildren<Animation>();

            foreach (var ani in animations)
            {
                AnimationClip clip = ani.clip;
                if (clip == null)
                    continue;
                // 与特效同层的 Animation 按 Legacy 方式播放（Enable | Disable）
                AnimationState state = ani[clip.name];
                state.speed = state.speed * owner.playSpeed;
            }

            if (fxObject != null)
            {
                fxObject.SetActive(false);
                fxObject.SetActive(true);
            }
        }

        // Reset 一个 Trigger 下的动画
        public void ResetOneTriggerEvent(UIAnimTrigger trigger)
        {
            foreach (var uiAnim in trigger.uiTotalCommanderList)
            {
                if (uiAnim.uiTotalCommander)
                {
                    uiAnim.uiTotalCommander.ResetAll();
                }
            }

            // Reset Unity 动画
            if (trigger.unityAnimationList != null && trigger.unityAnimationList.Count > 0)
            {
                foreach (var unityAnimTrigger in trigger.unityAnimationList)
                {
                    if (unityAnimTrigger.animation != null)
                    {
                        foreach (AnimationState state in unityAnimTrigger.animation)
                        {
                            unityAnimTrigger.animation.Play(state.name);
                            state.normalizedTime = 0;
                            if (Application.isPlaying)
                            {
                                unityAnimTrigger.animation.Sample();
                            }
                            state.enabled = false;
                        }
                    }
                }
            }

            StopOneTriggerFx(trigger);
        }

        // Finish 一个 Trigger 下的动画
        public void FinishOneTriggerEvent(UIAnimTrigger trigger)
        {
            StopOneTriggerFx(trigger);

            foreach (var uiAnim in trigger.uiTotalCommanderList)
            {
                if (uiAnim.uiTotalCommander)
                {
                    uiAnim.uiTotalCommander.FinishAll();
                }
            }

            // Finish Unity 动画
            if (trigger.unityAnimationList != null && trigger.unityAnimationList.Count > 0)
            {
                foreach (var unityAnimTrigger in trigger.unityAnimationList)
                {
                    if (unityAnimTrigger.animation != null)
                    {
                        foreach (AnimationState state in unityAnimTrigger.animation)
                        {
                            unityAnimTrigger.animation.Play(state.name);
                            state.normalizedTime = 1;
                            if (Application.isPlaying)
                            {
                                unityAnimTrigger.animation.Sample();
                            }
                            state.enabled = false;
                        }
                    }
                }
            }
        }

        // 停止音效
        private void StopOneTriggerFx(UIAnimTrigger trigger)
        {
            if (_initedTypes.Contains(trigger.triggerType))
            {
                if (trigger.fxObjectList != null && trigger.fxObjectList.Count > 0)
                {
                    foreach (var triggerFxObj in trigger.fxObjectList)
                    {
                        if (triggerFxObj.fxObject)
                        {
                            triggerFxObj.fxObject.SetActive(false);
                        }
                    }
                }
            }
        }

        private void Start()
        {
            PlayAll(CommonTriggerType.OnStart);
        }


        private void OnEnable()
        {
            PlayEnableAnims();
        }


        private void OnDisable()
        {
            ResetAllInitAnims(true);
            ResetAllTimerHandlers();
            
            _lastEnableAnimTime = float.NegativeInfinity;
        }


        private void OnDestroy()
        {
            ResetAllTimerHandlers();
        }

        public void PlayEnableAnims(Action callBack = null)
        {
            // 0.1 秒之内只触发一次
            if (Time.realtimeSinceStartup - _lastEnableAnimTime > EnableAnimMinInterval)
            {
                // Reset OnEnable，保证界面开始时处于正确状态
                FinishAll(CommonTriggerType.OnDisable);
                ResetAll(CommonTriggerType.OnEnable);
                _lastEnableAnimTime = Time.realtimeSinceStartup;
                PlayAll(CommonTriggerType.OnEnable, callBack);
            }
        }

        public bool HasDisableAnim()
        {
            bool isHave = false;
            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType == CommonTriggerType.OnDisable)
                {
                    isHave = true;
                    break;
                }
            }

            return isHave;
        }
        
        public bool HasEnableAnim()
        {
            bool isHave = false;
            foreach (var trigger in TriggerList)
            {
                if (trigger.triggerType == CommonTriggerType.OnEnable)
                {
                    isHave = true;
                    break;
                }
            }

            return isHave;
        }

        public void PlayDisableAnims(Action callBack = null)
        {
            // 退场中重开时节点仍然激活，下一次入场不能被当作重复触发。
            _lastEnableAnimTime = float.NegativeInfinity;
            // Reset OnDisable，保证界面关闭时处于正确状态
            FinishAll(CommonTriggerType.OnEnable);
            ResetAll(CommonTriggerType.OnDisable);
            PlayAll(CommonTriggerType.OnDisable, callBack);
        }


        private void ResetTimerHandlers(CommonTriggerType triggerType)
        {
            if (_timerCoroutineHandlers.ContainsKey(triggerType))
            {
                var handlerList = _timerCoroutineHandlers[triggerType];
                if (handlerList == null)
                    return;
                foreach (var handle in handlerList)
                {
                    if (handle != null)
                        Defer.StopSeconds(handle);
                }

                handlerList.Clear();
            }
        }


        private void ResetAllInitAnims(bool isFromDisable = false)
        {
            foreach (var initType in _initedTypes)
            {
                ResetAll(initType, isFromDisable);
            }
        }
        


        private void ResetAllTimerHandlers()
        {
            foreach (var item in _timerCoroutineHandlers)
            {
                if (item.Value != null)
                {
                    foreach (var handle in item.Value)
                    {
                        if (handle != null)
                            Defer.StopSeconds(handle);
                    }
                    item.Value.Clear();
                }
            }
            _timerCoroutineHandlers.Clear();
        }


        private void RegisterTimerHandler(CommonTriggerType triggerType, Coroutine handle)
        {
            if (!_timerCoroutineHandlers.ContainsKey(triggerType))
                _timerCoroutineHandlers[triggerType] = new List<Coroutine>();
            _timerCoroutineHandlers[triggerType].Add(handle);
        }


        public void OnPointerClick(PointerEventData eventData)
        {
            PlayAll(CommonTriggerType.OnClick);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            FinishAll(CommonTriggerType.OnPointerDown);
            PlayAll(CommonTriggerType.OnPointerUp);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            FinishAll(CommonTriggerType.OnPointerUp);
            PlayAll(CommonTriggerType.OnPointerDown);
        }

    }
}
