/*********************************************************************************************************************
 Methods:     // 播放组内所有动画
              public void PlayAll(System.Action onFinishCallback = null)

              // 重置动画组到初始状态
              public void ResetAll()

              // 重置动画组到结束状态
              public void FinishAll()

              // 暂停动画组
              public void StopAll()

              // 是否正在播放
              public bool IsPlaying

              // 播放速度
              public float PlaySpeed

              // 是否受 TimeScale 影响
              public bool UseTimeScale

              // 获取动画组时长（改 PlaySpeed 后需重新取时长）
              public float GetAnimationLength()
  
 ********************************************************************************************************************/

using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorTotalCommander")]
    public class UIAnimatorTotalCommander : MonoBehaviour
    {
        // 是否控制子节点上的 UI 动画（改此值后重新编译；非 const 以便保留另一分支供切换）
        public static bool CONTROL_CHILD_UIANIMATORS = true;

        // 动画目标，不指定则用自身 GameObject
        private GameObject target;
        public GameObject Target
        {
            get
            {
                if (target == null)
                {
                    target = gameObject;
                }
                return target;
            }
            set
            {
                target = value;
                SetChildrenTarget(target);
            }
        }

        [SerializeField]
        private UIAnimator[] _animators;

        public UIAnimator[] AllUIAnimators
        {
            get
            {
                if (_animators != null && _animators.Length > 0)
                    return _animators;

                UIAnimator[] result;
                if (CONTROL_CHILD_UIANIMATORS)
                {
                    result = GetComponentsInChildren<UIAnimator>();
                }
                else
                {
                    result = GetComponents<UIAnimator>();
                }
                return result;
            }
        }

        public UIAnimator[] DelayDescendingUIAnimators
        {
            get
            {
                var allAnimators = AllUIAnimators;
                if (ReferenceEquals(allAnimators, _animators))
                    allAnimators = (UIAnimator[])allAnimators.Clone();

                Array.Sort(allAnimators, (a1, a2) => a2.AnimationDelay.CompareTo(a1.AnimationDelay));
                return allAnimators;
            }
        }

        // 播放速度
        public float PlaySpeed
        {
            get
            {
                return playSpeed;
            }
            set
            {   
                if (value > 0)
                {
                    playSpeed = value;
                }
                else
                {
                    Debug.LogError("Play speed can not < 0");
                    return;
                }
                
                foreach (UIAnimator animator in AllUIAnimators)
                {
                    animator.PlaySpeed = playSpeed;
                }
            }
        }
        private float playSpeed = 1.0f;

        // 是否受 TimeScale 影响
        public bool UseTimeScale
        {
            get
            {
                return useTimeScale;
            }
            set
            {
                useTimeScale = value;
                foreach (UIAnimator animator in AllUIAnimators)
                {
                    animator.UseTimeScale = useTimeScale;
                }
            }
        }
        private bool useTimeScale = true;


        private UIAnimator _critical = null;
        private System.Action _playFinishedCallback = null;

        public static float GetAnimationLength(UIAnimator animator)
        {
            if (animator.LoopMode == UIAnimator.ELoopMode.ONCE)
                return (animator.AnimationDelay + animator.AnimationLength) / animator.PlaySpeed;
            else
                return (animator.AnimationDelay + animator.AnimationLength + animator.LoopInterval) / animator.PlaySpeed;
        }

        public bool IsPlaying
        {
            get
            {
                foreach (UIAnimator animator in AllUIAnimators)
                    if (animator.IsPlaying())
                        return true;
                return false;
            }
        }

        public void PlayAll(System.Action onFinishCallback = null)
        {
            float maxLength = 0;
            UIAnimator critical = null;
            SetCriticleAnimation(null);

            foreach (UIAnimator animator in DelayDescendingUIAnimators)
            {
                animator.OnStateChanged = null;

                //Debug.Log("Animator:" + animator.GetType() + " Dealy:" + animator.AnimationDelay);

                animator.ResetToInitialState();
                animator.Play();

                // Calculate the key animation
                float length = GetAnimationLength(animator);
                if (maxLength < length || critical == null)
                {
                    maxLength = length;
                    critical = animator;
                }
            }

            if (critical != null)
            {
                SetCriticleAnimation(critical);
                _playFinishedCallback = onFinishCallback;
            }
            else
            {
                UnityEngine.Debug.LogError("Cannot find criticle UIAnimator: " + gameObject.name);
            }
        }

        private void SetChildrenTarget(GameObject _targetObj)
        {
            foreach (UIAnimator animator in AllUIAnimators)
            {
                animator.Target = _targetObj;
            }
        }

        public float GetAnimationLength()
        {
            float maxLength = 0;
            foreach (UIAnimator animator in AllUIAnimators)
            {
                float length = GetAnimationLength(animator);
                if (maxLength < length)
                    maxLength = length;
            }
            return maxLength;
        }

        public void StopAll()
        {
            foreach (UIAnimator animator in AllUIAnimators)
                animator.Stop();
        }

        public void ResetAll()
        {
            foreach (UIAnimator animator in DelayDescendingUIAnimators)
                animator.ResetToInitialState();
        }

        public void FinishAll()
        {
            foreach (UIAnimator animator in AllUIAnimators)
                animator.Finish();
        }

        private void criticleAnimatorStateChanged(UIAnimator cirtical, UIAnimator.EState oldState, UIAnimator.EState newState)
        {
            //UnityEngine.Debug.Log(cirtical.gameObject.name + "@" + oldState.ToString() + "@" + newState.ToString());
            if (oldState != UIAnimator.EState.PLAY)
                return;

            SetCriticleAnimation(null);
            _playFinishedCallback.InvokeSafely();
            _playFinishedCallback = null;
        }

        private void SetCriticleAnimation(UIAnimator keyAnimator)
        {
            if (_critical == keyAnimator)
                return;

            if (_critical != null)
                _critical.OnStateChanged = null;

            _critical = keyAnimator;
            if (_critical != null)
                _critical.OnStateChanged = criticleAnimatorStateChanged;
        }

        void OnDisable()
        {
            SetCriticleAnimation(null);
        }

        void OnDestroy()
        {
            SetCriticleAnimation(null);
            _playFinishedCallback = null;
        }


        /// <summary>
        /// 播放到指定时间
        /// </summary>
        /// <param name="timeArg">秒</param>
        public void Play(float timeArg, System.Action onFinishCallback = null)
        {
            float maxLength = 0;
            UIAnimator critical = null;
            SetCriticleAnimation(null);

            foreach (UIAnimator animator in AllUIAnimators)
            {
                animator.OnStateChanged = null;
                animator.ResetToInitialState();
                animator.Animate(timeArg);

                // Calculate the key animation
                float length = GetAnimationLength(animator);
                if (maxLength < length || critical == null)
                {
                    maxLength = length;
                    critical = animator;
                }
            }

            if (critical != null)
            {
                SetCriticleAnimation(critical);
                _playFinishedCallback = onFinishCallback;
            }
            else
            {
                UnityEngine.Debug.LogError("Cannot find criticle UIAnimator: " + gameObject.name);
            }
        }
    }
}