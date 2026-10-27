using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorAlpha")]
    public class UIAnimatorAlpha : UIAnimator
    {
        public UIAnimatorAlpha() : base(1)
        {

        }

        // 动画目标为 CanvasGroup
        private CanvasGroup m_CanvasGroup;

        private CanvasGroup canvasGroup
        {
            get
            {
                if (m_CanvasGroup != null)
                    return m_CanvasGroup;

                m_CanvasGroup = Target.GetComponent<CanvasGroup>();
                if (m_CanvasGroup == null)
                {
                    m_CanvasGroup = Target.AddComponent<CanvasGroup>();
                }
                return m_CanvasGroup;
            }
        }

        public float InitAlpha = 1, TargetAlpha = 1;
        public bool useSelfAlpha = false;

        private bool bStart = false;

        protected override void OnPlay()
        {
            OnStartPlay();
        }

        protected override void OnStartPlay()
        {
            if (bStart)
                return;

            if (useSelfAlpha)
                InitAlpha = canvasGroup.alpha;

            bStart = true;
        }

        protected override void Interpolate(params float[] args)
        {
            float arg = args[0];
            OnStartPlay();
            float alpha = InitAlpha + (TargetAlpha - InitAlpha) * arg;
            canvasGroup.alpha = alpha;
        }
    }
}