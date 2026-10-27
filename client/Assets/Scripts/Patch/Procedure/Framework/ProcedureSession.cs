using System.Collections.Generic;
using YooAsset;

namespace Patch
{
	public class ProcedureSession
	{
	    /// <summary>各 Package 对应的远端版本号。</summary>
	    public Dictionary<string, string> PackageVersions { get; } = new Dictionary<string, string>();

	    public List<string> GamePackageNames => PatchSettingsUtils.GetResPackageNames();

	    public PatchServerTypeEnum ServerTypeEnum => PatchSettingsUtils.GetServerTypeEnum();

	    public List<ResourceDownloaderOperation> ResourceDownloaderOperations { get; } =
	        new List<ResourceDownloaderOperation>();

	    /// <summary>HybridCLR DLL 资源所在 Package，默认取配置名 "DLL"。</summary>
	    public string DllPackageName
	    {
	        get
	        {
	            foreach (string name in GamePackageNames)
	            {
	                if (name == "DLL")
	                    return name;
	            }
	            return GamePackageNames.Count > 0 ? GamePackageNames[GamePackageNames.Count - 1] : "DLL";
	        }
	    }

	    public string GetPackageVersion(string packageName)
	    {
	        return PackageVersions.TryGetValue(packageName, out string version) ? version : string.Empty;
	    }
	}
}
