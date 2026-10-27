using System;
using UnityEngine;
using System.Collections;

public class Defer : MonoBehaviour
{
    private static Defer runner = null;
    private static Defer runner2 = null;

    public static Defer getRunner()
    {
        if (runner == null)
        {
            GameObject obj = new GameObject();
            obj.transform.parent = null;
            obj.name = "DeferCoroutineRunner";
            runner = obj.AddComponent<Defer>();
        }
        return runner;
    }
    public static Defer getRunner2()
    {
        if (runner2 == null)
        {
            GameObject obj = new GameObject();
            obj.transform.parent = null;
            obj.name = "DeferCoroutineRunner(Dontdestroy)";
            runner2 = obj.AddComponent<Defer>();
            UnityEngine.Object.DontDestroyOnLoad(runner2);
        }
        return runner2;
    }
    public static void Frames(int frameCount, Action task)
    {
        getRunner().StartCoroutine(deferFrames(frameCount, task));
    }

    private static IEnumerator deferFrames(int frameCount, Action task)
    {
        for (int i = 0; i < frameCount; i++)
            yield return null;
        task();
    }


    public static Coroutine Seconds(float seconds, Action task, bool useTimeScale = true)
    {
        return getRunner2().StartCoroutine(deferSeconds(seconds, task, useTimeScale));
    }


    public static void StopSeconds(Coroutine coroutine)
    {
        if (runner2 != null)
            runner2.StopCoroutine(coroutine);
    }




    /// <summary>
    /// 停止计时器
    /// </summary>
    /// <param name="coroutine"></param>
    public static void SecondAlways(float seconds, Action task, bool useTimeScale = true)
    {
        getRunner2().StartCoroutine(deferSeconds(seconds, task, useTimeScale));
    }


    /// <summary>
    /// 停止Always的计时器
    /// </summary>
    /// <param name="coroutine"></param>
    public static void StopSecondAlways(Coroutine coroutine)
    {
        if (runner2 != null)
            getRunner2().StopCoroutine(coroutine);
    }


    /// <summary>
    /// 默认受timeScale控制
    /// </summary>
    /// <returns>IEnumerator</returns>
    private static IEnumerator deferSeconds(float seconds, Action task, bool useTimeScale = true)
    {
        seconds = useTimeScale ? seconds : seconds * Time.timeScale;
        yield return new WaitForSeconds(seconds);
        task?.Invoke();
    }

    public static MonoBehaviour SecondsWithEnd(float seconds, Action task)
    {
        GameObject gb = new GameObject();
        MonoBehaviour a = gb.AddComponent<Defer>();
        a.gameObject.transform.parent = getRunner().gameObject.transform;
        a.StartCoroutine(deferSecondsWithEnd(seconds, task, a));
        return a;

    }

    private static IEnumerator deferSecondsWithEnd(float seconds, Action task, MonoBehaviour mb)
    {
        yield return new WaitForSeconds(seconds);
        task();
        if (mb != null)
        {
            mb.StopAllCoroutines();
            UnityEngine.Object.Destroy(mb.gameObject);
        }
    }
}
