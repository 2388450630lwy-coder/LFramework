using System;
using UnityEngine;

namespace SharedUtility
{
    public class CommonConfig
    {
        public static string AesKey = "ae125eopp4_54eeff4mmferfkny6oxv0";                    //配置全局AES加密秘钥,修改后需强更
        public static string ResLocationFileName = "res_loc.json";                  //保存所有资源路径的文件名
        public static string BuiltInMD5CacheName = "assets_md5_cache.json";        //包内资源md5缓存文件名
        public static string BundleFolderName = "Assetbundle";
        public static string TimeStampFlag = "time_stamp_time";
        public static string StreamingPathFlag = "streaming_assets_path";
        public static string LuaBundleName = "Assetbundle/lua-scripts.bundle";
        public static string BundleMappingFileName = "Assetbundle/ab_mapping.json";
    }
}