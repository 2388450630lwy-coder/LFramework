using UnityEngine;
using UIComponents;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorImageColor")]
    public class UIAnimatorImageColor : UIAnimator
    {
        public UIAnimatorImageColor() : base(1)
        {

        }

        public UIImage m_UIImage;

        public UIImage image
        {
            get
            {
                if (m_UIImage != null)
                    return m_UIImage;

                m_UIImage = Target.GetComponent<UIImage>();
                return m_UIImage;
            }
        }

        public Color InitialColor = new Color(1, 1, 1);
        public Color TargetColor = new Color(1, 1, 1);
        public Gradient ColorGradient = new Gradient();

        protected override void Interpolate(params float[] args)
        {
            if (image != null)
            {
                float arg = args[0];
                image.color = ColorGradient.Evaluate(arg);
            }
        }
    }
}
