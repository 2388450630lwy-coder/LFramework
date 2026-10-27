/*******************************************************************************************************************************
 Methods:     // 播放指定类型的所有动画；useTimeScale=true 时 playSpeed 才生效（暂不支持变速，默认走 TimeScale）
              public void PlayAll(CommonTriggerType _triggerType, System.Action _onFinishCallBack = null, float playSpeed = 1f, bool useTimeScale = true)

              // 播放指定类型的所有动画到初始状态
              public void ResetAll(CommonTriggerType _triggerType)

              // 播放指定类型的所有动画到结束状态
              public void FinishAll(CommonTriggerType _triggerType)

              // 按 VX 设定将界面还原到 Init/初始布局状态
              public void InitUIState()

 Property:    StopPlayingTypeAnims — 播放新动画时是否停止已在播放的同类型动画
 ******************************************************************************************************************************/


using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Sirenix.OdinInspector;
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
            [LabelText("UI 动画总控")]
            public UIAnimatorTotalCommander uiTotalCommander;

            [LabelText("延迟")]
            public float delay;
        }

        [Serializable]
        public class UIAnimTrigger_UnityAnim
        {
            [LabelText("Animation")]
            [OnValueChanged("OnAniChanged")]
            public Animation animation;

            [ValueDropdown("GetAllClips")]
            public AnimationClip targetClip;

            [LabelText("延迟")]
            public float delay;


#if UNITY_EDITOR
            private List<AnimationClip> GetAllClips()
            {
                List<AnimationClip> clips = new List<AnimationClip>();

                if (animation != null)
                {
                    AnimationClip[] allClips =  UnityEditor.AnimationUtility.GetAnimationClips(animation.gameObject);
                    foreach (var clip in allClips)
                    {
                        if(clip.legacy)
                            clips.Add(clip);
                    }
                }

                return clips;
            }

            private void OnAniChanged()
            {
                if (animation != null)
                {
                    List<AnimationClip> clips = GetAllClips();
                    if(clips != null && clips.Count > 0)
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
            [LabelText("")]
            public GameObject fxObject;

            [LabelText("延迟")]
            public float delay;

            [LabelText("层级")]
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
            [LabelText("Wwise 事件名")]
            public string wwiseEvent;

            [LabelText("延迟")]
            public float delay;
        }

        [Serializable]
        public class UIAnimTrigger
        {
            [HideInInspector]
            public bool useTimeScale = true;
            [HideInInspector]
            public float playSpeed = 1f;

            [VerticalGroup("触发器", PaddingTop = 1)]
            [HorizontalGroup("触发器/触发类型")]
            [LabelText("触发类型")]
            [OnValueChanged("TypeChange")]
            public CommonTriggerType triggerType;
            
            [HorizontalGroup("触发器/自定义触发名")]
            [LabelText("自定义触发名")]
            [ShowIf("@this.triggerType >= CommonTriggerType.Custom1")]
            public string customTriggerName;

            [HorizontalGroup("触发器/Disable 时是否重置到初始状态")]
            [LabelText("Disable 时是否重置到初始状态")]
            public bool IsResetToInitialAfterDisable = true;
            
            public void TypeChange()
            {
                OnTypeChange?.Invoke(this);
            }
            public Action<UIAnimTrigger> OnTypeChange;



            // -------------------------- 播放按钮（Editor） --------------------------
            [Button(ButtonSizes.Medium), GUIColor(0, 1, 0)]

            [HorizontalGroup("触发器/触发类型")]
            [LabelText("预览")]
            public void Preview()
            {
                if (OnPreview != null)
                {
                    OnPreview.Invoke(this);
                }
            }
            public System.Action<UIAnimTrigger> OnPreview;

            [HorizontalGroup("触发器/触发类型")]
            [Button(ButtonSizes.Medium)]
            [LabelText("|<")]
            public void Reset()
            {
                if (OnReset != null)
                {
                    OnReset.Invoke(this);
                }
            }
            public System.Action<UIAnimTrigger> OnReset;

            [HorizontalGroup("触发器/触发类型")]
            [Button(ButtonSizes.Medium)]
            [LabelText(">|")]
            public void Finish()
            {
                if (OnFinish != null)
                {
                    OnFinish.Invoke(this);
                }
            }
            public System.Action<UIAnimTrigger> OnFinish;

            // -------------------------- End of Buttons --------------------------

            [VerticalGroup("触发器")]
            [LabelText("UI 动画")]
            public List<UIAnimTrigger_UIAnim> uiTotalCommanderList;

            [VerticalGroup("触发器")]
            [LabelText("Unity 动画")]
            public List<UIAnimTrigger_UnityAnim> unityAnimationList;

            [VerticalGroup("触发器")]
            [LabelText("")]
            public List<UIAnimTrigger_FxObject> fxObjectList;

            [VerticalGroup("触发器")]
            [LabelText("")]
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
            [HorizontalGroup("初始设置")]
            [HideLabel]
            [LabelWidth(26)]
            public UIAnimatorTotalCommander uiTotalCommander;

            [HorizontalGroup("初始设置")]
            [HideLabel]
            [EnumToggleButtons]
            [OnValueChanged("BeginEndChanged")]
            public InitBeginOrEndEnum BeginOrEndEnum = InitBeginOrEndEnum.Begin;

            public void BeginEndChanged()
            {
                OnBeginEndChange?.Invoke();
            }
            public Action OnBeginEndChange;
        }

        #endregion

        /*
         * 以下为 Trigger 组件成员
         */

        [LabelText("强制 UIAnim 目标为本 Trigger")]
        public bool ForceUIAnimTargetSelf = false;

        // 播放某 Type 时是否停止正在播放的同 Type 动画
        public bool StopPlayingTypeAnims { get; set; } = false;

        [PropertySpace(6f)]
        [LabelText("初始状态")]
        [InlineButton("InitUIState", "初始化")]
        [TableList]
        public List<InitStateSetterItem> InitStateItemList = new List<InitStateSetterItem>();

        public void InitUIState()
        {
            //Debug.Log("Runtime InitUIState");

            if (InitStateItemList != null && InitStateItemList.Count > 0)
            {
                foreach (var _initStateItem in InitStateItemList)
                {
                    if (_initStateItem.uiTotalCommander != null)
                    {
                        if (_initStateItem.BeginOrEndEnum == InitBeginOrEndEnum.Begin)
                        {
                            //Debug.Log("Begin & Reset " + _initStateItem.uiTotalCommander.name);
                            _initStateItem.uiTotalCommander.ResetAll();
                        }
                        else
                        {
                            //Debug.Log("End & Finish " + _initStateItem.uiTotalCommander.name);
                            _initStateItem.uiTotalCommander.FinishAll();
                        }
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

        [PropertySpace(8f)]
        [TableList]
        [LabelText("触发器")]
        public List<UIAnimTrigger> TriggerList = new List<UIAnimTrigger>();

        // 资源加载
        private HashSet<CommonTriggerType> initedTypesSet = new HashSet<CommonTriggerType>();

        /// <summary>播放时缓存类型与结束回调；避免重复播放；当前动画结束后再触发回调。</summary>
        private Dictionary<CommonTriggerType, List<Coroutine>> _timerCoroutineHandlers = new Dictionary<CommonTriggerType, List<Coroutine>>();

        // 记录正在播放的类型
        private HashSet<CommonTriggerType> _playingTypes = new HashSet<CommonTriggerType>();


        private CommonTriggerType GetTriggerTypeByCustomName(string _customName)
        {
            CommonTriggerType result = CommonTriggerType.Custom15;

            if (!string.IsNullOrEmpty(_customName))
            {
                foreach (var _trigger in TriggerList)
                {
                    if (_trigger.customTriggerName == _customName)
                    {
                        result = _trigger.triggerType;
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
        void InitTypeAnims(CommonTriggerType _triggerType)
        {
            if (!initedTypesSet.Contains(_triggerType))
            {
                foreach (var _item in TriggerList)
                {
                    if (_item.triggerType == _triggerType)
                    {
                        foreach (var _uiAnimTrigger in _item.uiTotalCommanderList)
                        {
                            if (_uiAnimTrigger.uiTotalCommander != null && _uiAnimTrigger.uiTotalCommander.transform.parent == null)
                            {
                                GameObject originUIAnimObj = _uiAnimTrigger.uiTotalCommander.gameObject;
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
                                _uiAnimTrigger.uiTotalCommander = uiAnimCommander;
                            }
                        }

                        foreach (var _fxTrigger in _item.fxObjectList)
                        {
                            if (_fxTrigger.fxObject != null)
                            {
                                // 挂载特效 Prefab
                                if (_fxTrigger.fxObject.transform.parent == null)
                                {
                                    // 特效在 UI 前：挂到自己 Transform 下
                                    Transform fxParent = transform;

                                    // 特效在 UI 后：需要多挂一层
                                    if (_fxTrigger.fxLayer == FxUIDepthType.Behind)
                                    {
                                        int thisSiblinIndex = transform.GetSiblingIndex();
                                        GameObject genFxParentObj = new GameObject(_fxTrigger.fxObject.name + "_Root");
                                        genFxParentObj.layer = gameObject.layer;
                                        genFxParentObj.transform.parent = transform.parent;
                                        genFxParentObj.transform.SetSiblingIndex(thisSiblinIndex);

                                        fxParent = genFxParentObj.transform;
                                        fxParent.Reset();
                                        fxParent.transform.position = transform.position;
                                    }

                                    // 若 Inspector 挂的是 Prefab 则先实例化
                                    GameObject originFxObj = _fxTrigger.fxObject;
                                    RectTransform rectTra = originFxObj.GetComponent<RectTransform>();
                                    GameObject fxObject = GameObject.Instantiate(originFxObj, fxParent);
                                    fxObject.name = _fxTrigger.fxObject.name;

                                    // UGUI 点击响应
                                    if (rectTra == null)
                                        fxObject.transform.Reset();

                                    // 实例化后将特效替换 Prefab 引用
                                    _fxTrigger.fxObject = fxObject;
                                }

                                // 若特效带 UIParticle，设置层级
                                var uiParticle = _fxTrigger.fxObject.GetComponent<UIParticle>();
                                if (uiParticle == null)
                                {
                                    uiParticle = _fxTrigger.fxObject.AddComponent<UIParticle>();
                                    uiParticle.ignoreCanvasScaler = false;
                                    uiParticle.scale = 1f;
                                    uiParticle.RefreshParticles();
                                }

                                _fxTrigger.fxObject.SetActive(false);
                            }
                        }
                    }
                }

                initedTypesSet.Add(_triggerType);
            }
        }

        // 获取指定类型动画时长（UIAnimator 与 Animation 取最大）
        public float GetTriggerTypeAnimLength(CommonTriggerType _triggerType)
        {
            float result = 0;

            foreach (var _trigger in TriggerList)
            {
                if (_trigger.triggerType == _triggerType)
                {
                    foreach (var _uiAnimTrigger in _trigger.uiTotalCommanderList)
                    {
                        if (_uiAnimTrigger != null && _uiAnimTrigger.uiTotalCommander != null)
                        {
                            var uiAnimLength = _uiAnimTrigger.delay + _uiAnimTrigger.uiTotalCommander.GetAnimationLength();
                            if (uiAnimLength > result)
                            {
                                result = uiAnimLength;
                            }
                        }
                    }

                    foreach (var _unityAnimTrigger in _trigger.unityAnimationList)
                    {
                        if (_unityAnimTrigger != null && _unityAnimTrigger.animation != null)
                        {

                            AnimationClip targetClip = _unityAnimTrigger.targetClip;
                            // 按 clip 长度
                            if (targetClip == null)
                                targetClip = _unityAnimTrigger.animation.clip;

                            if (targetClip == null)
                                continue;

                            var unityAnimLength = _unityAnimTrigger.delay + targetClip.length;
                            if (unityAnimLength > result)
                            {
                                result = unityAnimLength;
                            }
                        }
                    }

                    // 暂未实现：按总时长结束回调
                    foreach (var _fxObjTrigger in _trigger.fxObjectList)
                    {
                        if(_fxObjTrigger != null && _fxObjTrigger.fxObject != null)
                        {
                            Animation[] animations = _fxObjTrigger.fxObject.GetComponentsInChildren<Animation>();
                            foreach (var ani in animations)
                            {
                                if (ani.clip == null)
                                    continue;

                                float aniLength = _fxObjTrigger.delay + ani.clip.length;
                                if(aniLength > result)
                                    result = aniLength;
                            }
                        }    
                   
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 播放指定类型，调用各动画子脚本
        /// 使用 TimeScale 时 PlaySpeed 才生效
        /// </summary>
        /// <param name="_triggerType">触发类型</param>
        /// <param name="_onFinishCallBack">结束回调</param>
        /// <param name="playSpeed">播放倍率</param>
        /// <param name="useTimeScale">是否使用 Unity TimeScale</param>
        public void PlayAll(CommonTriggerType _triggerType, Action _onFinishCallBack = null, float playSpeed = 1f, bool useTimeScale = true)
        {
            SetTriggerPlaySpeed(_triggerType, playSpeed, useTimeScale);
            Play(_triggerType, _onFinishCallBack, playSpeed, useTimeScale);
        }

        /// <summary>
        /// 使用 CustomName 播放指定动画
        /// </summary>
        /// <param name="_triggerCustomName">自定义触发名</param>
        /// <param name="_onFinishCallBack">结束回调</param>
        /// <param name="playSpeed">播放倍率</param>
        /// <param name="useTimeScale">是否使用 Unity TimeScale</param>
        public void PlayAllByCustomName(string _triggerCustomName, Action _onFinishCallBack = null, float playSpeed = 1f, bool useTimeScale = true)
        {
            PlayAll(GetTriggerTypeByCustomName(_triggerCustomName), _onFinishCallBack, playSpeed, useTimeScale);
        }


        private void CheckStopPlaying(CommonTriggerType _triggerType)
        {
            if (StopPlayingTypeAnims)
            {
                foreach (var plyingType in _playingTypes)
                {
                    FinishAll(plyingType);
                }
                _playingTypes.Clear();

                _playingTypes.Add(_triggerType);
            }
        }


        // 播放指定类型的所有动画
        private void Play(CommonTriggerType _triggerType, Action _onFinishCallBack, float playSpeed, bool useTimeScale)
        {
            ResetTimerHandlers(_triggerType);
            InitTypeAnims(_triggerType);
            CheckStopPlaying(_triggerType);

            foreach (var _trigger in TriggerList)
            {
                if (_trigger.triggerType == _triggerType)
                {
                    PlayOneTriggerEvent(_trigger);
                }
            }

            if (_onFinishCallBack != null)
            {
                var animLength = GetTriggerTypeAnimLength(_triggerType);

                if (playSpeed > 0)
                {
                    animLength = animLength / playSpeed;
                }

                RegistTimerHandler(_triggerType, Defer.Seconds(animLength, () =>
                {
                    _onFinishCallBack.InvokeSafely();
                }, useTimeScale));

            }
        }

        public void SetTriggerPlaySpeed(CommonTriggerType _triggerType, float playSpeed, bool useTimeScale)
        {
            foreach (var _trigger in TriggerList)
            {
                if (_trigger.triggerType == _triggerType)
                {
                    _trigger.playSpeed = playSpeed;
                    _trigger.useTimeScale = useTimeScale;
                }
            }
        }

        // 重置指定类型的所有动画到初始状态
        public void ResetAll(CommonTriggerType _triggerType ,bool isFromDisable = false)
        {
            ResetTimerHandlers(_triggerType);
            InitTypeAnims(_triggerType);
            foreach (var _trigger in TriggerList)
            {
                if (_trigger.triggerType == _triggerType)
                {
                    if (isFromDisable)
                    {
                        if(_trigger.IsResetToInitialAfterDisable)
                            ResetOneTriggerEvent(_trigger);
                    }
                    else
                    {
                        ResetOneTriggerEvent(_trigger);
                    }
                }
            }
        }

        public void ResetAllByCustomName(string _triggerCustomName)
        {
            ResetAll(GetTriggerTypeByCustomName(_triggerCustomName));
        }

        public void SetCommonTriggerDelay(CommonTriggerType type, float delay)
        {
            foreach (var _item in TriggerList)
            {
                if (_item.triggerType == type)
                {
                    foreach (var item1 in _item.uiTotalCommanderList)
                    {
                        item1.delay = delay;
                    }
                }
            }
        }

        public UIAnimatorMovement GetTargetMoveMentAnimator(CommonTriggerType type, Transform trans)
        {
            foreach (var _item in TriggerList)
            {
                if (_item.triggerType == type)
                {
                    foreach (var item1 in _item.uiTotalCommanderList)
                    {
                        var allAnimator = item1.uiTotalCommander.AllUIAnimators;
                        foreach (var item2 in allAnimator)
                        {
                            if ((item2 is UIAnimatorMovement movement)&& movement.Target.transform== trans)
                            {
                                return movement;
                            }
                        }
                    }
                }
            }
            return null;
        }

        // 结束指定类型的所有动画到完成状态
        public void FinishAll(CommonTriggerType _triggerType)
        {
            ResetTimerHandlers(_triggerType);
            InitTypeAnims(_triggerType);
            foreach (var _trigger in TriggerList)
            {
                if (_trigger.triggerType == _triggerType)
                {
                    FinishOneTriggerEvent(_trigger);
                }
            }
        }

        public void FinishAllByCustomName(string _triggerCustomName)
        {
            FinishAll(GetTriggerTypeByCustomName(_triggerCustomName));
        }

        // 播放一个 Trigger 下的动画（UIAnim + UnityAnim + Fx）
        public void PlayOneTriggerEvent(UIAnimTrigger _trigger)
        {
            // 非 Init 状态：点预览不会 Init，在此补 Init
            InitTypeAnims(_trigger.triggerType);

            ResetOneTriggerEvent(_trigger);

            // 播放 UI 动画
            if (_trigger.uiTotalCommanderList != null && _trigger.uiTotalCommanderList.Count > 0)
            {
                foreach (var _uiAnimTrigger in _trigger.uiTotalCommanderList)
                {
                    if (_uiAnimTrigger.uiTotalCommander != null)
                    {
                        if (_uiAnimTrigger.delay > 0)
                        {
                            RegistTimerHandler(_trigger.triggerType, Defer.Seconds(_uiAnimTrigger.delay / _trigger.playSpeed, () =>
                             {
                                 PlayOneTriggerEvent_UIAnim(_trigger, _uiAnimTrigger);
                             }, _trigger.useTimeScale));
                        }
                        else
                        {
                            PlayOneTriggerEvent_UIAnim(_trigger, _uiAnimTrigger);
                        }
                    }
                }
            }

            // 播放 Unity 动画
            if (_trigger.unityAnimationList != null && _trigger.unityAnimationList.Count > 0)
            {
                foreach (var _unityAnimTrigger in _trigger.unityAnimationList)
                {
                    if (_unityAnimTrigger.animation != null)
                    {
                        AnimationClip targetClip = _unityAnimTrigger.targetClip;
                        // 按 clip 长度
                        if(targetClip == null)
                            targetClip = _unityAnimTrigger.animation.clip;

                        if (targetClip == null)
                            continue;

                        AnimationState state = _unityAnimTrigger.animation[targetClip.name];
                        if (state == null)
                            continue;

                        state.speed = _trigger.playSpeed;
                        if (!_trigger.useTimeScale)
                        {
                            state.speed = Time.timeScale == 0 ? 0 : state.speed / Time.timeScale;
                        }

                        if (_unityAnimTrigger.delay > 0)
                        {
                            RegistTimerHandler(_trigger.triggerType, Defer.Seconds(_unityAnimTrigger.delay / _trigger.playSpeed, () =>
                            {
                                _unityAnimTrigger.animation.Play(targetClip.name, PlayMode.StopAll);
                            }, _trigger.useTimeScale));
                        }
                        else
                        {
                            _unityAnimTrigger.animation.Play(targetClip.name, PlayMode.StopAll);
                        }
                    }
                }
            }

            // 播放特效
            if (_trigger.fxObjectList != null && _trigger.fxObjectList.Count > 0)
            {
                foreach (var _fxTrigger in _trigger.fxObjectList)
                {
                    if (_fxTrigger.fxObject != null)
                    {
                        if (_fxTrigger.delay > 0)
                        {
                            RegistTimerHandler(_trigger.triggerType, Defer.Seconds(_fxTrigger.delay / _trigger.playSpeed, () =>
                            {
                                PlayOneTriggerEvent_FxObject(_trigger, _fxTrigger);
                            }, _trigger.useTimeScale));
                        }
                        else
                        {
                            PlayOneTriggerEvent_FxObject(_trigger, _fxTrigger);
                        }
                    }
                }
            }

            // 播放音效
            if (_trigger.soundList != null && _trigger.soundList.Count > 0)
            {
                foreach (var _soundObject in _trigger.soundList)
                {
                    string wwiseEvent = _soundObject.wwiseEvent;
                    if (!string.IsNullOrEmpty(wwiseEvent))
                    {
                        if (_soundObject.delay > 0)
                        {
                            RegistTimerHandler(_trigger.triggerType, Defer.Seconds(_soundObject.delay / _trigger.playSpeed, () =>
                            {
                                //WwiseManager.Play2DEvent(wwiseEvent);
                            }, _trigger.useTimeScale));
                        }
                        else
                        {
                            //WwiseManager.Play2DEvent(wwiseEvent);
                        }
                    }
                }
            }
        }

        private void PlayOneTriggerEvent_UIAnim(UIAnimTrigger ower, UIAnimTrigger_UIAnim _uiAnimTrigger)
        {
            if (ForceUIAnimTargetSelf)
            {
                _uiAnimTrigger.uiTotalCommander.Target = gameObject;
            }
            _uiAnimTrigger.uiTotalCommander.PlaySpeed = ower.playSpeed;
            _uiAnimTrigger.uiTotalCommander.UseTimeScale = ower.useTimeScale;
            _uiAnimTrigger.uiTotalCommander.PlayAll();
        }

        private void PlayOneTriggerEvent_FxObject(UIAnimTrigger owner, UIAnimTrigger_FxObject _fxTrigger)
        {
            GameObject fxObject = _fxTrigger.fxObject;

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
        public void ResetOneTriggerEvent(UIAnimTrigger _trigger)
        {
            foreach (var _uiAnim in _trigger.uiTotalCommanderList)
            {
                if (_uiAnim.uiTotalCommander)
                {
                    _uiAnim.uiTotalCommander.ResetAll();
                }
            }

            // Reset Unity 动画
            if (_trigger.unityAnimationList != null && _trigger.unityAnimationList.Count > 0)
            {
                foreach (var _unityAnimTrigger in _trigger.unityAnimationList)
                {
                    if (_unityAnimTrigger.animation != null)
                    {
                        foreach (AnimationState state in _unityAnimTrigger.animation)
                        {
                            _unityAnimTrigger.animation.Play(state.name);
                            state.normalizedTime = 0;
                            if (Application.isPlaying)
                            {
                                _unityAnimTrigger.animation.Sample();
                            }
                            state.enabled = false;
                        }
                    }
                }
            }

            StopOneTriggerFx(_trigger);
        }

        // Finish 一个 Trigger 下的动画
        public void FinishOneTriggerEvent(UIAnimTrigger _trigger)
        {
            StopOneTriggerFx(_trigger);

            foreach (var _uiAnim in _trigger.uiTotalCommanderList)
            {
                if (_uiAnim.uiTotalCommander)
                {
                    _uiAnim.uiTotalCommander.FinishAll();
                }
            }

            // Finish Unity 动画
            if (_trigger.unityAnimationList != null && _trigger.unityAnimationList.Count > 0)
            {
                foreach (var _unityAnimTrigger in _trigger.unityAnimationList)
                {
                    if (_unityAnimTrigger.animation != null)
                    {
                        foreach (AnimationState state in _unityAnimTrigger.animation)
                        {
                            _unityAnimTrigger.animation.Play(state.name);
                            state.normalizedTime = 1;
                            if (Application.isPlaying)
                            {
                                _unityAnimTrigger.animation.Sample();
                            }
                            state.enabled = false;
                        }
                    }
                }
            }
        }

        // 停止音效
        void StopOneTriggerFx(UIAnimTrigger _trigger)
        {
            if (initedTypesSet.Contains(_trigger.triggerType))
            {
                if (_trigger.fxObjectList != null && _trigger.fxObjectList.Count > 0)
                {
                    foreach (var _triggerFxObj in _trigger.fxObjectList)
                    {
                        if (_triggerFxObj.fxObject)
                        {
                            _triggerFxObj.fxObject.SetActive(false);
                        }
                    }
                }
            }
        }

        private float lastEnableAnimTime = 0;
        void Start()
        {
            PlayAll(CommonTriggerType.OnStart);
        }


        void OnEnable()
        {
            PlayEnableAnims();
        }


        private void OnDisable()
        {
            ResetAllInitAnims(true);
            ResetAllTimerHandlers();
            
            lastEnableAnimTime = 0;
        }


        private void OnDestroy()
        {
            //ResetAllInitAnims();
            ResetAllTimerHandlers();
        }

        public void PlayEnableAnims(Action callBack = null)
        {
            // 0.1 秒之内只触发一次
            if (Time.realtimeSinceStartup - lastEnableAnimTime > 0.1f)
            {
                // Reset OnEnable，保证界面开始时处于正确状态
                FinishAll(CommonTriggerType.OnDisable);
                ResetAll(CommonTriggerType.OnEnable);
                lastEnableAnimTime = Time.realtimeSinceStartup;
                PlayAll(CommonTriggerType.OnEnable, callBack);
            }
        }

        public bool HasDisableAnim()
        {
            bool isHave = false;
            foreach (var _trigger in TriggerList)
            {
                if (_trigger.triggerType == CommonTriggerType.OnDisable)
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
            foreach (var _trigger in TriggerList)
            {
                if (_trigger.triggerType == CommonTriggerType.OnEnable)
                {
                    isHave = true;
                    break;
                }
            }

            return isHave;
        }

        public void PlayDisableAnims(Action callBack = null)
        {
            // Reset OnDisable，保证界面关闭时处于正确状态
            FinishAll(CommonTriggerType.OnEnable);
            ResetAll(CommonTriggerType.OnDisable);
            PlayAll(CommonTriggerType.OnDisable, callBack);
        }


        /// <summary>
        /// 获取指定 type 类型的时长
        /// </summary>
        /// <param name="_triggerType"></param>
        private void ResetTimerHandlers(CommonTriggerType _triggerType)
        {
            if(_timerCoroutineHandlers.ContainsKey(_triggerType))
            {
                var handlerList = _timerCoroutineHandlers[_triggerType];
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


        /// <summary>
        /// 重置所有 Init 的动画
        /// </summary>
        private void ResetAllInitAnims(bool isFromDisable = false)
        {
            foreach (var initType in initedTypesSet)
            {
                ResetAll(initType , isFromDisable);
            }
        }
        


        /// <summary>
        /// 重置记录的所有回调计时
        /// </summary>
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


        /// <summary>
        /// 记录并注册新的 timerHandle
        /// </summary>
        /// <param name="_triggerType"></param>
        /// <param name="handle"></param>
        private void RegistTimerHandler(CommonTriggerType _triggerType, Coroutine handle)
        {
            if (!_timerCoroutineHandlers.ContainsKey(_triggerType))
                _timerCoroutineHandlers[_triggerType] = new List<Coroutine>();
            _timerCoroutineHandlers[_triggerType].Add(handle);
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