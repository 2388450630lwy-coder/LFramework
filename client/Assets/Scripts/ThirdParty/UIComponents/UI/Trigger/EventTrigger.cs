using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class EventTrigger
{
    public delegate void TriggerEveFunc(PointerEventData eventData);

    ///////////////////////////// AddTrigger /////////////////////////////
    public static void SetTriggerClick(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerClick triggerClick = gameObject.GetComponent<TriggerClick>();
        if (triggerClick == null)
        {
            triggerClick = gameObject.AddComponent<TriggerClick>();
        }
        triggerClick.onClick += triggerFunc;
    }

    public static void SetTriggerDoubleClick(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerClick triggerClick = gameObject.GetComponent<TriggerClick>();
        if (triggerClick == null)
        {
            triggerClick = gameObject.AddComponent<TriggerClick>();
        }
        triggerClick.onDoubleClick += triggerFunc;
    }

    public static void SetTriggerPress(GameObject gameObject, TriggerEveFunc triggerFunc ,float durationThreshold = 1f)
    {
        TriggerPress triggerPress = gameObject.GetComponent<TriggerPress>();
        if (triggerPress == null)
        {
            triggerPress = gameObject.AddComponent<TriggerPress>();
        }
        triggerPress.durationThreshold = durationThreshold;
        triggerPress.onPress += triggerFunc;
    }

    public static void SetTriggerDown(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerPress triggerPress = gameObject.GetComponent<TriggerPress>();
        if (triggerPress == null)
        {
            triggerPress = gameObject.AddComponent<TriggerPress>();
        }
        triggerPress.onPointDown += triggerFunc;
    }

    public static void SetTriggerUp(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerPress triggerPress = gameObject.GetComponent<TriggerPress>();
        if (triggerPress == null)
        {
            triggerPress = gameObject.AddComponent<TriggerPress>();
        }
        triggerPress.onPointerUp += triggerFunc;
    }

    public static void SetTriggerBeginDrag(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag == null)
        {
            triggerDrag = gameObject.AddComponent<TriggerDrag>();
        }
        triggerDrag.onBeginDrag += triggerFunc;
    }

    public static void SetTriggerOnDrag(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag == null)
        {
            triggerDrag = gameObject.AddComponent<TriggerDrag>();
        }
        triggerDrag.onDrag += triggerFunc;
    }

    public static void SetTriggerEndDrag(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag == null)
        {
            triggerDrag = gameObject.AddComponent<TriggerDrag>();
        }
        triggerDrag.onEndDrag += triggerFunc;
    }

    public static void SetTriggerOnDrop(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag == null)
        {
            triggerDrag = gameObject.AddComponent<TriggerDrag>();
        }
        triggerDrag.onDrop += triggerFunc;
    }

    public static void SetTriggerOnEnter(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerEnter triggerEnter = gameObject.GetComponent<TriggerEnter>();
        if (triggerEnter == null)
        {
            triggerEnter = gameObject.AddComponent<TriggerEnter>();
        }
        triggerEnter.onPointerEnter += triggerFunc;
    }

    public static void SetTriggerOnExit(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerEnter triggerEnter = gameObject.GetComponent<TriggerEnter>();
        if (triggerEnter == null)
        {
            triggerEnter = gameObject.AddComponent<TriggerEnter>();
        }
        triggerEnter.onPointerExit += triggerFunc;
    }

 
    public static SpeedTriggerPress SetSpeedTriggerPress(GameObject gameObject, TriggerEveFunc triggerFunc ,float durationThreshold = 0.5f , float accelerationTime = 2f, float maxFrequency = 20f,bool isChild = false )
    {
        SpeedTriggerPress speedTriggerPress = gameObject.GetComponent<SpeedTriggerPress>();
        if (speedTriggerPress == null)
        {
            speedTriggerPress = gameObject.AddComponent<SpeedTriggerPress>();
        }
        speedTriggerPress.isChild = isChild;
        speedTriggerPress.durationThreshold = durationThreshold;
        speedTriggerPress.accelerationTime = accelerationTime;
        speedTriggerPress.maxFrequency = maxFrequency;
        speedTriggerPress.onPress += triggerFunc;
        return speedTriggerPress;
    }

    public static SpeedTriggerPress SetSpeedTriggerDown(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        SpeedTriggerPress speedTriggerPress = gameObject.GetComponent<SpeedTriggerPress>();
        if (speedTriggerPress == null)
        {
            speedTriggerPress = gameObject.AddComponent<SpeedTriggerPress>();
        }
        speedTriggerPress.onPointDown += triggerFunc;
        return speedTriggerPress;
    }

    public static SpeedTriggerPress SetSpeedTriggerUp(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        SpeedTriggerPress speedTriggerPress = gameObject.GetComponent<SpeedTriggerPress>();
        if (speedTriggerPress == null)
        {
            speedTriggerPress = gameObject.AddComponent<SpeedTriggerPress>();
        }
        speedTriggerPress.onPointerUp += triggerFunc;
        return speedTriggerPress;
    }

    ///////////////////////////// RemoveTrigger /////////////////////////////

    public static void RemoveTriggerClick(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerClick triggerClick = gameObject.GetComponent<TriggerClick>();
        if (triggerClick != null)
        {
            triggerClick.onClick -= triggerFunc;
        }
    }

    public static void RemoveTriggerDoubleClick(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerClick triggerClick = gameObject.GetComponent<TriggerClick>();
        if (triggerClick != null)
        {
            triggerClick.onDoubleClick -= triggerFunc;
        }
    }

    public static void RemoveTriggerPress(GameObject gameObject, TriggerEveFunc triggerFunc, float durationThreshold = 1f)
    {
        TriggerPress triggerPress = gameObject.GetComponent<TriggerPress>();
        if (triggerPress != null)
        {
            triggerPress.onPress -= triggerFunc;
        }
    }

    public static void RemoveTriggerDown(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerPress triggerPress = gameObject.GetComponent<TriggerPress>();
        if (triggerPress != null)
        {
            triggerPress.onPointDown -= triggerFunc;
        }
        
    }

    public static void RemoveTriggerUp(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerPress triggerPress = gameObject.GetComponent<TriggerPress>();
        if (triggerPress != null)
        {
            triggerPress.onPointerUp -= triggerFunc;
        }
        
    }

    public static void RemoveTriggerBeginDrag(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag != null)
        {
            triggerDrag.onBeginDrag -= triggerFunc;
        }
        
    }

    public static void RemoveTriggerOnDrag(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag != null)
        {
            triggerDrag.onDrag -= triggerFunc;
        }
    }

    public static void RemoveTriggerEndDrag(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag != null)
        {
            triggerDrag.onEndDrag -= triggerFunc;
        }
    }

    public static void RemoveTriggerOnDrop(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerDrag triggerDrag = gameObject.GetComponent<TriggerDrag>();
        if (triggerDrag != null)
        {
            triggerDrag.onDrop -= triggerFunc;
        }
    }

    public static void RemoveTriggerOnEnter(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerEnter triggerEnter = gameObject.GetComponent<TriggerEnter>();
        if (triggerEnter != null)
        {
            triggerEnter.onPointerEnter -= triggerFunc;
        }
    }

    public static void RemoveTriggerOnExit(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        TriggerEnter triggerEnter = gameObject.GetComponent<TriggerEnter>();
        if (triggerEnter != null)
        {
            triggerEnter.onPointerExit -= triggerFunc;
        }
    }
    
    public static void RemoveSpeedTriggerPress(GameObject gameObject, TriggerEveFunc triggerFunc, float durationThreshold = 1f)
    {
        SpeedTriggerPress speedTriggerPress = gameObject.GetComponent<SpeedTriggerPress>();
        if (speedTriggerPress != null)
        {
            speedTriggerPress.onPress -= triggerFunc;
        }
    }

    public static void RemoveSpeedTriggerDown(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        SpeedTriggerPress speedTriggerPress = gameObject.GetComponent<SpeedTriggerPress>();
        if (speedTriggerPress != null)
        {
            speedTriggerPress.onPointDown -= triggerFunc;
        }
        
    }

    public static void RemoveSpeedTriggerUp(GameObject gameObject, TriggerEveFunc triggerFunc)
    {
        SpeedTriggerPress speedTriggerPress = gameObject.GetComponent<SpeedTriggerPress>();
        if (speedTriggerPress != null)
        {
            speedTriggerPress.onPointerUp -= triggerFunc;
        }
        
    }
}
