using UnityEngine;
using System.Text;
using System.Collections.Generic;

public static class GameObjectX
{
	public static GameObject Clone(this GameObject obj)
    {
        GameObject newObj = Object.Instantiate(obj) as GameObject;
        newObj.transform.parent = obj.transform.parent;
        newObj.transform.CopyFrom(obj.transform);
        return newObj;
    }


    public static string GetPath(this GameObject obj)
    {
        List<string> pathComponents = new List<string>();
        Transform target = obj.transform;
        while (target != null)
        {
            pathComponents.Add(target.gameObject.name);
            target = target.parent;
        }

        pathComponents.Reverse();

        StringBuilder sb = new StringBuilder();
        foreach (string pathComponent in pathComponents)
            sb.Append(pathComponent).Append('/');
        sb.Remove(sb.Length - 1, 1);
        return sb.ToString();
    }

    /// <summary>
    /// Set the layer of a gameobject and all child objects
    /// </summary>
    /// <param name="o"></param>
    /// <param name="layer"></param>
    public static void SetLayerRecursive(this GameObject o, int layer)
    {
        SetLayerInternal(o.transform, layer);
    }

    private static void SetLayerInternal(Transform t, int layer)
    {
        t.gameObject.layer = layer;

        foreach (Transform o in t)
        {
            SetLayerInternal(o, layer);
        }
    }


	public static T GetAndAddComponent<T>(this GameObject o) where T : Component
    {
		T component = o.GetComponent<T>();
		if (component == null)
			component = o.AddComponent<T>();
		return component;
    }


	public static Component GetAndAddComponent(this GameObject o, System.Type type)
    {
		Component component = o.GetComponent(type);
		if(component == null)
			component = o.AddComponent(type);
		return component;
	}
}
	
	public static class TransformX {
		
		public static void SetLocalPosition(this Transform xform, params float[] coords) {
			Vector3 v = xform.localPosition;
			Vector3X.Set(ref v, coords);
			xform.localPosition = v;
		}
		
		public static void SetLocalX(this Transform xform, float x) {
			Vector3 v = xform.localPosition;
			v.x = x;
			xform.localPosition = v;
		}
		
		public static void SetLocalY(this Transform xform, float y) {
			Vector3 v = xform.localPosition;
			v.y = y;
			xform.localPosition = v;
		}
		
		public static void SetLocalZ(this Transform xform, float z) {
			Vector3 v = xform.localPosition;
			v.z = z;
			xform.localPosition = v;
		}
		
		public static void AdjustLocalX(this Transform xform, float xDelta) {
			Vector3 v = xform.localPosition;
			v.x += xDelta;
			xform.localPosition = v;
		}
		
		public static void AdjustLocalY(this Transform xform, float yDelta) {
			Vector3 v = xform.localPosition;
			v.y += yDelta;
			xform.localPosition = v;
		}
		
		public static void AdjustLocalZ(this Transform xform, float zDelta) {
			Vector3 v = xform.localPosition;
			v.z += zDelta;
			xform.localPosition = v;
		}
		
		public static void Flip(this Transform xform, bool isHorizontal) {
			Vector3 v = xform.localScale;
			if (isHorizontal)
				v.x *= -1;
			else
				v.y *= -1;
			xform.localScale = v;
		}
		
		public static void SetLocalPosition(this Transform xform, Vector3 pos, bool includeZ = true) {
			if (!includeZ)
				pos.z = xform.localPosition.z;
			xform.localPosition = pos;
		}
		
		public static void SetPosition(this Transform xform, Vector3 pos, bool includeZ = true) {
			if (!includeZ)
				pos.z = xform.position.z;
			xform.position = pos;
		}
	
		public static void SetLocalScale(this Transform xform, params float[] coords) {
			Vector3 v = xform.localScale;
			Vector3X.Set(ref v, coords);
			xform.localScale = v;
		}
		
		public static void Reset(this Transform xform) {
			xform.localPosition = Vector3.zero;
			xform.localScale = Vector3.one;
			xform.localRotation = Quaternion.identity;
		}
		
		public static void CopyFrom(this Transform xform, Transform rhs) {
			xform.localPosition = rhs.localPosition;
			xform.localScale = rhs.localScale;
			xform.localRotation = rhs.localRotation;
		}
		
	}
	

	public static class Vector3X {
	
		public static void Copy(ref Vector3 dest, Vector3 src, bool includeZ = true) {
			dest.x = src.x;
			dest.y = src.y;
			if (includeZ)
				dest.z = src.z;
		}
		
		public static void Set(ref Vector3 v, params float[] coords) {
			if (coords.Length == 0)
				return;
			else if (coords.Length > 3)
				throw new System.Exception("Vector3 has only three dimensions");
				
			if (coords.Length >= 1)
				v.x = coords[0];
			if (coords.Length >= 2)
				v.y = coords[1];
			if (coords.Length >= 3)
				v.z = coords[2];
		}
		
		public static Vector3 Lerp(Vector3 from, Vector3 to, params float[] t) {
			float x = Mathf.Lerp(from.x, to.x, t[0]);
			float y = Mathf.Lerp(from.y, to.y, t[1]);
			float z = Mathf.Lerp(from.z, to.z, t[2]);
			return new Vector3(x, y, z);
		}

        public static Vector3 LerpUnclamped(Vector3 from, Vector3 to, params float[] t)
        {
            float x = Mathf.LerpUnclamped(from.x, to.x, t[0]);
            float y = Mathf.LerpUnclamped(from.y, to.y, t[1]);
            float z = Mathf.LerpUnclamped(from.z, to.z, t[2]);
            return new Vector3(x, y, z);
        }


	public static Vector3 LerpUnclampedBySame(Vector3 from, Vector3 to, float t)
	{

		float x = Mathf.LerpUnclamped(from.x, to.x, t);
		float y = Mathf.LerpUnclamped(from.y, to.y, t);
		float z = Mathf.LerpUnclamped(from.z, to.z, t);
		return new Vector3(x, y, z);
	}


	public static Vector3 LerpAngle(Vector3 from, Vector3 to, float t)
    {
		float x = Mathf.LerpAngle(from.x, to.x, t);
		float y = Mathf.LerpAngle(from.y, to.y, t);
		float z = Mathf.LerpAngle(from.z, to.z, t);
		return new Vector3(x, y, z);
	}


	public static Vector3 MaxValue {
			get { return new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); }
		}

		public static Vector3 MinValue { 
			get { return new Vector3(float.MinValue, float.MinValue, float.MinValue); }
		}

		public static Vector3 NullValue {
			get { return new Vector3(float.MaxValue - 1, float.MaxValue - 1, float.MaxValue - 1); }
		}

	}

	public static class Vector2X {

		public static Vector2 Lerp(Vector2 from, Vector2 to, params float[] t) {
			float x = Mathf.Lerp(from.x, to.x, t[0]);
			float y = Mathf.Lerp(from.y, to.y, t[1]);
			return new Vector2(x, y);
		}

	}


public static class Vector4X
{

	public static Vector4 Lerp(Vector4 from, Vector4 to, params float[] t)
	{
		float x = Mathf.LerpUnclamped(from.x, to.x, t[0]);
		float y = Mathf.LerpUnclamped(from.y, to.y, t[1]);
		float z = Mathf.LerpUnclamped(from.z, to.z, t[2]);
		float w = Mathf.LerpUnclamped(from.w, to.w, t[2]);
		return new Vector4(x, y,z,w);
	}

}

public static class ColorX {
		public static Color Lerp(Color from, Color to, params float[] t) {
			float r = Mathf.Lerp(from.r, to.r, t[0]);
			float g = Mathf.Lerp(from.g, to.g, t[1]);
			float b = Mathf.Lerp(from.b, to.b, t[2]);
			float a = Mathf.Lerp(from.a, to.a, t[3]);
			return new Color(r, g, b, a);
		}
	}


public static class ParticleSystemX
{
	/// <summary>
	/// 获取例子的真正时长
	/// </summary>
	/// <param name="particleSystem"></param>
	/// <param name="allowLoop"></param>
	/// <returns></returns>
	public static float GetParticleDuration(this ParticleSystem particleSystem, bool allowLoop = true)
    {
		if (!particleSystem.emission.enabled) return 0f;
		if (particleSystem.main.loop && !allowLoop)
		{
			return -1f;
		}
		if (particleSystem.emission.rateOverTimeMultiplier <= 0)
		{
			return particleSystem.main.startDelayMultiplier + particleSystem.main.startLifetimeMultiplier;
		}
		else
		{
			return particleSystem.main.startDelayMultiplier + Mathf.Max(particleSystem.main.duration, particleSystem.main.startLifetimeMultiplier);
		}
	}
}




