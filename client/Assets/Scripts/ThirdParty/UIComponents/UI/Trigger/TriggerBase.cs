using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TriggerBase : MonoBehaviour
{
    private Selectable mSelectable;

    private void Awake()
    {

    }

    //alpha碰撞，图片像素需可读写
    public void SetAlphaCheckEnable(bool value)
    {
        if (mSelectable == null)
        {
            mSelectable = GetComponent<Selectable>();
            if (mSelectable == null)
            {
                Button btn = gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = gameObject.GetComponent<Graphic>();
                mSelectable = btn;
            }
        }

        if (mSelectable != null && mSelectable.targetGraphic != null)
        {
            if (mSelectable.targetGraphic.GetType() == typeof(Image))
            {
                (mSelectable.targetGraphic as Image).alphaHitTestMinimumThreshold = value ? 0.1f : 1;
            }
            else
            {
                Debug.Log(string.Format("Only ImageType Can SetAlphaCheckEnable"));
            }
        }
    }

    public virtual void Clear()
    {
        
    }

    private void OnDestroy()
    {
        Clear();
    }
}
