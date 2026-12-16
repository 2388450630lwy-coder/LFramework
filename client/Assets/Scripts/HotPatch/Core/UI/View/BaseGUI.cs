using UnityEngine;

namespace Game.Core.UI.View
{
    public abstract class BaseGUI
    {
        public Transform Transform { get; private set; }
        public GameObject GameObject => Transform != null ? Transform.gameObject : null;
        public RectTransform RectTransform => Transform as RectTransform;
        public Transform Main { get; private set; }

        public void Bind(Transform root)
        {
            if (root == null || root == Transform)
                return;

            Transform = root;
            Main = root.Find("Main");
            FindComponents();
        }

        protected abstract void FindComponents();
    }
}
