using Game.Core;
using UnityEngine;

namespace Debugger
{
    public class ResourceInformationWindow : DebuggerWindowBase
    {
        protected override void OnDrawScrollableWindow()
        {
            GUILayout.Label("<b>Resource Information</b>");

            if (!ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                GUILayout.BeginVertical("box");
                DrawItem("Status", "ResourceManager is not initialized.");
                GUILayout.EndVertical();
                return;
            }

            var snapshot = resourceManager.GetLoadedSnapshot();
            GUILayout.BeginVertical("box");
            DrawItem("Loaded Count", snapshot.Count.ToString());
            GUILayout.EndVertical();

            for (int i = 0; i < snapshot.Count; i++)
                DrawResource(snapshot[i]);
        }

        private static void DrawResource(ResourceStats stats)
        {
            GUILayout.Label(string.Format("<b>{0}</b>", stats.Location));
            GUILayout.BeginVertical("box");
            {
                DrawItem("Package", stats.PackageName);
                DrawItem("Location", stats.Location);
                DrawItem("Ref Count", stats.RefCount.ToString());
                DrawItem("Asset Type", stats.AssetTypeName);
                DrawItem("Instance Count", stats.InstanceCount.ToString());
            }
            GUILayout.EndVertical();
        }
    }
}
