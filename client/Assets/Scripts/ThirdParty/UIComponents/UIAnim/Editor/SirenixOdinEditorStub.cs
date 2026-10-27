#if !ODIN_INSPECTOR
namespace Sirenix.OdinInspector.Editor
{
    /// <summary>
    /// 无 Odin 时的 Editor 基类占位；生命周期方法由 Unity 反射调用，勿 override Editor.OnEnable（Unity 2022 非 virtual）。
    /// </summary>
    public class OdinEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
        }
    }
}
#endif
