#if UNITY_EDITOR

using UnityEngine;

namespace UIComponents.UIAnim
{
    public partial class UIAnimationCommonTrigger
    {

        [ContextMenu("更新全部相对位置")]
        public  void UpdateRelativePosition()
        {
            // 更新相对位移动画的初始位置
            foreach (var trigger in TriggerList)
            {
                if (trigger.uiTotalCommanderList != null && trigger.uiTotalCommanderList.Count > 0)
                {
                    foreach (var _totalCmd in trigger.uiTotalCommanderList)
                    {
                        var uiAnimators = _totalCmd.uiTotalCommander.AllUIAnimators;
                        foreach (var _uiAnimator in uiAnimators)
                        {
                            var relativeAnimator = _uiAnimator as UIAnimatorMovementRelative;
                            if (relativeAnimator != null)
                            {
                                relativeAnimator.RecordPostions();
                            }
                        }
                    }
                }
            }
        }

    }
}

#endif