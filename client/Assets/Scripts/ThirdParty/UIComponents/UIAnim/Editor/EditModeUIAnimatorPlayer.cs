using UnityEditor;
using UnityEngine;
using System.Collections;

namespace UIComponents.UIAnim.Editor
{
    public static class UIAnimatorEditModePlayer
    {
        private static void guardedUpdate(this UIAnimator animator)
        {
            if (animator == null)
                animator.EmpDehook();
            else
            {
                animator.Update();
                EditorApplication.QueuePlayerLoopUpdate();
            }
        }

        private static void looper(UIAnimator animator, UIAnimator.EState oldState, UIAnimator.EState newState)
        {
            if (newState == UIAnimator.EState.STOP)
                animator.Play();
        }

        public static void EmpHook(this UIAnimator animator)
        {
            animator.EmpDehook();
            if (Application.isEditor && !Application.isPlaying)
                EditorApplication.update += animator.guardedUpdate;
        }

        public static void EmpDehook(this UIAnimator animator)
        {
            EditorApplication.update -= animator.guardedUpdate;
            animator.OnStateChanged -= looper;
        }

        public static void EmpPlay(this UIAnimator animator)
        {
            animator.EmpHook();
            animator.Play();
        }

        public static void EmpPlayLoop(this UIAnimator animator)
        {
            animator.EmpHook();
            animator.OnStateChanged += looper;
            animator.Play();
        }

        public static void EmpStop(this UIAnimator animator)
        {
            animator.EmpDehook();
            animator.Stop();
        }

        public static void EmpReset(this UIAnimator animator)
        {
            animator.EmpDehook();
            animator.ResetToInitialState();
        }

        public static void EmpFinish(this UIAnimator animator)
        {
            animator.EmpDehook();
            animator.Finish();
        }
    }
    public static class TotalCommanderEditModePlayer
    {
        private static void looper(this UIAnimatorTotalCommander commander,
            UIAnimator animator, UIAnimator.EState oldState, UIAnimator.EState newState)
        {
            if (oldState == UIAnimator.EState.PLAY)
            {
                foreach (UIAnimator a in commander.AllUIAnimators)
                {
                    a.Play();
                }
            }
        }

        private static float getAnimationLength(UIAnimator animator)
        {
            if (animator.LoopMode == UIAnimator.ELoopMode.ONCE)
                return animator.AnimationDelay + animator.AnimationLength;
            else
                return animator.AnimationDelay + animator.AnimationLength + animator.LoopInterval;
        }

        public static UIAnimator GetCriticalAnimator(this UIAnimatorTotalCommander commander)
        {
            float maxLength = 0;
            UIAnimator critical = null;
            foreach (UIAnimator animator in commander.AllUIAnimators)
            {
                float length = getAnimationLength(animator);
                if (maxLength < length || critical == null)
                {
                    maxLength = length;
                    critical = animator;
                }
            }
            return critical;
        }

        public static void EmpPlay(this UIAnimatorTotalCommander commander)
        {
            UIAnimator critical = commander.GetCriticalAnimator();
            foreach (UIAnimator animator in commander.DelayDescendingUIAnimators)
            {
                animator.EmpDehook();
                animator.OnStateChanged -= commander.looper;
                animator.EmpHook();
                animator.Play();
            }
        }

        public static void EmpPlayLoop(this UIAnimatorTotalCommander commander)
        {
            UIAnimator critical = commander.GetCriticalAnimator();
            foreach (UIAnimator animator in commander.DelayDescendingUIAnimators)
            {
                animator.EmpDehook();
                animator.OnStateChanged -= commander.looper;
                animator.EmpHook();
                animator.Play();
            }
            critical.OnStateChanged += commander.looper;
        }

        public static void EmpStop(this UIAnimatorTotalCommander commander)
        {
            foreach (UIAnimator animator in commander.AllUIAnimators)
            {
                animator.EmpDehook();
                animator.OnStateChanged -= commander.looper;
                animator.Stop();
            }
        }

        public static void EmpReset(this UIAnimatorTotalCommander commander)
        {
            foreach (UIAnimator animator in commander.DelayDescendingUIAnimators)
            {
                animator.EmpDehook();
                animator.OnStateChanged -= commander.looper;
                animator.ResetToInitialState();
            }
        }

        public static void EmpFinish(this UIAnimatorTotalCommander commander)
        {
            foreach (UIAnimator animator in commander.AllUIAnimators)
            {
                animator.EmpDehook();
                animator.OnStateChanged -= commander.looper;
                animator.Finish();
            }
        }
    }
}
