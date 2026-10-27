using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;
using CSFuncResult = SharedUtility.ExchangeDefine.CSFuncResult;
using System.Linq;
using Newtonsoft.Json;
using System.Runtime.InteropServices;

namespace SharedUtility
{
    public static class CommonUtility
    {
        public static string GetExceptionDesc(Exception e, string prefix = "")
        {
            return $"{prefix}\nMessage:{e.Message} \nStackTrace:{e.StackTrace}";
        }
        
        public static string DecodeBase64String(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }
            byte[] bytes = Convert.FromBase64String(value);
            return Encoding.UTF8.GetString(bytes);
        }
        
        

        public static CSFuncResult ReadFile(string filePath)
        {
            var ret = new CSFuncResult();
            try
            {
                if (filePath.Contains("://"))
                {
                    UnityWebRequest webRequest = UnityWebRequest.Get(filePath);
                    webRequest.timeout = 1;
                    var operation = webRequest.SendWebRequest();

                    while (!operation.isDone)
                    {
                        System.Threading.Thread.Sleep(100);
                    }

                    ret.RetStr = Encoding.UTF8.GetString(GetBytesFromUnityWebRequest(webRequest));
                }
                else
                {
                    if (File.Exists(filePath))
                    {
                        ret.RetStr = File.ReadAllText(filePath);
                    }
                }

            }
            catch (Exception ex)
            {
                ret.SetError(ex, "ReadFile Failed");
            }

            return ret;
        }
        
        public static void GenStreamingAssetsMD5File()
        {
            var filePath = Path.Combine(Application.streamingAssetsPath, CommonConfig.BuiltInMD5CacheName);
            if(File.Exists(filePath))
                File.Delete(filePath);
            DirectoryInfo TheFolder = new DirectoryInfo(Application.streamingAssetsPath);
            var fileMap = new Dictionary<string, string>();
            foreach (FileInfo filInfo in TheFolder.GetFiles("*", SearchOption.AllDirectories))
            {
                if (!filInfo.Extension.Equals(".meta"))
                {
                    var rootPath = Application.streamingAssetsPath.Replace("\\", "/") + "/";
                    var relativePath = filInfo.FullName.Replace("\\", "/").Replace(rootPath, "");
                    string md5Str;
                    CommonUtility.CalFileMD5(filInfo.FullName, out md5Str);
                    fileMap[relativePath] = md5Str;
                }
            }
            
            fileMap[CommonConfig.TimeStampFlag] = DateTimeOffset.Now.ToUnixTimeSeconds().ToString();
            var setting = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };
            var jsonContent = JsonConvert.SerializeObject(fileMap, Formatting.Indented, setting);
            EncodeToFileByAes(jsonContent, filePath, CommonConfig.AesKey);
        }
        
        public static byte[] GetBytesFromUnityWebRequest(UnityWebRequest uwr)
        {
            DownloadHandler downloadHandler = uwr.downloadHandler;
            if (downloadHandler == null)
                return new byte[0];
            return downloadHandler.data;
        }

        public static bool CalFileMD5(string filePath, out string fileMd5)
        {
            fileMd5 = "";

            if (! File.Exists(filePath))
            {
                return false;
            }

            MD5CryptoServiceProvider md5 = new MD5CryptoServiceProvider();
            try
            {
                FileStream fileStream = File.OpenRead(filePath);
                fileStream.Position = 0;
                byte[] hashValue = md5.ComputeHash(fileStream);
                fileMd5 = ToHexString(hashValue);
                fileStream.Close();
            }
            catch (Exception e)
            {
                return false;
            }
            return true;
        }
        
        public static string ToHexString(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }

        public static string CalBytesMD5(byte[] bytes)
        {
            string bytesMd5;
            using (var md5 = new MD5CryptoServiceProvider())
            {
                byte[] hashValue = md5.ComputeHash(bytes);
                bytesMd5 = ToHexString(hashValue);
            }
            return bytesMd5;
        }

        public static FileStream OpenFile(string filePath)
        {
            FileStream fs = null;
            try
            {
                if (File.Exists(filePath))
                {
                    fs = File.OpenWrite(filePath);
                }
                else
                {
                    string direName = Path.GetDirectoryName(filePath);
                    if (!Directory.Exists(direName)) Directory.CreateDirectory(direName);
                    fs = new FileStream(filePath, FileMode.Create);
                }
            }
            catch (Exception e)
            {
                return null;
            }
            return fs;
        }
        
        /// <summary>
        /// AES 算法加密(ECB模式) 将明文加密，加密后进行base64编码，返回密文
        /// </summary>
        /// <param name="encryptStr">明文</param>
        /// <param name="key">密钥</param>
        /// <returns>加密后base64编码的密文</returns>
        public static CSFuncResult AesEncryptorBase64(string encryptStr, string key)
        {
            var funcRet = new CSFuncResult();
            try
            {
                byte[] keyArray = Encoding.UTF8.GetBytes(key);
                byte[] toEncryptArray = Encoding.UTF8.GetBytes(encryptStr);
                RijndaelManaged rDel = new RijndaelManaged();
                rDel.Key = keyArray;
                rDel.Mode = CipherMode.ECB;
                rDel.Padding = PaddingMode.PKCS7;
                ICryptoTransform cTransform = rDel.CreateEncryptor();
                byte[] resultArray = cTransform.TransformFinalBlock(toEncryptArray, 0, toEncryptArray.Length);
                funcRet.IsOK = true;
                funcRet.RetStr = Convert.ToBase64String(resultArray, 0, resultArray.Length);
            }
            catch (Exception ex)
            {
                funcRet.SetError(ex);
            }

            return funcRet;
        }

        public static CSFuncResult EncodeToFileByAes(string content, string filePath, string key)
        {
            var funcRet = new CSFuncResult();
            try
            {
                var encodeRet = AesEncryptorBase64(content, key);
                if (encodeRet.IsOK && !string.IsNullOrEmpty(encodeRet.RetStr))
                {
                    File.WriteAllText(filePath, encodeRet.RetStr);
                    funcRet.IsOK = true;
                }
            }
            catch (Exception e)
            {
                funcRet.SetError(e);
            }

            return funcRet;
        }
        
        public static CSFuncResult DecodeFileByAes(string fielPath, string key)
        {
            var funcRet = new CSFuncResult();
            try
            {
                var readRet = ReadFile(fielPath);
                if (readRet.IsOK && !string.IsNullOrEmpty(readRet.RetStr))
                {
                    var decodeRet = AesDecryptorBase64(readRet.RetStr, key);
                    funcRet.RetStr = decodeRet.IsOK ? decodeRet.RetStr : null;
                    funcRet.IsOK = !string.IsNullOrEmpty(funcRet.RetStr);
                }
            }
            catch (Exception e)
            {
                funcRet.SetError(e);
            }

            return funcRet;
        }

        public static void ExportJson(object jsonData, string targetPath = null)
        {
            var jsonPath = targetPath ?? GetParam("jsonpath");
            if (string.IsNullOrEmpty(jsonPath) || jsonData == null)
                return;

            string jsonContent = JsonConvert.SerializeObject(jsonData, Formatting.Indented);
            File.WriteAllText(jsonPath, jsonContent);
        }

        public static string GetParam(string paramName, char seprator = '#')
        {
            return (from arg in Environment.GetCommandLineArgs() where arg.StartsWith(paramName) select arg.Split(seprator) into ilSp select ilSp[1]).FirstOrDefault();
        }

        /// <summary>
        /// AES 算法解密(ECB模式) 将密文base64解码进行解密，返回明文
        /// </summary>
        /// <param name="decryptStr">密文</param>
        /// <param name="key">密钥</param>
        /// <returns>明文</returns>
        public static CSFuncResult AesDecryptorBase64(string decryptStr, string key)
        {
            var funcRet = new CSFuncResult();
            try
            {
                byte[] keyArray = Encoding.UTF8.GetBytes(key);
                byte[] toEncryptArray = Convert.FromBase64String(decryptStr);
                RijndaelManaged rDel = new RijndaelManaged();
                rDel.Key = keyArray;
                rDel.Mode = CipherMode.ECB;
                rDel.Padding = PaddingMode.PKCS7;
                ICryptoTransform cTransform = rDel.CreateDecryptor();
                byte[] resultArray = cTransform.TransformFinalBlock(toEncryptArray, 0, toEncryptArray.Length);
                funcRet.IsOK = true;
                funcRet.RetStr = Encoding.UTF8.GetString(resultArray);
            }
            catch (Exception ex)
            {
                funcRet.SetError(ex);
            }
            return funcRet;
        }

        public static void QuitApp()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

#if UNITY_IOS
        //[DllImport("__Internal")]
        //static extern string _IOS_GetFreeDiskSpace();
#endif
        //返回当前硬盘剩余容量(KB)
        public static CSFuncResult GetCurrentFreeDiskSize() {
            var funcRet = new CSFuncResult();
            try
            {
#if UNITY_EDITOR
                DriveInfo[] LocalDrive = DriveInfo.GetDrives();
                for (int i = 0; i < LocalDrive.Length; i++)
                {
                    var driverInfo = LocalDrive[i];
                    if (Application.persistentDataPath.Contains(driverInfo.Name.Replace("\\", "/")))
                    {
                        funcRet.IsOK = true;
                        var freeSize = driverInfo.AvailableFreeSpace;
                        funcRet.RetStr = $"{freeSize}";
                        break;
                    }
                }
#elif UNITY_ANDROID
                var jc =new AndroidJavaClass("android.os.Environment");
		        var file = jc.CallStatic<AndroidJavaObject>("getDataDirectory");
		        var path = file.Call<string>("getAbsolutePath");
		         
		        var stat =new AndroidJavaObject("android.os.StatFs", path);
		        var freeSize = stat.Call<long>("getAvailableBytes");
                funcRet.RetStr = $"{freeSize}";
#elif UNITY_IOS
                //var freeSize = _IOS_GetFreeDiskSpace();
                //funcRet.RetStr = $"{freeSize}";
#endif
            }
            catch (Exception e)
            {
                funcRet.SetError(e);
            }
            
            
            return funcRet;
            
        }

        public static CSFuncResult CopyDir(string fromPath, string toPath)
        {
            var funcRet = new CSFuncResult();
            try
            {
                if (Directory.Exists(fromPath))
                {
                    DirectoryInfo dir = new DirectoryInfo(fromPath);
                    FileInfo[] files = dir.GetFiles("*", SearchOption.AllDirectories);
                    foreach (FileInfo file in files)
                    {
                        var desFilePath = file.FullName.Replace("\\", "/")
                            .Replace(fromPath.Replace("\\", "/"), toPath);
                        var desDir = Path.GetDirectoryName(desFilePath);
                        if (!Directory.Exists(desDir))
                        {
                            Directory.CreateDirectory(desDir);
                        }

                        if (File.Exists(desFilePath))
                            File.SetAttributes(file.FullName, FileAttributes.Normal);
                        File.Copy(file.FullName, desFilePath, true);
                    }
                }

            }
            catch (Exception e)
            {
                funcRet.SetError(e);
            }

            return funcRet;
        }

        public static CSFuncResult CreateDirectory(string desDir)
        {
            var funcRet = new CSFuncResult();
            try
            {
                if (!Directory.Exists(desDir))
                {
                    Directory.CreateDirectory(desDir);
                }

            }
            catch (Exception e)
            {
                funcRet.SetError(e);
            }

            return funcRet;
        }

        public static bool DirectoryExists(string desDir)
        {
            return Directory.Exists(desDir);
        }

        public static CSFuncResult DeleteDir(string dirPath)
        {
            var ret = new CSFuncResult();
            try
            {
                if (Directory.Exists(dirPath))
                {

                    DirectoryInfo dir = new DirectoryInfo(dirPath);
                    FileInfo[] files = dir.GetFiles("*", SearchOption.AllDirectories);
                    foreach (FileInfo file in files)
                    {
                        File.SetAttributes(file.FullName, FileAttributes.Normal);
                        File.Delete(file.FullName);
                    }

                    Directory.Delete(dirPath, true);
                }
            }
            catch (Exception e)
            {
                ret.SetError(e, "DeleteDir Failed");
            }

            return ret;
        }
        
        public static long Timestamp() {
            DateTime time1970 = new DateTime(1970, 1, 1);
            TimeSpan timeSpan = DateTime.UtcNow - time1970;
            return (long)timeSpan.TotalMilliseconds;
        }
        
        public static CSFuncResult Hostname2IP(string hostname)
        {
            var ret = new CSFuncResult();
            try
            {
                IPAddress ip;
                if (IPAddress.TryParse(hostname, out ip))
                    ret.RetStr = ip.ToString();
                else
                    ret.RetStr = Dns.GetHostEntry(hostname).AddressList[0].ToString();
            }
            catch (Exception e)
            {
                ret.SetError(e, "Get IP Address Error");
            }

            return ret;
        }
        
        public static CSFuncResult GetCopyClipStr(){
            var funcRet = new CSFuncResult();
            try
            {
                funcRet.RetStr = GUIUtility.systemCopyBuffer;
                funcRet.IsOK = true;
            }
            catch (Exception ex)
            {
                funcRet.SetError(ex);
            }

            return funcRet;
        }

        public static CSFuncResult TruncateFile(string fPath, long size)
        {
            var ret = new CSFuncResult();
            try
            {
                using (FileStream fs = File.OpenWrite(fPath))
                {
                    fs.SetLength(size);
                }
            }
            catch (Exception e)
            {
                ret.SetError(e, "Truncate file failed");
            }

            return ret;
        }

        public static CSFuncResult CalStringMD5(string content)
        {
            var ret = new CSFuncResult();
            try
            {
                byte[] array = Encoding.ASCII.GetBytes(content);
                ret.RetStr = CalBytesMD5(array);
            }
            catch (Exception e)
            {
                ret.SetError(e, "Cal md5 error");
            }

            return ret;
        }
    }
}
