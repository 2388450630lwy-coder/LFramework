using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class TriggerEnter : TriggerBase,IPointerEnterHandler,IPointerExitHandler
{
    public EventTrigger.TriggerEveFunc onPointerEnter;
    public EventTrigger.TriggerEveFunc onPointerExit;


    public void OnPointerEnter(PointerEventData eventData)
    {
        if (onPointerEnter != null)
        {
            onPointerEnter.Invoke(eventData);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (onPointerExit != null)
        {
            onPointerExit.Invoke(eventData);
        }
    }


    public override void Clear()
    {
        
    }

    
}
