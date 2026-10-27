using Game.Core;
using UnityEngine;

namespace Debugger
{
    public class ObjectPoolInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Object Pool Information</b>");

            if (!ObjectPoolManager.TryGetInstance(out ObjectPoolManager objectPoolManager))
            {
                GUILayout.BeginVertical("box");
                DrawItem("Status", "ObjectPoolManager is not initialized.");
                GUILayout.EndVertical();
                return;
            }

            var pools = objectPoolManager.GetPoolSnapshot();
            GUILayout.BeginVertical("box");
            DrawItem("Object Pool Count", pools.Count.ToString());
            GUILayout.EndVertical();

            for (int i = 0; i < pools.Count; i++)
                DrawObjectPool(pools[i]);
        }

        private static void DrawObjectPool(ObjectPoolStats stats)
        {
            GUILayout.Label(string.Format("<b>Object Pool: {0}</b>", stats.Name));
            GUILayout.BeginVertical("box");
            {
                DrawItem("Name", stats.Name);
                DrawItem("Type", stats.ObjectTypeName);
                DrawItem("Capacity", stats.Capacity.ToString());
                DrawItem("Unused Count", stats.UnusedCount.ToString());
                DrawItem("In Use Count", stats.InUseCount.ToString());
                DrawItem("Total Get Count", stats.TotalGetCount.ToString());
                DrawItem("Total Release Count", stats.TotalReleaseCount.ToString());
            }
            GUILayout.EndVertical();
        }
    }
}
