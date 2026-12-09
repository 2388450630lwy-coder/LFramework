using UnityEngine;

namespace Game.Core.UI.View
{
    public abstract class BaseGUI
    {
        private bool _isInited;
        private Transform _transform;

        public Transform Transform => _transform;
        public GameObject GameObject => _transform != null ? _transform.gameObject : null;
        public RectTransform RectTransform => _transform as RectTransform;
        public Transform Main { get; private set; }

        public void Bind(Transform root)
        {
            _transform = root;
            Awake();
        }

        public virtual void Awake()
        {
            if (_isInited || _transform == null)
                return;

            Main = Transform.Find("Main");
            _isInited = true;
            FindComponents();
        }

        protected abstract void FindComponents();
    }
}
