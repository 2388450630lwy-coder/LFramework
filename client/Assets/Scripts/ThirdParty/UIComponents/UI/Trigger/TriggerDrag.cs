using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class TriggerDrag : TriggerBase,IDragHandler ,IDropHandler,IEndDragHandler,IBeginDragHandler
{
    public EventTrigger.TriggerEveFunc onBeginDrag;
    public EventTrigger.TriggerEveFunc onDrag;
    public EventTrigger.TriggerEveFunc onDrop;
    public EventTrigger.TriggerEveFunc onEndDrag;


    public void OnBeginDrag(PointerEventData eventData)
    {
        if (onBeginDrag != null)
        {
            onBeginDrag.Invoke(eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (onDrag != null)
        {
            onDrag.Invoke(eventData);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (onDrop != null)
        {
            onDrop.Invoke(eventData);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (onEndDrag != null)
        {
            onEndDrag.Invoke(eventData);
        }
    }

    public override void Clear()
    {
        onBeginDrag = null;
        onDrop = null;
        onDrag = null;
        onEndDrag = null;
    }
}
