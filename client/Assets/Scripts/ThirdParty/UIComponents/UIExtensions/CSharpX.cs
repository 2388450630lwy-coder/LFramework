using UnityEngine;
using UnityEngine.Assertions;
using System.Text.RegularExpressions;

public static class DelegateX
{
    public static void InvokeSafely(this System.Action action)
    {
        if (action != null)
            try
            {
                action();
            }
            catch (System.Exception e)
            {
                string err = string.Format("Exception thrown while invoking {0}. Stack trace:\n{1}\n======End stack trace=====", action, e.ToString());
                Assert.IsTrue(false, err);
            }
    }

    public static void InvokeSafely<T>(this System.Action<T> action, T t)
    {
        if (action != null)
            try
            {
                action(t);
            }
            catch (System.Exception e)
            {
                string err = string.Format("Exception thrown while invoking {0}. Stack trace:\n{1}\n======End stack trace=====", action, e.ToString());
                Assert.IsTrue(false, err);
            }
    }

    public static void InvokeSafely<T1, T2>(this System.Action<T1, T2> action, T1 t1, T2 t2)
    {
        if (action != null)
            try
            {
                action(t1, t2);
            }
            catch (System.Exception e)
            {
                string err = string.Format("Exception thrown while invoking {0}. Stack trace:\n{1}\n======End stack trace=====", action, e.ToString());
                Assert.IsTrue(false, err);
            }
    }

    public static void InvokeSafely<T1, T2, T3>(this System.Action<T1, T2, T3> action, T1 t1, T2 t2, T3 t3)
    {
        if (action != null)
            try
            {
                action(t1, t2, t3);
            }
            catch (System.Exception e)
            {
                string err = string.Format("Exception thrown while invoking {0}. Stack trace:\n{1}\n======End stack trace=====", action, e.ToString());
                Assert.IsTrue(false, err);
            }
    }

    public static void InvokeSafely<T1, T2, T3, T4>(this System.Action<T1, T2, T3, T4> action, T1 t1, T2 t2, T3 t3, T4 t4)
    {
        if (action != null)
            try
            {
                action(t1, t2, t3, t4);
            }
            catch (System.Exception e)
            {
                string err = string.Format("Exception thrown while invoking {0}. Stack trace:\n{1}\n======End stack trace=====", action, e.ToString());
                Assert.IsTrue(false, err);
            }
    }
}

public static class Extensions
{
    /// <summary>compares the squared magnitude of target - second to given float value</summary>
    public static bool AlmostEquals(this Vector3 target, Vector3 second, float sqrMagnitudePrecision)
    {
        return (target - second).sqrMagnitude < sqrMagnitudePrecision;  // TODO: inline vector methods to optimize?
    }

    /// <summary>compares the squared magnitude of target - second to given float value</summary>
    public static bool AlmostEquals(this Vector2 target, Vector2 second, float sqrMagnitudePrecision)
    {
        return (target - second).sqrMagnitude < sqrMagnitudePrecision;  // TODO: inline vector methods to optimize?
    }

    /// <summary>compares the angle between target and second to given float value</summary>
    public static bool AlmostEquals(this Quaternion target, Quaternion second, float maxAngle)
    {
        return Quaternion.Angle(target, second) < maxAngle;
    }

    /// <summary>compares two floats and returns true of their difference is less than floatDiff</summary>
    public static bool AlmostEquals(this float target, float second, float floatDiff)
    {
        return Mathf.Abs(target - second) < floatDiff;
    }
}

