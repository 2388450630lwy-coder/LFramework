using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class PassEvent : MonoBehaviour, IPointerClickHandler
{
    //监听点击
    public void OnPointerClick(PointerEventData eventData)
    {
        //事件穿透
        PassCurEvent(eventData, ExecuteEvents.pointerClickHandler);
    }
    private void PassCurEvent<T>(PointerEventData data, ExecuteEvents.EventFunction<T> function) where T : IEventSystemHandler
    {
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        var current = data.pointerCurrentRaycast.gameObject;
        for (int i = 0; i < results.Count; i++)
        {
            //点击穿透到下一个物体
            if (current != results[i].gameObject)
            {
                ExecuteEvents.Execute(results[i].gameObject, data, function);
                break;
            }
        }
    }
}
