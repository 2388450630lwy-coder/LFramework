using UnityEngine;
using UnityEngine.EventSystems;

public class SpeedTriggerPress : TriggerBase, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IEndDragHandler ,IDragHandler ,IPointerEnterHandler
{
    public EventTrigger.TriggerEveFunc onPointDown;
    public EventTrigger.TriggerEveFunc onPointerUp;
    public EventTrigger.TriggerEveFunc onPress;
    public bool isChild = false;  
                                   
    // 间隔时间
    public float durationThreshold = 0.5f;
    // 到达最大频率需要的时间
    public float accelerationTime = 2f;
    // 每秒最多执行多少次
    public float maxFrequency = 20f;
    
    private float timePressStarted = 0;
    
    private float lastPressTime = 0; 
    
    private bool isPointerDown;
                                   
    private bool isDrag;
                                   
    private PointerEventData curPressEventData;
                                   
    private float currentDurationThreshold;
    public void OnPointerDown(PointerEventData eventData)
    {
        if (isChild) 
        {
            eventData.Use(); 
        }
                                   
        curPressEventData = eventData;
        timePressStarted = Time.realtimeSinceStartup;
        lastPressTime = Time.realtimeSinceStartup;
        isPointerDown = true;
        currentDurationThreshold = durationThreshold;
        
        if (onPointDown != null)
        {
            onPointDown.Invoke(eventData);
        }
    }
                                   
                                   
    public void OnPointerUp(PointerEventData eventData)
    {
        ForceResetState();
        
        if (onPointerUp != null)
        {
            onPointerUp.Invoke(eventData);
        }
    }
                                   
    void Update()
    {
        if (!gameObject.activeInHierarchy) 
        {
            ForceResetState();
            return;
        }
        
        if (isPointerDown && onPress != null && !isDrag)
        {
            float timePressed = Time.realtimeSinceStartup - timePressStarted;
            currentDurationThreshold = CalculateCurrentThreshold(timePressed);
            if (Time.realtimeSinceStartup - lastPressTime > currentDurationThreshold)
            {
                // Debug.Log($"{gameObject.name}: 触发长按 {isPointerDown}  {isDrag}");
                onPress.Invoke(curPressEventData);
                lastPressTime = Time.realtimeSinceStartup; 
            }
        }
    }
    
    private float CalculateCurrentThreshold(float timePressed)
    {
        if (accelerationTime <= 0)
        {
            return durationThreshold;
        } 

        if (timePressed >= accelerationTime)
        {
            return 1.0f / maxFrequency;
        }
        else
        {
            // 在加速时间内，从初始值线性插值到最小值
            float normalizedTime = timePressed / accelerationTime;
            float minDurationThreshold = 1.0f / maxFrequency;
            return Mathf.Lerp(durationThreshold, minDurationThreshold, normalizedTime);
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
    
    public void OnDrag(PointerEventData eventData)
    {
        isDrag = true;                                
    }
    
    public void OnEndDrag(PointerEventData eventData)
    {
        isDrag = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!gameObject.activeInHierarchy) return;
        if (isPointerDown)
        {
            // 强制结束当前长按
            OnPointerUp(eventData);
        }
    }
    
    public void ForceResetState()
    {
        isPointerDown = false;
        isDrag = false;
        curPressEventData = null;  // 清理事件数据
        timePressStarted = 0f;     // 重置时间
        lastPressTime = 0f;
        currentDurationThreshold = durationThreshold; // 恢复默认间隔
    }
}
        
