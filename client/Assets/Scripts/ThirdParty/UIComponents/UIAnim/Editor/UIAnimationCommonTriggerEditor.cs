using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using Coffee.UIExtensions;
using UIComponents;

namespace UIComponents.UIAnim.Editor
{
    [CustomEditor(typeof(UIAnimationCommonTrigger), true)]
    public class UIAnimationCommonTriggerEditor : OdinEditor
    {
        UIAnimationCommonTrigger commonTrigger;
        private void OnEnable()
        {
            ClearAllEditorAnims();
            commonTrigger = target as UIAnimationCommonTrigger;
            foreach (var _trigger in commonTrigger.TriggerList)
            {
                _trigger.OnTypeChange = OnTriggerTypeChange;
                _trigger.OnPreview = OnTriggerPreviewClicked;
                _trigger.OnReset = OnTriggerResetClicked;
                _trigger.OnFinish = OnTriggerFinishClicked;
            }
            if (!Application.isPlaying)
            {
                EditorApplication.update += EditorUpdate;
            }
        }

        private void OnDisable()
        {
            ClearAllEditorAnims();
            commonTrigger = target as UIAnimationCommonTrigger;
            foreach (var _trigger in commonTrigger.TriggerList)
            {
                _trigger.OnTypeChange = null;
                _trigger.OnPreview = null;
                _trigger.OnReset = null;
                _trigger.OnFinish = null;
            }
            EditorApplication.update -= EditorUpdate;
            if (UIAnimSimulateRootObj != null)
            {
                GameObject.DestroyImmediate(UIAnimSimulateRootObj);
            }
            if (AnimationMode.InAnimationMode())
            {
                AnimationMode.StopAnimationMode();
            }
        }
        List<UIAnimatorMovementRelative> relativeAnimList = new List<UIAnimatorMovementRelative>();
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            // 初始状态按钮回调
            foreach (var _initItem in commonTrigger.InitStateItemList)
            {
                _initItem.OnBeginEndChange = commonTrigger.InitUIState;
            }
            // trigger按钮回调 & 处理特效 & 记录相对位移动画List
            relativeAnimList.Clear();
            foreach (var _trigger in commonTrigger.TriggerList)
            {
                if (_trigger.OnPreview == null)
                {
                    _trigger.OnPreview = OnTriggerPreviewClicked;
                }
                if (_trigger.OnReset == null)
                {
                    _trigger.OnReset = OnTriggerResetClicked;
                }
                if (_trigger.OnFinish == null)
                {
                    _trigger.OnFinish = OnTriggerFinishClicked;
                }
                // 处理特效
                if (!Application.isPlaying)
                {
                    if (_trigger.fxObjectList != null && _trigger.fxObjectList.Count > 0)
                    {
                        foreach (var _fxTrigger in _trigger.fxObjectList)
                        {
                            GameObject fxObject = _fxTrigger.fxObject;
                            if (fxObject != null)
                            {
                                // 特效上不能含有UGUI组件，否则无法添加UIParticle脚本
                                if (fxObject.GetComponent<UIParticle>() == null && fxObject.GetComponent<Graphic>() != null)
                                {
                                    EditorUtility.DisplayDialog("", "Effects must not contain UGUI components on the root.", "OK");
                                    _fxTrigger.fxObject = null;
                                }
                                else
                                {
                                    // 拖入场景的特效设为 Default 层
                                    if (fxObject.transform.parent != null)
                                    {
                                        _fxTrigger.fxLayer = UIAnimationCommonTrigger.FxUIDepthType.Default;
                                    }
                                }
                            }
                        }
                    }
                }
                // 记录位移动画，并判断是否有位移动画在播放
                if (_trigger.uiTotalCommanderList != null && _trigger.uiTotalCommanderList.Count > 0)
                {
                    foreach (var _totalCmd in _trigger.uiTotalCommanderList)
                    {
                        var uiAnimators = _totalCmd.uiTotalCommander.AllUIAnimators;
                        foreach (var _uiAnimator in uiAnimators)
                        {
                            var relativeAnimator = _uiAnimator as UIAnimatorMovementRelative;
                            if (relativeAnimator != null)
                            {
                                relativeAnimList.Add(relativeAnimator);
                            }
                        }
                    }
                }
            }
            // 更新相对位移动画的初始位置
            // if (relativeAnimList.Count > 0)
            // {
            //     foreach (var _relateiveMoveAnim in relativeAnimList)
            //     {
            //         _relateiveMoveAnim.OtherMoveAnimatorPlaying = moveAnimsPlaying;
            //         if (!_relateiveMoveAnim.NeedLockEditor && !moveAnimsPlaying)
            //         {
            //             _relateiveMoveAnim.RecordPostions();
            //         }
            //     }
            // }
        }
        /// <summary>
        /// 单个的trigger预览
        /// 包含 UIAnimator列表  UnityAnim列表 FxObject列表
        /// </summary>
        /// <param name="_trigger"></param>
        void OnTriggerPreviewClicked(UIAnimationCommonTrigger.UIAnimTrigger _trigger)
        {
            Debug.Log("Preview animation: " + _trigger.triggerType);
            if (Application.isPlaying)
            {
                commonTrigger.PlayOneTriggerEvent(_trigger);
            }
            else
            {
                OnTriggerResetClicked(_trigger);
                if (_trigger.uiTotalCommanderList.Count > 0)
                {
                    foreach (var _uiAnimTrigger in _trigger.uiTotalCommanderList)
                    {
                        if (_uiAnimTrigger.uiTotalCommander)
                        {
                            if (_uiAnimTrigger.delay > 0)
                            {
                                _uiAnimTrigger.uiTotalCommander.EmpReset();
                                // UIAnimatorMovementRelative 仅 Play 时第一帧正确
                                foreach (var uiAnimator in _uiAnimTrigger.uiTotalCommander.AllUIAnimators)
                                {
                                    if (uiAnimator as UIAnimatorMovementRelative)
                                    {
                                        uiAnimator.Play();
                                    }
                                }
                                delayedUIAnimList.Add(_uiAnimTrigger);
                                uiAnimStartTime = EditorApplication.timeSinceStartup;
                            }
                            else
                            {
                                PreviewOneUIAnim(_uiAnimTrigger);
                            }
                        }
                    }
                }
                if (_trigger.unityAnimationList.Count > 0)
                {
                    maxAnimationTime = 0;
                    unityAnimClipDic.Clear();
                    foreach (var _unityAnimTrigger in _trigger.unityAnimationList)
                    {
                        if (_unityAnimTrigger.animation)
                        {
                            //初始化_unityAnimTrigger.targetClip
                            if (_unityAnimTrigger.targetClip == null)
                            {
                                var clips = AnimationUtility.GetAnimationClips(_unityAnimTrigger.animation.gameObject);
                                if (clips.Length > 0)
                                {
                                    //设置目标targetClip为默认clip或者列表第一个clip
                                    _unityAnimTrigger.targetClip = _unityAnimTrigger.animation.clip != null ? _unityAnimTrigger.animation.clip : clips[0];
                                }
                            }
                            if(_unityAnimTrigger.targetClip != null)
                            {
                                unityAnimClipDic.Add(_unityAnimTrigger, _unityAnimTrigger.targetClip);
                                if (_unityAnimTrigger.targetClip.length + _unityAnimTrigger.delay > maxAnimationTime)
                                {
                                    maxAnimationTime = _unityAnimTrigger.targetClip.length + _unityAnimTrigger.delay;
                                }
                            }
                        }
                    }
                    if (unityAnimClipDic.Count > 0)
                    {
                        // 开始模拟Unity Animation
                        preAniTime = EditorApplication.timeSinceStartup;
                        runAniTime = 0;
                        playingUnityAnim = true;
                    }
                }
                if (_trigger.fxObjectList.Count > 0)
                {
                    fxParticleDic.Clear();
                    fxAnimationDic.Clear();
                    maxFxTime = 0;
                    foreach (var _fxTrigger in _trigger.fxObjectList)
                    {
                        if (_fxTrigger == null)
                            continue;
                        //非运行状态下prefab不做预览
                        if(_fxTrigger.fxObject.transform.parent == null)
                        {
                            Debug.LogErrorFormat("{0}是prefab，非未运行状态下不能预览效果",_fxTrigger.fxObject.name);
                            continue;
                        }
                        var particleList = _fxTrigger.fxObject.GetComponentsInChildren<ParticleSystem>();
                         var animations =  _fxTrigger.fxObject.GetComponentsInChildren<Animation>();
                        foreach (var _oneParticle in particleList)
                        {
                            _oneParticle.Simulate(0);
                            if (!fxParticleDic.ContainsKey(_fxTrigger))
                                fxParticleDic[_fxTrigger] = new List<ParticleSystem>() { _oneParticle };
                            else
                                fxParticleDic[_fxTrigger].Add(_oneParticle);
                        }
                        foreach (var ani in animations)
                        {
                            if (ani.clip != null)
                            {
                                if (!fxAnimationDic.ContainsKey(_fxTrigger))
                                    fxAnimationDic[_fxTrigger] = new List<Animation>() { ani };
                                else
                                    fxAnimationDic[_fxTrigger].Add(ani);
                            }
                            else
                                Debug.LogFormat("{0}的Animation默认clip为空", ani.gameObject);
                        }
                        var particleDuration = GetMaxParticleDuration(particleList) + _fxTrigger.delay;
                        var aniDuration = GetMaxAnimationDuration(animations) + _fxTrigger.delay;
                        // 获取最大时长
                        maxFxTime = particleDuration > aniDuration ? particleDuration : aniDuration;
                    }
                    if (fxParticleDic.Count > 0 || fxAnimationDic.Count > 0)
                    {
                        preFxTime = EditorApplication.timeSinceStartup;
                        fxRunTime = 0;
                        playingFxObj = true;
                    }
                }
            }
        }
        /// <summary>
        /// 单个的Trigger重置（回到动画起始位置）
        /// </summary>
        /// <param name="_trigger"></param>
        void OnTriggerResetClicked(UIAnimationCommonTrigger.UIAnimTrigger _trigger)
        {
            if (Application.isPlaying)
            {
                commonTrigger.ResetOneTriggerEvent(_trigger);
            }
            else
            {
                ClearAllEditorAnims();
                StopTriggerCommon(_trigger, true);
            }
        }
        /// <summary>
        /// 单个的Trigger结束（回到动画结束位置）
        /// </summary>
        /// <param name="_trigger"></param>
        void OnTriggerFinishClicked(UIAnimationCommonTrigger.UIAnimTrigger _trigger)
        {
            if (Application.isPlaying)
            {
                commonTrigger.FinishOneTriggerEvent(_trigger);
            }
            else
            {
                ClearAllEditorAnims();
                StopTriggerCommon(_trigger,false);
            }
        }
        /// <summary>
        /// 监听 CommonTriggerType 变化
        /// </summary>
        /// <param name="_trigger"></param>
        void OnTriggerTypeChange(UIAnimationCommonTrigger.UIAnimTrigger _trigger)
        {
          if(_trigger.triggerType == CommonTriggerType.OnClick)
            {
                MaskableGraphic graphic =  commonTrigger.GetComponent<MaskableGraphic>();
                if(graphic == null)
                {
                    bool show = EditorUtility.DisplayDialog("Hint", "Click events require a Graphic. Add one?", "OK", "Cancel");
                    if (show)
                        commonTrigger.gameObject.AddComponent<UIImage>();
                    else
                        _trigger.triggerType = CommonTriggerType.OnEnable;
                }
            }
        }
        /// <summary>
        /// 清除预览生成的数据
        /// </summary>
        void ClearAllEditorAnims()
        {
            // 清除在播的 UI 动画
            ClearSimulateRoot();
            // 清除延迟的 UI 动画
            delayedUIAnimList.Clear();
            // 清除UnityAnim预览数据
            playingUnityAnim = false;
            unityAnimClipDic.Clear();
            //清除Fx预览数据
            playingFxObj = false;
            fxParticleDic.Clear();
            fxAnimationDic.Clear();
        }
        /// <summary>
        /// 停止当前所有类型的预览
        /// </summary>
        /// <param name="_trigger"></param>
        /// <param name="isReset">true 回到第一帧，false 回到最后一帧</param>
        void StopTriggerCommon(UIAnimationCommonTrigger.UIAnimTrigger _trigger, bool isReset = true)
        {
            ClearAllEditorAnims();
            // 重置UnityAnim
            if (_trigger.unityAnimationList.Count > 0)
            {
                foreach (var _unityAnimTrigger in _trigger.unityAnimationList)
                {
                    if (_unityAnimTrigger == null || _unityAnimTrigger.animation == null)
                        continue;
                    //初始化_unityAnimTrigger.targetClip
                    if (_unityAnimTrigger.targetClip == null)
                    {
                        var clips = AnimationUtility.GetAnimationClips(_unityAnimTrigger.animation.gameObject);
                        if (clips.Length > 0)
                        {
                            //设置目标targetClip为默认clip或者列表第一个clip
                            _unityAnimTrigger.targetClip = _unityAnimTrigger.animation.clip != null ? _unityAnimTrigger.animation.clip : clips[0];
                        }
                    }
                    if (_unityAnimTrigger.targetClip != null)
                    {
                        AnimationState state = _unityAnimTrigger.animation[_unityAnimTrigger.targetClip.name];
                        _unityAnimTrigger.animation.Play(state.name);
                        state.normalizedTime = isReset ? 0 : 1;
                        _unityAnimTrigger.animation.Sample();
                        state.enabled = false;
                    }
                }
            }
            // 清除特效
            if (_trigger.fxObjectList.Count > 0)
            {
                foreach (var _fxTrigger in _trigger.fxObjectList)
                {
                    if (_fxTrigger == null)
                        continue;
                    var particleList = _fxTrigger.fxObject.GetComponentsInChildren<ParticleSystem>();
                    var animationList = _fxTrigger.fxObject.GetComponentsInChildren<Animation>();
                    foreach (var _oneParticle in particleList)
                    {
                        _oneParticle.Simulate(isReset ? 0f : _oneParticle.GetParticleDuration());
                    }
                    foreach (var ani in animationList)
                    {
                        if ( ani.clip != null)
                        {
                            AnimationState state = ani[ani.clip.name];
                            ani.Play(state.name);
                            state.normalizedTime = isReset ? 0 : 1;
                            ani.Sample();
                            state.enabled = false;
                        }
                    }
                }
            }
            if (_trigger.uiTotalCommanderList.Count > 0)
            {
                foreach (var _uiAnimTrigger in _trigger.uiTotalCommanderList)
                {
                    if (_uiAnimTrigger.uiTotalCommander)
                    {
                        ResetOrFinishUIAnim(_uiAnimTrigger, isReset);
                    }
                }
            }
        }
        /// <summary>
        /// 预览UIAnimator
        /// </summary>
        /// <param name="_uiAnimTrigger"></param>
        void PreviewOneUIAnim(UIAnimationCommonTrigger.UIAnimTrigger_UIAnim _uiAnimTrigger)
        {
            GameObject uiAnimObject = _uiAnimTrigger.uiTotalCommander.gameObject;
            if (PrefabUtility.IsPartOfPrefabAsset(uiAnimObject))
            {
                // 如果是Prefab，则实例化出来再模拟
                var UIAnimInstanceObj = GameObject.Instantiate(uiAnimObject);
                UIAnimInstanceObj.transform.parent = GetUIAnimSimulateRoot().transform;
                var UIAnimtorInstance = UIAnimInstanceObj.GetComponent<UIAnimatorTotalCommander>();
                UIAnimtorInstance.Target = commonTrigger.gameObject;
                if (!commonTrigger.ForceUIAnimTargetSelf)
                {
                    Debug.LogError("Prefab 类型的 UIAnim 应把目标设为 Trigger 所在 GameObject。");
                }
                UIAnimtorInstance.EmpPlay();
            }
            else
            {
                if (commonTrigger.ForceUIAnimTargetSelf)
                {
                    _uiAnimTrigger.uiTotalCommander.Target = commonTrigger.gameObject;
                }
                _uiAnimTrigger.uiTotalCommander.EmpPlay();
            }
        }
        /// <summary>
        /// 重置或结束UIAnimator
        /// </summary>
        /// <param name="_uiAnimTrigger"></param>
        /// <param name="isReset"></param>
        void ResetOrFinishUIAnim(UIAnimationCommonTrigger.UIAnimTrigger_UIAnim _uiAnimTrigger, bool isReset = true)
        {
            GameObject uiAnimObject = _uiAnimTrigger.uiTotalCommander.gameObject;
            if (PrefabUtility.IsPartOfPrefabAsset(uiAnimObject))
            {
                // 如果是Prefab，则实例化出来再执行操作
                var UIAnimInstanceObj = GameObject.Instantiate(uiAnimObject);
                UIAnimInstanceObj.transform.parent = GetUIAnimSimulateRoot().transform;
                var UIAnimtorInstance = UIAnimInstanceObj.GetComponent<UIAnimatorTotalCommander>();
                if (commonTrigger.ForceUIAnimTargetSelf)
                {
                    UIAnimtorInstance.Target = commonTrigger.gameObject;
                }
                if (isReset)
                {
                    UIAnimtorInstance.EmpReset();
                }
                else
                {
                    UIAnimtorInstance.EmpFinish();
                }
            }
            else
            {
                if (commonTrigger.ForceUIAnimTargetSelf)
                {
                    _uiAnimTrigger.uiTotalCommander.Target = commonTrigger.gameObject;
                }
                if (isReset)
                {
                    _uiAnimTrigger.uiTotalCommander.EmpReset();
                }
                else
                {
                    _uiAnimTrigger.uiTotalCommander.EmpFinish();
                }
            }
        }
        // 模拟UIAnimation的根结点
        private static GameObject UIAnimSimulateRootObj;
        /// <summary>
        /// 预览 UIAnimator Prefab 根节点
        /// </summary>
        /// <returns></returns>
        public static GameObject GetUIAnimSimulateRoot()
        {
            if (UIAnimSimulateRootObj == null)
            {
                UIAnimSimulateRootObj = GameObject.Find("UIAnimSimulateRoot");
                if (UIAnimSimulateRootObj == null)
                {
                    GameObject obj = new GameObject();
                    obj.transform.parent = null;
                    obj.name = "UIAnimSimulateRoot";
                    UIAnimSimulateRootObj = obj;
                }
            }
            return UIAnimSimulateRootObj;
        }
        /// <summary>
        /// 清除预览UIAnimator Prefab 时根目录下的类容
        /// </summary>
        private static void ClearSimulateRoot()
        {
            if (UIAnimSimulateRootObj != null)
            {
                Transform childTrans = UIAnimSimulateRootObj.transform;
                for (int i = childTrans.childCount - 1; i >= 0; i--)
                {
                    GameObject.DestroyImmediate(childTrans.GetChild(i).gameObject);
                }
            }
        }
        /// <summary>
        /// 非运行时模拟Update
        /// </summary>
        private void EditorUpdate()
        {
            PlayDelayedUIAnimator();
            PlayAnimation();
            PlayFxObject();
        }
        #region 非运行时模拟 延时的 UIAnimator
        private List<UIAnimationCommonTrigger.UIAnimTrigger_UIAnim> delayedUIAnimList = new List<UIAnimationCommonTrigger.UIAnimTrigger_UIAnim>();

        private double uiAnimStartTime = 0;

        private void PlayDelayedUIAnimator()
        {
            if (delayedUIAnimList.Count > 0)
            {
                for (int i = delayedUIAnimList.Count - 1; i >= 0; i--)
                {
                    if (EditorApplication.timeSinceStartup - uiAnimStartTime >= delayedUIAnimList[i].delay)
                    {
                        PreviewOneUIAnim(delayedUIAnimList[i]);
                        delayedUIAnimList.RemoveAt(i);
                    }
                }
            }
        }
        #endregion
        #region 非运行时模拟animation
        private Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim, AnimationClip> unityAnimClipDic = new Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_UnityAnim, AnimationClip>();

        private double preAniTime = 0;

        private float runAniTime = 0;

        private float maxAnimationTime = 0;

        private bool playingUnityAnim = false;

        private void PlayAnimation()
        {
            if (playingUnityAnim)
            {
                var delta = EditorApplication.timeSinceStartup - preAniTime;
                preAniTime = EditorApplication.timeSinceStartup;
                //启动an
                if (!AnimationMode.InAnimationMode())
                    AnimationMode.StartAnimationMode();
                foreach (var _pair in unityAnimClipDic)
                {
                    var animTrigger = _pair.Key;
                    var animClip = _pair.Value;
                    float animTime = Mathf.Clamp(runAniTime - animTrigger.delay, 0, animClip.length);
                    if (animTime > 0)
                    {
                        AnimationMode.SampleAnimationClip(animTrigger.animation.gameObject, animClip, animTime);
                    }
                }
                runAniTime += (float)delta;
                if (runAniTime >= maxAnimationTime)
                {
                    runAniTime = 0;
                    playingUnityAnim = false;
                    unityAnimClipDic.Clear();
                }
            }
        }
        #endregion
        #region 非运行时模拟播放 UIAnimTrigger_FxObject 下的粒子和 Animation
        private bool playingFxObj = false;

        private float maxFxTime = 0;

        private double preFxTime = 0;

        private float fxRunTime = 0;

        private Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_FxObject, List<ParticleSystem>> fxParticleDic = new Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_FxObject, List<ParticleSystem>>();

        private Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_FxObject, List<Animation>> fxAnimationDic = new Dictionary<UIAnimationCommonTrigger.UIAnimTrigger_FxObject, List<Animation>>();

        private void PlayFxObject()
        {
            if (playingFxObj)
            {
                var delta = EditorApplication.timeSinceStartup - preFxTime;
                preFxTime = EditorApplication.timeSinceStartup;
                if (!AnimationMode.InAnimationMode())
                    AnimationMode.StartAnimationMode();
                foreach (var item in fxParticleDic)
                {
                    if(fxRunTime - item.Key.delay > 0)
                    {
                        item.Value.ForEach(particle =>
                        {
                            particle.Simulate((float)delta, false, false, true);
                            SceneView.lastActiveSceneView.camera.Render();
                        });
                    }
                }
                foreach (var item in fxAnimationDic)
                {
                    item.Value.ForEach(ani =>
                    {
                        float animTime = Mathf.Clamp(fxRunTime - item.Key.delay, 0, ani.clip.length);
                        AnimationMode.SampleAnimationClip(ani.gameObject, ani.clip, animTime);
                    });
                }
                fxRunTime += (float)delta;
                if (fxRunTime >= maxFxTime)
                {
                    fxRunTime = 0;
                    playingFxObj = false;
                    fxParticleDic.Clear();
                    fxAnimationDic.Clear();
                }
            }
        }

        private float GetMaxParticleDuration(ParticleSystem[] particleSystems)
        {
            float maxDuration = 0;
            foreach (ParticleSystem ps in particleSystems)
            {
                float duration = ps.GetParticleDuration();
                if (duration > maxDuration)
                {
                    maxDuration = duration;
                }
            }
            return maxDuration;
        }

        private float GetMaxAnimationDuration(Animation[] animations)
        {
            float maxDuration = 0;
            foreach (Animation ani in animations)
            {
                float duration = ani.clip.length;
                if (duration > maxDuration)
                {
                    maxDuration = duration;
                }
            }
            return maxDuration;
        }
        #endregion
    }
}
