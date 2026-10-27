using UnityEngine;
using UnityEngine.U2D;
using System.IO;
using UnityEngine.Networking;
using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using SharedUtility;
using StringPair = SharedUtility.ExchangeDefine.StringPair;
using Newtonsoft.Json;
using UnityEngine.Video;

namespace Core
{
    public enum EResourceType
    {
        Unknow,
        Image,
        Texture2D,
        Prefab,
        TextAsset,
        Scene,
        Text,
        Sprite,
        ScriptableObject,
        Audio,
        Video,
        Json,
        Font,
        Atlas, // 合图
        Material,  //材质
        RuntimeAnimatorController,  //运行时Animator Controller
        UObject,
        SVC,
        Mesh,
        Bytes,
        AnimationClip,
    }
    
    public class RMOutParam
    {
        public string PatchRootName;
        public string DlcRootName;
    }

    public static class ResourceUtility
    {
        public static bool EnableVerboseLog = true;
        public static bool EnableBundleEncrypt = false;
        
        private static Dictionary<string, StringPair> sResLocationCache;
        private static RMOutParam sOutParam;
        private static string sPatchRootPath;
        private static string sDLCRootPath;
        private static string sResLocationPath;
        private static string sResStreamingPath;


        public static System.Type GetAssetType(EResourceType resType, string assetPath)
        {
            System.Type assetType = null;
            switch (resType)
            {
                case EResourceType.Prefab:
                    assetType = typeof(GameObject);
                    break;
                case EResourceType.Text:
                case EResourceType.Json:
                    assetType = typeof(TextAsset);
                    break;
                case EResourceType.Font:
                    assetType = typeof(Font);
                    break;
                case EResourceType.Sprite:
                    assetType = typeof(Sprite);
                    break;
                case EResourceType.Texture2D:
                    assetType = typeof(Texture2D);
                    break;
                case EResourceType.Atlas:
                    assetType = typeof(SpriteAtlas);
                    break;
                case EResourceType.Audio:
                    assetType = typeof(AudioClip);
                    break;
                case EResourceType.Video:
                    assetType = typeof(VideoClip);
                    break;
                case EResourceType.Material:
                    assetType = typeof(Material);
                    break;
                case EResourceType.RuntimeAnimatorController:
                    assetType = typeof(RuntimeAnimatorController);
                    break;
                case EResourceType.UObject:
                    assetType = typeof(UnityEngine.Object);
                    break;
                case EResourceType.AnimationClip:
                    assetType = typeof(UnityEngine.AnimationClip);
                    break;
                case EResourceType.ScriptableObject:
                    assetType = typeof(UnityEngine.ScriptableObject);
                    break;
                case EResourceType.SVC:
                    assetType = typeof(UnityEngine.ShaderVariantCollection);
                    break;
                case EResourceType.Mesh:
                    assetType = typeof(Mesh);
                    break;
                default:
                    Debug.LogError($"AssetBundleUtility: LoadAsync: Not Implement: {resType}, resName: {assetPath}");
                    break;
            }
            return assetType;
        }


        public static bool IsFileExist(string fileFullPath)
        {
#if UNITY_ANDROID
            if(fileFullPath.Contains(Application.streamingAssetsPath))
            {
                UnityWebRequest webRequest = UnityWebRequest.Get(fileFullPath);
                var operation = webRequest.SendWebRequest();
                while(operation.isDone == false) {}
                if (string.IsNullOrEmpty(webRequest.error))
                {
                    var result = webRequest.downloadHandler?.data ?? null;
                    if (result != null)
                    {
                        return true;
                    }
                }
            }
            else
            {
                return File.Exists(fileFullPath);
            }

            return false;
#else
            return File.Exists(fileFullPath);
#endif
        }

        // 根据 bundle name 简单计算 bundle 的 pack offset
        public static int GetAssetBundleOffset(string bundleName)
        {
            if(ResourceUtility.EnableBundleEncrypt == false)
            {
                return 0;
            }

            int charcode = 0;
            for (var index = 0; index < bundleName.Length; index++)
            {
                charcode += Convert.ToInt32(bundleName[index]);
            }

            charcode = charcode % 100;
            return charcode;
        }

        public static void LogInfo(object message)
        {
            if(!ResourceUtility.EnableVerboseLog)
            {
                return;
            }

            UnityEngine.Debug.Log(message);
        }

        /// <summary>
        /// 判定如果有 bundle 存在，则使用 bundle 模式
        /// 对 iOS 来说，如果想用 lua 代码，则删掉 bundle lua-script，同时把 Raw/Script/Lua 目录下放上对应的项目 lua 文件
        /// </summary>
        /// <returns></returns> 
        public static bool ShouldUseBundleMode()
        {
            // streaming asset 下有 bundle 目录，则使用 bundle 逻辑，否则使用 resources
            bool isBundleExist = false;
            if (Application.platform == RuntimePlatform.Android)
            {
                // 判断 bundle 的 mapping 文件是否存在，来决定是否使用 bundle 模式
                var mappingFilePath = Path.Combine(Application.streamingAssetsPath, CommonConfig.BundleMappingFileName);
                isBundleExist = ResourceUtility.IsFileExist(mappingFilePath);
            }
            else
            {
                var bundleFileFolder = Path.Combine(Application.streamingAssetsPath, CommonConfig.BundleFolderName);

#if UNITY_EDITOR
                bool editorUseBundle = EditorPrefs.GetBool("UseBundle", false);
                if (editorUseBundle)
                {
                    isBundleExist = Directory.Exists(bundleFileFolder);
                    if (!isBundleExist) Debug.LogError($"ResourceManager: Please Update Bundle!");
                }
#else
                isBundleExist = Directory.Exists(bundleFileFolder);
#endif
            }

            return isBundleExist;
        }
        
        public static void SetOutParam(RMOutParam _outParam)
        {
            sOutParam = _outParam;
            sPatchRootPath = Path.Combine(Application.persistentDataPath, sOutParam.PatchRootName);
            sDLCRootPath = Path.Combine(Application.persistentDataPath, sOutParam.DlcRootName);
            if (!Directory.Exists(sPatchRootPath))
            {
                Directory.CreateDirectory(sPatchRootPath);
            }
            sResLocationPath = Path.Combine(sPatchRootPath, CommonConfig.ResLocationFileName);
            sResStreamingPath = Path.Combine(Application.streamingAssetsPath, CommonConfig.BuiltInMD5CacheName);
        }

        private static void RegistFolderRes(string folderPath, bool isDlc)
        {
            var patchDir = new DirectoryInfo(folderPath);
            if (patchDir.Exists)
            {
                var files = patchDir.GetFiles("*", SearchOption.AllDirectories);
                var folderFlag = folderPath + "/";
                foreach (var fileInfo in files)
                {
                    var relativePath = fileInfo.FullName.Replace("\\", "/").Replace(folderFlag, "");
                    if (isDlc)
                    {
                        var startIdx = relativePath.IndexOf("/", StringComparison.Ordinal);
                        relativePath = relativePath.Substring(startIdx + 1);
                    }
                    sResLocationCache[relativePath] = new StringPair(fileInfo.FullName,
                        CommonUtility.CalBytesMD5(File.ReadAllBytes(fileInfo.FullName)));
                }
            }
        }
        
        #if UNITY_EDITOR
        public static void RegisterStreamingAssetbundles()
        {
            var abDir = Path.Combine(Application.streamingAssetsPath, CommonConfig.BundleFolderName);
            var dirInfo = new DirectoryInfo(abDir);
            if(!dirInfo.Exists)
                throw new Exception($"{abDir} not exists!");
            var streamingPath = Application.streamingAssetsPath.Replace("\\", "/") + "/";
            foreach (var fileInfo in dirInfo.GetFiles("*", SearchOption.AllDirectories))
            {
                if (!fileInfo.Extension.Equals(".meta"))
                {
                    CommonUtility.CalFileMD5(fileInfo.FullName, out var fileMD5);
                    var relativePath = fileInfo.FullName.Replace("\\", "/").Replace(streamingPath, "");
                    sResLocationCache[relativePath] = new StringPair(fileInfo.FullName, fileMD5);
                }
            }
        }
        #endif

        public static void ResetResLocation(bool genPatch = true)
        {
            if (!File.Exists(sResLocationPath))
            {
                sResLocationCache = new Dictionary<string, StringPair>();

                sResLocationCache[CommonConfig.StreamingPathFlag] = new StringPair(Application.streamingAssetsPath, Application.streamingAssetsPath);
                var decodeRet = CommonUtility.DecodeFileByAes(sResStreamingPath, CommonConfig.AesKey);
                if (!decodeRet.IsOK || string.IsNullOrEmpty(decodeRet.RetStr))
                {
#if UNITY_EDITOR
                    RegisterStreamingAssetbundles();
#else
                    throw new Exception($"ResLocation:{sResStreamingPath} read failed");
#endif
                }
                else
                {
                    var md5Cache = JsonConvert.DeserializeObject<Dictionary<string, string>>(decodeRet.RetStr);
                    //拼接streaming目录
                    foreach (var resInfo in md5Cache)
                    {
                        if(resInfo.Key.Equals(CommonConfig.TimeStampFlag))
                        {
                            sResLocationCache[resInfo.Key] = new StringPair(resInfo.Value, resInfo.Value);
                        }
                        else
                        {
                            sResLocationCache[resInfo.Key] = new StringPair(Path.Combine(Application.streamingAssetsPath, resInfo.Key), resInfo.Value);
                        }
                    }
                }
            }
            else
            {
                var decodeRet = CommonUtility.DecodeFileByAes(sResLocationPath, CommonConfig.AesKey);
                if (!decodeRet.IsOK)
                {
                    throw new Exception($"ResLocation:{sResLocationPath} read failed");
                }
                sResLocationCache = JsonConvert.DeserializeObject<Dictionary<string, StringPair>>(decodeRet.RetStr);
            }

            if (genPatch)
            {
                //检查一遍Patch和DLC已经下载过的文件
                RegistFolderRes(sPatchRootPath, false);
                RegistFolderRes(sDLCRootPath, true);
            }

            //保存到Persistent目录
            SaveResLocation();
        }

        private static void SaveResLocation()
        {
            var setting = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
            var jsonContent = JsonConvert.SerializeObject(sResLocationCache, Formatting.Indented, setting);
            CommonUtility.EncodeToFileByAes(jsonContent, sResLocationPath, CommonConfig.AesKey);
        }

        public static ExchangeDefine.CSFuncResult RegistFiles(List<StringPair> fileList, bool saveToFile)
        {
            ExchangeDefine.CSFuncResult ret = new ExchangeDefine.CSFuncResult();
            try
            {
                foreach (var fileLocation in fileList)
                {
                    sResLocationCache[fileLocation.thirdStr] = fileLocation;
                }
                if(saveToFile)
                    SaveResLocation();
            }
            catch (Exception e)
            {
                ret.SetError(CommonUtility.GetExceptionDesc(e));
            }

            return ret;
        }

        public static StringPair GetResLocation(string resName)
        {
            if (sResLocationCache == null || sResLocationCache.Count == 0)
            {
                ResetResLocation();
                CheckResLocation();
            }
                
            return sResLocationCache.ContainsKey(resName) ? sResLocationCache[resName]: null;
        }
        
        public static void CheckResLocation()
        {
            if (sResLocationCache == null || !sResLocationCache.ContainsKey(CommonConfig.TimeStampFlag) ||
                !sResLocationCache.ContainsKey(CommonConfig.StreamingPathFlag)) return;
            var localTimeStamp = sResLocationCache[CommonConfig.TimeStampFlag].firstStr;
            var localStreamingPath = sResLocationCache[CommonConfig.StreamingPathFlag].firstStr;
            var decodeRet = CommonUtility.DecodeFileByAes(sResStreamingPath, CommonConfig.AesKey);
            if (!decodeRet.IsOK || string.IsNullOrEmpty(decodeRet.RetStr))
            {
                throw new Exception($"ResLocation:{sResStreamingPath} read failed");
            }
            
            var md5Cache = JsonConvert.DeserializeObject<Dictionary<string, string>>(decodeRet.RetStr);
            var isTimeStampExpired = md5Cache != null && md5Cache.ContainsKey(CommonConfig.TimeStampFlag) &&
                                     !localTimeStamp.Equals(md5Cache[CommonConfig.TimeStampFlag]);
            var isStreamingPathInvalid = !localStreamingPath.Equals(Application.streamingAssetsPath);
            if (!isStreamingPathInvalid && !isTimeStampExpired) return;
            sResLocationCache = null;
            File.Delete(sResLocationPath);
            Debug.Log($"Detected Reinstall, {sResLocationPath} removed!");
            ResetResLocation(false);
        }

        public static bool IsResExists(string resName)
        {
            return sResLocationCache.ContainsKey(resName);
        }
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            sResLocationCache = null;
        }


        public static string CalcDebugLuaPath()
        {
            string luaRawPathPattern = null;

            //如果 document 下有 lua ，则优先读
            string docLuaFolder = Path.Combine(UnityEngine.Application.persistentDataPath, "Script/Lua");
            string streamingLuaFolder = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Script/Lua");

            if (Directory.Exists(docLuaFolder))
            {
                luaRawPathPattern = Path.Combine(UnityEngine.Application.persistentDataPath, "{0}.lua");
            }
            //其次，如果 streaming assets 下有 lua ， 则优先读
            else if (Directory.Exists(streamingLuaFolder))
            {
                luaRawPathPattern = Path.Combine(UnityEngine.Application.streamingAssetsPath, "{0}.lua");
            }

#if UNITY_EDITOR
            //如果上述目录都没有 lua 源文件，检测下是否需要使用工作的 lua 文件
            // 编辑器模式下，如果不存在 lua 的 bundle ，则使用 Assets/Script/Lua 中的 lua 代码，方便调试
            if (ResourceUtility.ShouldUseBundleMode())
            {
                var luaBundlePath = Path.Combine(Application.streamingAssetsPath, CommonConfig.LuaBundleName);
                if (File.Exists(luaBundlePath) == false)
                {
                    luaRawPathPattern = Path.Combine(Application.dataPath, "{0}.lua");
                }
            }
#endif
            return luaRawPathPattern;
        }

        public static float InstantiateGameObject(ref GameObject go, UnityEngine.Object asset, string assetPath)
        {
            var beginTime = Time.realtimeSinceStartup;
            go = GameObject.Instantiate(asset as GameObject);
            var costTime = (Time.realtimeSinceStartup - beginTime) * 1000;

            // print instantiate time
            if (costTime > 1)
            {
                ResourceUtility.LogInfo($"AssetLoadTask: Instantiate Cost {costTime} ms, Path: {assetPath}");
            }

            return costTime;
        }


        public static string ReadJsonFileContent(string jsonFileFullPath)
        {
            string jsonText = string.Empty;

            try
            {
#if UNITY_IOS
                jsonText = File.ReadAllText(jsonFileFullPath);
#else

                if (File.Exists(jsonFileFullPath))
                {
                    jsonText = File.ReadAllText(jsonFileFullPath);
                }
                else
                {
                    UnityWebRequest webRequest = UnityWebRequest.Get(jsonFileFullPath);
                    webRequest.timeout = 1;
                    var operation = webRequest.SendWebRequest();
                    while (!operation.isDone)
                    {
                        System.Threading.Thread.Sleep(100);
                    }
                    if (string.IsNullOrEmpty(webRequest.error))
                        jsonText = webRequest.downloadHandler?.text ?? string.Empty;
                }
#endif
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Read {jsonFileFullPath} json failed {ex.Message ?? string.Empty}");
            }
            return jsonText;
        }
    }
}