using UnityEngine;
using UnityEngine.UI;

namespace Game.Core.UI.View
{
    public abstract class BaseGUI
    {
        private bool _init;
        private Transform _transform;
        private RectTransform _rectTransform;
        public Transform Transform => _transform;
        public GameObject GameObject => _transform != null ? _transform.gameObject : null;
        public Button BtnPopupBack { get; private set; }
        public Transform Main { get; private set; }

        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null && _transform != null)
                    _rectTransform = _transform as RectTransform;
                return _rectTransform;
            }
        }

        public void Bind(Transform root)
        {
            _transform = root;
            Awake();
        }

        public virtual void Awake()
        {
            if (_init || _transform == null)
                return;

            BtnPopupBack = Transform.FindComponent<Button>("PopupBack");
            Main = Transform.Find("Main");
            _init = true;
            FindComponents();
        }

        protected abstract void FindComponents();
    }
}
