using UnityEditor.Build;
using UnityEditor.Build.Reporting;
#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.iOS.Xcode;
#endif

namespace Game.Editor.Build
{
    public sealed class IosOrientationPostProcess : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
#if UNITY_IOS
            if (report.summary.platform != BuildTarget.iOS)
                return;

            string plistPath = Path.Combine(report.summary.outputPath, "Info.plist");
            if (!File.Exists(plistPath))
                return;

            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            PlistElementDict root = plist.root;
            root.SetBoolean("UIRequiresFullScreen", true);

            PlistElementArray iphoneOrientations = root.CreateArray("UISupportedInterfaceOrientations");
            iphoneOrientations.AddString("UIInterfaceOrientationPortrait");

            PlistElementArray ipadOrientations = root.CreateArray("UISupportedInterfaceOrientations~ipad");
            ipadOrientations.AddString("UIInterfaceOrientationPortrait");
            ipadOrientations.AddString("UIInterfaceOrientationPortraitUpsideDown");

            plist.WriteToFile(plistPath);
#endif
        }
    }
}
