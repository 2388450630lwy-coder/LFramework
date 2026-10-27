using UnityEngine;
using UnityEngine.Assertions;

namespace UIComponents.UIAnim
{
    [RequireComponent(typeof(UIAnimatorTotalCommander))]
    public abstract class UIAnimator : MonoBehaviour
    {
        [SerializeField]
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
                if (target != value)
                {
                    target = value;
                }
            }
        }
        public GameObject realTarget { get { return target; } }

        // 循环模式
        public enum ELoopMode
        {
            ONCE, LOOP, PINGPONG, LOOP_INCLUDEDELAY
        }
        public ELoopMode LoopMode = ELoopMode.ONCE;

        // 插值方式
        public enum EInterpolateMode
        {
            Ease,
            IndependentEase,
            Curve,
        }
        public EInterpolateMode InterpolateMode = EInterpolateMode.Ease;

        public EaseManager.EaseType[] EaseTypes;

        protected virtual void OnStop() { }
        protected virtual void OnPlay() { }         // 开始播放（|> / 预览），delay 刚开始
        protected virtual void OnStartPlay() { }    // delay 过后真正开始播放

        public float AnimationDelay = 0f;
        public float AnimationLength = 0.5f;
        public float LoopInterval = 0.0f;

        // 最低 Delta 0.1f；编辑模式限速
        protected float maxDeltaTime = 0.1f;

        // 播放速度
        [System.NonSerialized]
        public float PlaySpeed = 1.0f;

        // 动画是否受TimeScale影响
        [System.NonSerialized]
        public bool UseTimeScale = true;

        public enum EState
        {
            STOP, DELAY, PLAY, INTERVAL, PINGPONG
        }
        private EState state = EState.STOP;
        public EState State
        {
            get
            {
                return state;
            }
            protected set
            {
                if (state == value)
                    return;

                EState old = state;
                state = value;
                if (OnStateChanged != null)
                    OnStateChanged(this, old, value);
            }
        }

        [System.Serializable]
        public class CurveWrapper
        {
            public AnimationCurve Curve = new AnimationCurve();
        }

        [SerializeField]
        private CurveWrapper[] curves;

        public void SetCurves(CurveWrapper[] _curves)
        {
            curves = _curves;
        }

        public virtual void DupCurve(int index)
        {
            for (int i = 0; i < curves.Length; i++)
                if (i != index)
                    curves[i].Curve = new AnimationCurve(curves[index].Curve.keys);
        }

        protected float interpolationArg;

        public System.Action<UIAnimator, EState, EState> OnStateChanged;
        public System.Action<UIAnimator> DisposableOnFinish;

        protected UIAnimator(int curveCount)
        {
            // 曲线
            curves = new CurveWrapper[curveCount];
            for (int i = 0; i < curveCount; i++)
            {
                curves[i] = new CurveWrapper();
            }

            // 默认插值方式
            EaseTypes = new EaseManager.EaseType[curveCount];
            for (int i = 0; i < curveCount; i++)
            {
                EaseTypes[i] = EaseManager.EaseType.Linear;
            }

            // 插值结果
            args = new float[curves.Length];
        }

        public bool IsPlaying()
        {
            return State != EState.STOP;
        }

        void OnDestroy()
        {
            OnStateChanged = null;
            DisposableOnFinish = null;
        }

        public virtual bool Play()
        {
            if (!this.enabled)
            {
                return true;
            }

            if (IsPlaying())
            {
                Finish();
            }
            interpolationArg = 0;
            OnPlay();
            internalInterpolate(0);
            State = EState.DELAY;
            return true;
        }

        public virtual void Finish()
        {
            if (!this.enabled)
            {
                return;
            }

            interpolationArg = 0;
            internalInterpolate(1);
            State = EState.STOP;
            OnStop();

            System.Action<UIAnimator> cache = DisposableOnFinish;
            DisposableOnFinish = null;
            if (cache != null)
                cache(this);
        }

        public virtual void Stop()
        {
            if (!this.enabled)
            {
                return;
            }

            interpolationArg = 0;
            State = EState.STOP;
            OnStop();
        }

        public virtual void ResetToInitialState()
        {
            if (!this.enabled)
            {
                return;
            }

            interpolationArg = 0;
            internalInterpolate(0);
            State = EState.STOP;
        }

        private System.DateTime prevUpdate;
        protected float getDeltaTime()
        {
            float result = 0;
            if (Application.isPlaying)
            {
                if (UseTimeScale)
                {
                    result = Time.deltaTime * PlaySpeed;
                }
                else
                {
                    result = Time.unscaledDeltaTime * PlaySpeed;
                }
            }
            else
            {
                System.DateTime thisUpdate = System.DateTime.Now;
                float deltaTime = (float)(thisUpdate - prevUpdate).TotalSeconds;
                prevUpdate = thisUpdate;
                result = deltaTime;
            }
            return result;

        }

        protected void Animate()
        {
            if (!IsPlaying() || AnimationLength.AlmostEquals(0, 1e-6f))
                return;

            float deltaTime = getDeltaTime();

            //maxDeltaTime = 0.1时，意味着最低也要有10帧（目前只对编辑模式下做此限制）
            if (!Application.isPlaying)
            {
                if (deltaTime > maxDeltaTime)
                {
                    deltaTime = maxDeltaTime;
                }
            }

            switch (State)
            {
                case EState.DELAY:
                    interpolationArg += deltaTime / AnimationDelay;
                    if (interpolationArg > 1)
                    {
                        interpolationArg = 0;
                        OnStartPlay();
                        State = EState.PLAY;
                    }
                    break;
                case EState.PLAY:
                    interpolationArg += deltaTime / AnimationLength;
                    if (interpolationArg < 1)
                    {
                        internalInterpolate(interpolationArg);
                        break;
                    }

                    switch (LoopMode)
                    {
                        case ELoopMode.ONCE:
                            Finish();
                            break;
                        case ELoopMode.LOOP:
                        case ELoopMode.LOOP_INCLUDEDELAY:
                            interpolationArg = 0;
                            internalInterpolate(1);
                            State = EState.INTERVAL;
                            break;
                        case ELoopMode.PINGPONG:
                            interpolationArg = 2 - interpolationArg;
                            internalInterpolate(interpolationArg);
                            State = EState.PINGPONG;
                            break;
                    }
                    break;
                case EState.PINGPONG:
                    interpolationArg -= deltaTime / AnimationLength;
                    if (interpolationArg > 0)
                    {
                        internalInterpolate(interpolationArg);
                    }
                    else
                    {
                        // the loop mode must be pingpong
                        interpolationArg = 0;
                        internalInterpolate(0);
                        State = EState.INTERVAL;
                    }
                    break;
                case EState.INTERVAL:
                    if (LoopInterval.AlmostEquals(0, 1e-6f))
                    {
                        interpolationArg = 2; // just force switch state
                    }
                    else
                    {
                        interpolationArg += deltaTime / LoopInterval;
                    }

                    if (interpolationArg > 1)
                    {
                        interpolationArg = 0;

                        if (LoopMode == ELoopMode.LOOP)
                        {
                            OnStartPlay();
                            State = EState.PLAY;
                        }
                        else
                        {
                            Play();
                        }
                    }
                    break;
            }
        }

        protected abstract void Interpolate(params float[] args);
        protected float[] args;

        protected void internalInterpolate(float timeArg)
        {
            if (InterpolateMode == EInterpolateMode.Ease)
            {
                // 统一插值用 EaseTypes[0]
                var easeFunc = EaseManager.ToEaseFunction(EaseTypes[0]);
                var easeResult = easeFunc.Invoke(timeArg, 1f, 0f, 0f);

                for (int i = 0; i < EaseTypes.Length; i++)
                {
                    args[i] = easeResult;
                }
            }
            else if (InterpolateMode == EInterpolateMode.IndependentEase)
            {
                // 分别插值
                for (int i = 0; i < EaseTypes.Length; i++)
                {
                    var easeFunc = EaseManager.ToEaseFunction(EaseTypes[i]);
                    args[i] = easeFunc.Invoke(timeArg, 1f, 0f, 0f);
                }
            }
            else
            {
                // 曲线分别插值
                for (int i = 0; i < curves.Length; i++)
                {
                    args[i] = curves[i].Curve.Evaluate(timeArg);
                }
            }
            Interpolate(args);
        }

        public virtual void CopyTo(UIAnimator target)
        {
            Assert.IsNotNull(target);
            Assert.AreEqual(target.curves.Length, curves.Length);

            target.Target = Target;
            target.LoopMode = LoopMode;
            for (int i = 0; i < curves.Length; i++)
                target.curves[i] = curves[i];
            target.AnimationDelay = AnimationDelay;
            target.AnimationLength = AnimationLength;
            target.LoopInterval = LoopInterval;
            target.maxDeltaTime = maxDeltaTime;
        }

        public void Start()
        {
            //if (AutoPlay)
            //    Play();
        }

        public void Update()
        {
            Animate();
            OnUpdate();
        }

        public virtual void OnUpdate() { }


        /// <summary>
        /// 外部传入 timeArg（秒）
        /// </summary>
        /// <param name="timeArg"></param>
        public void Animate(float timeArg)
        {
            if (timeArg > 1)
                timeArg = 0;
            interpolationArg = AnimationLength * timeArg;
            internalInterpolate(interpolationArg);
        }


        #region 编辑器序列化数据，运行时不需要
#if UNITY_EDITOR

        // Inspector 背景色
        [HideInInspector]
        public Color inspectBgColor = Color.white;

        // Inspector 默认背景色
        [HideInInspector]
        public Color inspectDefaultColor = Color.white;

        //Inspcector 是否展开
        [HideInInspector]
        public bool expand = true;

        private void Reset()
        {
            inspectBgColor = RandomColor();
            inspectDefaultColor = UnityEditor.EditorGUIUtility.isProSkin ? Color.black : Color.white;
        }

        public Color RandomColor()
        {
            UnityEngine.Random.State oldState = UnityEngine.Random.state;
            UnityEngine.Random.InitState(GetHashCode());
            Color col = new Color(UnityEngine.Random.Range(0.6f, 1f), UnityEngine.Random.Range(0.6f, 1f), UnityEngine.Random.Range(0.6f, 1f));
            UnityEngine.Random.state = oldState;
            return col;
        }

#endif

        #endregion
    }
}