using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class TriggerPress : TriggerBase, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IEndDragHandler ,IDragHandler
{
    public EventTrigger.TriggerEveFunc onPointDown;
    public EventTrigger.TriggerEveFunc onPointerUp;

    public EventTrigger.TriggerEveFunc onPress;

    public float durationThreshold = 1.0f;

    private float timePressStarted = 0;

    private bool isPointerDown;

    private bool isDrag;

    private PointerEventData curPressEventData;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (onPointDown != null)
        {
            onPointDown.Invoke(eventData);
        }

        curPressEventData = eventData;
        timePressStarted = Time.realtimeSinceStartup;
        isPointerDown = true;
    }


    public void OnPointerUp(PointerEventData eventData)
    {
        if (onPointerUp != null)
        {
            onPointerUp.Invoke(eventData);
        }

        isPointerDown = false;
    }

    void Update()
    {
        if (isPointerDown && onPress != null)
        {
            if (Time.realtimeSinceStartup - timePressStarted > durationThreshold && !isDrag)
            {
                onPress.Invoke(curPressEventData);
            }

        }
    }

    public override void Clear()
    {
        onPointDown = null;
        onPointerUp = null;
        onPress = null;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDrag = true;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDrag = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        
    }
}
