using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class TriggerClick : TriggerBase, IPointerClickHandler,IPointerDownHandler,IPointerUpHandler
{
    public EventTrigger.TriggerEveFunc onClick;

    public EventTrigger.TriggerEveFunc onDoubleClick;

    /// <summary>
    /// only click 不能有任何拖动
    /// </summary>
    public EventTrigger.TriggerEveFunc onOnlyClick;

    private float durationThreshold = 0.05f;

    private float firstClickTime = 0;

    private float secondClickTime = 0;

    private Vector2 DownPosition;
    /// <summary>
    /// 可以允许的点击事件的误差
    /// </summary>
    [HideInInspector]public float errorDistance = 10f;

    public void OnPointerClick(PointerEventData eventData)
    {
        secondClickTime = Time.realtimeSinceStartup;
        if (secondClickTime - firstClickTime < durationThreshold)
        {
            if (onDoubleClick != null)
            {
                onDoubleClick.Invoke(eventData);
            }
        }
        else
        {
            firstClickTime = Time.realtimeSinceStartup;
        }


        if (onClick != null)
        {
            onClick.Invoke(eventData);
        }
    }


    public override void Clear()
    {
        onClick = null;
        onDoubleClick = null;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        DownPosition = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (Vector2.Distance(DownPosition, eventData.position) < errorDistance)
        {
            onOnlyClick?.Invoke(eventData);
        }
    }
}
