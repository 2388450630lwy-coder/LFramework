using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorMovementRelative")]
    public class UIAnimatorMovementRelative : UIAnimator
    {
        public UIAnimatorMovementRelative() : base(3)
        {

        }

        public bool CurrentPosAsTarget = true;

        public RectTransform RectTransform
        {
            get
            {
                return Target.GetComponent<RectTransform>();
            }
        }

        public Vector3 InitialPosition;
        public Vector3 TargetPosition;
        public Vector3 RelativePosition;

        public bool IsFinishResetPos = false;

        public bool OtherMoveAnimatorPlaying = false;

        public bool NeedLockEditor
        {
            get
            {
                return Application.isPlaying && !CurrentPosAsTarget && !IsFinishResetPos;
            }
        }

        private void relativeMoveReset()
        {
            Vector3 targetPos = Vector3.zero;
            if (CurrentPosAsTarget)
            {
                targetPos = TargetPosition;
            }
            else
            {
                targetPos = InitialPosition;
            }


            if (RectTransform != null)
            {
                RectTransform.anchoredPosition3D = targetPos;
            }
            else
            {
                Target.transform.SetLocalPosition(targetPos);
            }
        }

        public override bool Play()
        {
#if UNITY_EDITOR
            // 记录相对位移的初始位置
            if (!Application.isPlaying && !IsPlaying() && !OtherMoveAnimatorPlaying)
            {
                RecordPostions();
            }
#endif

            return base.Play();
        }

        public override void Finish()
        {
            base.Finish();

            if (!NeedLockEditor || (IsFinishResetPos && Application.isPlaying))
            {
                relativeMoveReset();
            }
        }

        public override void Stop()
        {
            base.Stop();

            if (!NeedLockEditor)
            {
                relativeMoveReset();
            }
        }

        public override void ResetToInitialState()
        {
            base.ResetToInitialState();

            if (!NeedLockEditor)
            {
                relativeMoveReset();
            }
        }

        protected override void Interpolate(params float[] args)
        {
            if (RectTransform != null)
            {
                // 对 AnchoredPosition 插值
                Vector3 pos = Vector3X.LerpUnclamped(InitialPosition, TargetPosition, args);
                RectTransform.anchoredPosition3D = pos;
            }
            else
            {
                // 对 Transform.localPosition 插值
                Vector3 pos = Vector3X.LerpUnclamped(InitialPosition, TargetPosition, args);
                Target.transform.SetLocalPosition(pos);
            }
        }

        public void RecordPostions()
        {
            Vector3 nowPos = Target.transform.localPosition;
            Vector3 relatePos = Target.transform.localPosition + RelativePosition;

            if (RectTransform != null)
            {
                Vector3 anchoredPos = RectTransform.anchoredPosition3D;
                nowPos = anchoredPos;
                relatePos = anchoredPos + RelativePosition;
            }

            if (CurrentPosAsTarget)
            {
                if (TargetPosition != nowPos)
                {
                    TargetPosition = nowPos;
                }
                if (InitialPosition != relatePos)
                {
                    InitialPosition = relatePos;
                }
            }
            else
            {
                if (InitialPosition != nowPos)
                {
                    InitialPosition = nowPos;
                }
                if (TargetPosition != relatePos)
                {
                    TargetPosition = relatePos;
                }
            }
        }
    }
}