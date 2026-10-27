using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Game.Core;
using Game.Logger;
using Game.Core.UI.Atlas;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Object = UnityEngine.Object;

namespace Game.Editor.BuildAtlas
{
    public static class BuildAltasHelper
    {
        public const string OriginAtlasPicFoldName = "Raw";
        public const string OriginAtlasPicFoldPath = "Assets/GameRes/Art/UIRaw/Raw";
        public const string BigBgNoAtlasFolderName = "A_BigBg";

        private const string Md5HelperTxtPath = "Assets/MD5Helper.txt";
        private const string AtlasResPath = "Assets/BuildRes/Atlas/";
        private const string AtlasInfoFilePath = "Assets/BuildRes/Atlas/";
        private const string AtlasInfoFileName = "AtlasInfo.prefab";

        private const int LowerAtlasMaxTextureSize = 1024;
        private const int DefaultAtlasMaxTextureSize = 2048;

        private static readonly Dictionary<string, string> _changedAtlasFolders = new Dictionary<string, string>();
        private static DictionaryList<string, SpriteAtlasInfoSaver> _curAtlasInfoByKey = new DictionaryList<string, SpriteAtlasInfoSaver>();
        private static readonly List<string> _scannedFolderNames = new List<string>();
        private static readonly List<string> _lowerSizeAtlasFolders = new List<string>
        {
            "Common_Bg",
            "Common_Bg2",
            "Main",
            "Main2",
        };

        private static string _updateAtlasName;
        private static string _deleteAtlasName;
        private static GameObject _atlasInfoRoot;
        private static bool _isJenkinsBuild;

        public static DefaultAsset DefaultAsset =>
            AssetDatabase.LoadAssetAtPath(OriginAtlasPicFoldPath, typeof(DefaultAsset)) as DefaultAsset;

        public static void RemoveTrashFile()
        {
            if (Directory.Exists(AtlasResPath))
            {
                DirectoryInfo info = new DirectoryInfo(AtlasResPath);
                FileSystemInfo[] arrinfo = info.GetFileSystemInfos();
                for (int i = 0; i < arrinfo.Length; ++i)
                {
                    if (arrinfo[i].Attributes == FileAttributes.Directory)
                        Directory.Delete(arrinfo[i].ToString(), true);
                    else
                        File.Delete(arrinfo[i].ToString());
                }
                Directory.Delete(AtlasResPath);
            }
            AssetDatabase.Refresh();
        }

        public static void ScanSelectedFoldsActiveByWindow(bool isForceRebuild)
        {
            _isJenkinsBuild = false;
            EnsureAtlasOutputDirectory();

            string[] selectedPaths = Selection.assetGUIDs.Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if (selectedPaths.Length == 0)
                return;

            if (!ValidateSelectedAtlasFolders(selectedPaths))
                return;

            bool isCreateAll = selectedPaths[0].EndsWith(OriginAtlasPicFoldName);
            ResetBuildState();
            ScanSelectedFolds(isCreateAll, selectedPaths, isForceRebuild);
        }

        public static void JenkinsBuildDefault()
        {
            _isJenkinsBuild = true;
            EnsureAtlasOutputDirectory();

            string[] selectedPaths = { AssetDatabase.GetAssetPath(DefaultAsset) };
            ResetBuildState();
            ScanSelectedFolds(true, selectedPaths, false);
        }

        private static void EnsureAtlasOutputDirectory()
        {
            if (!Directory.Exists(AtlasResPath))
                Directory.CreateDirectory(AtlasResPath);
        }

        private static void ResetBuildState()
        {
            _changedAtlasFolders.Clear();
            _curAtlasInfoByKey.Clear();
            _scannedFolderNames.Clear();
            GetOldAtlasInfo();
        }

        private static bool ValidateSelectedAtlasFolders(string[] folderPaths)
        {
            for (int i = folderPaths.Length - 1; i >= 0; i--)
            {
                string dir = folderPaths[i];
                if (dir.Contains(BigBgNoAtlasFolderName))
                {
                    GameLogger.LogFatalError($"BuildAltasHelper.ValidateSelectedAtlasFolders folder must not build atlas. Path={dir}", Channel.UI);
                    return false;
                }

                if (!dir.Contains(OriginAtlasPicFoldPath) || !Directory.Exists(dir))
                {
                    GameLogger.LogFatalError(
                        $"BuildAltasHelper.ValidateSelectedAtlasFolders invalid folder path. Path={dir}, ExpectedRoot={OriginAtlasPicFoldPath}",
                        Channel.UI);
                    return false;
                }
            }

            return true;
        }

        private static void GetOldAtlasInfo()
        {
            var infoFile = AtlasInfoFilePath + AtlasInfoFileName;
            var resObj = AssetDatabase.LoadAssetAtPath<GameObject>(infoFile);
            if (resObj == null)
            {
                GameLogger.Log($"BuildAltasHelper.GetOldAtlasInfo creating AtlasInfo prefab. Path={infoFile}", Channel.UI);
                _atlasInfoRoot = new GameObject();
                PrefabUtility.SaveAsPrefabAsset(_atlasInfoRoot, infoFile);
            }
            else
                _atlasInfoRoot = GameObject.Instantiate(resObj) as GameObject;

            var infoSavers = _atlasInfoRoot.GetComponents<SpriteAtlasInfoSaver>();
            _curAtlasInfoByKey = new DictionaryList<string, SpriteAtlasInfoSaver>();
            foreach (var saver in infoSavers)
            {
                if (saver == null || string.IsNullOrEmpty(saver.key))
                {
                    GameObject.DestroyImmediate(saver);
                    continue;
                }

                //全部图集重打，则hasCheckModify=true，代表已被对比
                saver.hasCheckModify = false;
                _curAtlasInfoByKey.Add(saver.key, saver);
            }
        }

        private static void ScanSelectedFolds(bool isAllCreate, string[] selectFoldPaths = null, bool isForceRebuild = false)
        {
            if (isAllCreate)
            {
                DirectoryInfo atlasFolder = new DirectoryInfo(selectFoldPaths[0]);//获取Atlas文件夹下的所有文件夹数据

                //Atlas目录下的所有子目录
                DirectoryInfo[] subDirectories = atlasFolder.GetDirectories();
                float index = 0;
                //遍历所有文件夹内的图片数据，并生成该文件夹的MD5
                foreach (var selectFolder in subDirectories)
                {
                    if (selectFolder.FullName.Contains(BigBgNoAtlasFolderName))
                        continue;
                        
                    CompareFoldMD5(selectFolder, isForceRebuild);
                    index++;
                    if (!_isJenkinsBuild)
                        EditorUtility.DisplayProgressBar("对比MD5", "正在对比图集MD5: " + selectFolder.Name, index / subDirectories.Length);
                }
            }
            else
            {
                if (selectFoldPaths.Length < 1)
                {
                    GameLogger.LogFatalError("BuildAltasHelper.ScanSelectedFolds selected folder paths are empty.", Channel.UI);
                    return;
                }

                //所有选中的文件夹
                UnityEngine.Object[] selectedFolds = Selection.GetFiltered(typeof(DefaultAsset), SelectionMode.Assets);
                float index = 0;
                //遍历所有文件夹内的图片数据，并生成该文件夹的MD5
                foreach (var selectFolder in selectedFolds)
                {
                    var path = AssetDatabase.GetAssetPath(selectFolder);
                    DirectoryInfo selectAtlasFolderInfo = new DirectoryInfo(path);
                    CompareFoldMD5(selectAtlasFolderInfo, isForceRebuild);
                    index++;
                    EditorUtility.DisplayProgressBar("对比MD5", "正在对比图集MD5: " + selectAtlasFolderInfo.Name, index / selectedFolds.Length);
                }
            }

            DoPackAllFinish(isAllCreate);
        }

        private static void DoPackAllFinish(bool isAllCreate)
        {
            DeleteUselessAtlas(isAllCreate);
            EditorUtility.ClearProgressBar();
            PrefabUtility.SaveAsPrefabAsset(_atlasInfoRoot, AtlasInfoFilePath + AtlasInfoFileName);
            GameLogger.Log("BuildAltasHelper.DoPackAllFinish completed.", Channel.UI);
            GameObject.DestroyImmediate(_atlasInfoRoot);
            SortFiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ShowBuildSummaryDialogIfNeeded();
            _deleteAtlasName = null;
            _updateAtlasName = null;
        }

        private static void ShowBuildSummaryDialogIfNeeded()
        {
            if (_isJenkinsBuild)
                return;

            bool hasUpdated = !string.IsNullOrEmpty(_updateAtlasName);
            bool hasDeleted = !string.IsNullOrEmpty(_deleteAtlasName);
            if (!hasUpdated && !hasDeleted)
                return;

            string message = "更新了以下图集：" + (_updateAtlasName ?? string.Empty)
                + "\n删除以下图集：" + (_deleteAtlasName ?? string.Empty);
            EditorUtility.DisplayDialog("更新图集", message, "确定");
        }

        private static void CompareFoldMD5(DirectoryInfo selectFolder, bool isForceRebuild)
        {
            var path = selectFolder.FullName;
            _scannedFolderNames.Add(selectFolder.Name);

            //文件夹内所有的文件
            var allPicFileLt = selectFolder.GetFiles().ToList();

            //文件夹内所有.meta文件
            var metaFilesLt = selectFolder.GetFiles("*.meta").ToList();

            //文件夹内剔除.meta文件后剩余的.png或其他格式的图片文件
            allPicFileLt = allPicFileLt.Except(metaFilesLt, new FileInfoComparer()).ToList();

            FileInfo fi = new FileInfo(Md5HelperTxtPath);
            //创建用于统计改文件夹MD5值的txt文本
            StreamWriter sw;
            if (!File.Exists(Md5HelperTxtPath))
                sw = fi.CreateText();
            else
                sw = fi.AppendText();

            //遍历png的数组生成每个png文件的MD5值并写入保存到txt文本中
            CalculateFilesMD5(allPicFileLt.ToArray(), path, sw);

            sw.Close();
            sw.Dispose();
            //生成保存MD5值的txt文本的MD5当做这个文件夹的最终MD5值记录
            var totalFileNum = selectFolder.GetFiles().Length.ToString();
            var finialFs = new FileStream(Md5HelperTxtPath, FileMode.Open);
            var reuslt = CalculateFileMD5(finialFs, selectFolder.Name, totalFileNum);
            //强制全部重打
            if (isForceRebuild)
                AddAtlasToNeedToPack(selectFolder.Name, reuslt);
            else if (!CheckAndCompareMD5(reuslt, selectFolder.Name))
            {
                string atlasPath = AtlasResPath + selectFolder.Name + ".spriteAtlas";
                SpriteAtlas atlasIsExit = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                if (atlasIsExit == null)
                    AddAtlasToNeedToPack(selectFolder.Name, reuslt);
                else if (!CheckNormalAtlasPngInfoIsSame(allPicFileLt, atlasIsExit))
                    AddAtlasToNeedToPack(selectFolder.Name, reuslt);
            }
            //关闭并且删除MD5Helper.txt
            finialFs.Close();
            finialFs.Dispose();
            fi.Delete();

            if (_changedAtlasFolders.Count > 0)
                BuildTargetFoldAtlasData(selectFolder.Name, path);
        }

        private static void SortFiles()
        {
            DirectoryInfo dir = new DirectoryInfo(AtlasResPath);
            FileInfo[] arrFi = dir.GetFiles("*.spriteAtlas");
            SortAsFileName(ref arrFi);
        }
        private static void SortAsFileName(ref FileInfo[] arrFi)
        {
            Array.Sort(arrFi, (FileInfo x, FileInfo y) => { return x.Name.CompareTo(y.Name); });
        }

        private static void AddDeleteAtlas(string atlasName)
        {
            _deleteAtlasName += "\n" + atlasName;
        }
        private static void AddUpdateAtlas(string atlasName)
        {
            _updateAtlasName += "\n" + atlasName;
        }
        /// <summary>
        /// 添加数据到等待更新的图集列表中
        /// </summary>
        private static void AddAtlasToNeedToPack(string atlasName, string md5)
        {
            if (_curAtlasInfoByKey.TryGetValue(atlasName, out SpriteAtlasInfoSaver infoData))
            {
                _changedAtlasFolders.Add(atlasName, md5);
                infoData.hasCheckModify = true;
                return;
            }

            _changedAtlasFolders.Add(atlasName, md5);
        }

        private static void DeleteUselessAtlas(bool isAllCreate)
        {
            var result = new List<string>();
            for (int i = 0, max = _curAtlasInfoByKey.Count; i < max; i++)
            {
                var data = _curAtlasInfoByKey.GetValueAt(i);
                if (!data.hasCheckModify && _scannedFolderNames.Contains(data.key))
                    result.Add(data.key);
                else if (isAllCreate && !data.hasCheckModify)
                    result.Add(data.key);
            }
            if (result.Count <= 0)
                return;

            for (int i = 0, max = result.Count; i < max; i++)
            {
                string path = AtlasResPath + result[i] + ".spriteAtlas";
                if (!_curAtlasInfoByKey.TryGetValue(result[i], out SpriteAtlasInfoSaver data))
                    continue;

                GameObject.DestroyImmediate(data);
                AddDeleteAtlas(data.key);
                _curAtlasInfoByKey.Remove(result[i]);
                AssetDatabase.DeleteAsset(path);
                GameLogger.LogError($"BuildAltasHelper.DeleteUselessAtlas removed atlas, source assets deleted. Key={result[i]}", Channel.UI);
            }
        }

        private static bool CheckNormalAtlasPngInfoIsSame(List<FileInfo> selectFoldPNGs, SpriteAtlas atlasInfo)
        {
            var sprinteArr = new Sprite[atlasInfo.spriteCount];
            atlasInfo.GetSprites(sprinteArr);

            var spriteList = sprinteArr.ToList();
            spriteList.Sort((a, b) =>
            {
                return a.name.Substring(0, a.name.LastIndexOf("(")).CompareTo(b.name.Substring(0, b.name.LastIndexOf("(")));
            });
            selectFoldPNGs.Sort((a, b) =>
            {
                return a.Name.Substring(0, a.Name.LastIndexOf(".")).CompareTo(b.Name.Substring(0, b.Name.LastIndexOf(".")));
            });
            var fileCount = selectFoldPNGs.Count;
            if (fileCount != atlasInfo.spriteCount)
                return false;
            for (int i = 0, max = atlasInfo.spriteCount; i < max; i++)
            {
                var sprinte = sprinteArr[i];
                //代表现有图集数据中有空引用，有删除改动未上传
                if (sprinte == null)
                {
                    GameLogger.LogError($"BuildAltasHelper.CheckNormalAtlasPngInfoIsSame missing sprite reference. Atlas={atlasInfo.name}", Channel.UI);
                    return false;
                }
            }
            for (int i = 0, max = fileCount; i < max; i++)
            {
                var fileName = selectFoldPNGs[i].Name.Substring(0, selectFoldPNGs[i].Name.LastIndexOf("."));
                var atlasName = spriteList[i].name.Substring(0, spriteList[i].name.LastIndexOf("("));
                if (!fileName.Equals(atlasName))
                {
                    GameLogger.LogError($"BuildAltasHelper.CheckNormalAtlasPngInfoIsSame sprite mismatch. Atlas={atlasInfo.name}, File={fileName}", Channel.UI);
                    return false;
                }
            }
            return true;
        }

        private static void BuildTargetFoldAtlasData(string foldName, string foldPath)
        {
            var allPicFilesPath = Directory.GetFiles(foldPath, "*.*", SearchOption.AllDirectories);
            var meteFilesPath = Directory.GetFiles(foldPath, "*.meta", SearchOption.AllDirectories);
            allPicFilesPath = allPicFilesPath.Except(meteFilesPath).ToArray();

            // 空图集文件夹跳过生成（勿删空文件夹，可能影响其他图集 guid）
            if (allPicFilesPath.Length == 0)
            {
                _changedAtlasFolders.Clear();
                return;
            }

            foreach (KeyValuePair<string, string> kvp in _changedAtlasFolders)
                AddUpdateAtlas(kvp.Key);

            List<SortStruct> picObjInfos = new List<SortStruct>();
            float index = 0;
            foreach (var picPath in allPicFilesPath)
            {
                if (_changedAtlasFolders.ContainsKey(foldName))
                {
                    var newPicPath = picPath.Replace("\\", "/");
                    var picAssetPath = DataPathToAssetPath(newPicPath);
                    var picObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(picAssetPath);
                    picObjInfos.Add(new SortStruct
                    {
                        Obj = picObj,
                        Path = picAssetPath,
                    });
                }

                index++;
                if (!_isJenkinsBuild)
                    EditorUtility.DisplayProgressBar("图集数据", "正在生成图集数据: " + foldName, 1);
            }
            picObjInfos.Sort((a, b) =>
            {
                return a.Path.CompareTo(b.Path);
            });
            var atlasInfo = PretreatmentPicDatas(foldName, picObjInfos);
            DeleteOldAtlasReferenceData(foldName);
            GerenateNewSprintAtlas(atlasInfo, out var splitCount);

            picObjInfos.Clear();
            //通过反射获取图集Preview如果成功则图集数据OK
            CheckSpriteAtlasIsSuccessBuild(splitCount);

            AssetDatabase.SaveAssets();
            EditorUtility.ClearProgressBar();
            _changedAtlasFolders.Clear();
        }

        /// <summary>
        /// 预处理图片数据
        /// </summary>
        private static AtlasInfo PretreatmentPicDatas(string atlasName, List<SortStruct> picObjInfos)
        {
            if (string.IsNullOrEmpty(atlasName) || picObjInfos.Count <= 0)
                return null;

            AtlasInfo info = new AtlasInfo
            {
                Objs = new List<Object>(),
                ObjsExtraInfo = new List<ExtraObjsInfo>(),
                AtlasName = atlasName,
            };

            for (int i = 0, max = picObjInfos.Count; i < max; i++)
            {
                SortStruct data = picObjInfos[i];
                if (info.IsHaveAlpha == false)
                    info.IsHaveAlpha = IsHaveAlpha(data.Path);

                info.Objs.Add(data.Obj);
            }
            return info;
        }

        /// <summary>
        /// 删除旧的图集及其相关数据
        /// </summary>
        private static void DeleteOldAtlasReferenceData(string atlasName)
        {
            //是否存在图集根目录
            if (!Directory.Exists(AtlasResPath))
            {
                Directory.CreateDirectory(AtlasResPath);
                return;
            }

            string[] files = Directory.GetFiles(AtlasResPath, $"{atlasName}.spriteAtlas", SearchOption.AllDirectories);
            if (files.Length <= 0)
                return;

            if (files.Length > 1)
                GameLogger.LogError($"BuildAltasHelper.DeleteOldAtlasReferenceData multiple atlas files found. Key={atlasName}", Channel.UI);

            if (_curAtlasInfoByKey.TryGetValue(atlasName, out SpriteAtlasInfoSaver value))
            {
                _curAtlasInfoByKey.Remove(atlasName);
                GameObject.DestroyImmediate(value);
            }

            string path = AtlasResPath + atlasName + ".spriteAtlas";
            AssetDatabase.DeleteAsset(path);
        }

        private static bool IsNeedLowerSize(string atlasName)
        {
            return _lowerSizeAtlasFolders.Contains(atlasName);
        }

        /// <summary>
        /// 生成目标图集数据
        /// </summary>
        private static void GerenateNewSprintAtlas(AtlasInfo info, out int splitCount)
        {
            splitCount = 1;
            string name = info.AtlasName;
            Object[] picObjs = info.Objs.ToArray();

            int maxSize = IsNeedLowerSize(name) ? LowerAtlasMaxTextureSize : DefaultAtlasMaxTextureSize;
            SpriteAtlas spriteAtlas = new SpriteAtlas();
            SpriteAtlasPackingSettings spriteAtlasPackingSettings = spriteAtlas.GetPackingSettings();
            spriteAtlasPackingSettings.enableRotation = false;
            spriteAtlasPackingSettings.enableTightPacking = false;
            spriteAtlasPackingSettings.padding = 2;
            spriteAtlas.SetPackingSettings(spriteAtlasPackingSettings);

            TextureImporterPlatformSettings iosPlatformSettings = spriteAtlas.GetPlatformSettings("iPhone");
            iosPlatformSettings.format = TextureImporterFormat.ASTC_4x4;
            iosPlatformSettings.overridden = true;
            iosPlatformSettings.maxTextureSize = maxSize;
            iosPlatformSettings.textureCompression = TextureImporterCompression.Compressed;
            iosPlatformSettings.allowsAlphaSplitting = true;
            spriteAtlas.SetPlatformSettings(iosPlatformSettings);

            TextureImporterPlatformSettings androidPlatformSettings = spriteAtlas.GetPlatformSettings("Android");
            androidPlatformSettings.format = TextureImporterFormat.ETC2_RGBA8;
            androidPlatformSettings.overridden = true;
            androidPlatformSettings.maxTextureSize = maxSize;
            spriteAtlas.SetPlatformSettings(androidPlatformSettings);

            TextureImporterPlatformSettings wind64PlatformSettings = spriteAtlas.GetPlatformSettings("Standalone");
            wind64PlatformSettings.format = TextureImporterFormat.RGBA32;
            wind64PlatformSettings.maxTextureSize = maxSize;
            wind64PlatformSettings.overridden = true;
            spriteAtlas.SetPlatformSettings(wind64PlatformSettings);

            spriteAtlas.Add(picObjs);
            spriteAtlas.SetIncludeInBuild(false);
            GameLogger.Log($"BuildAltasHelper.GerenateNewSprintAtlas building atlas. Key={name}", Channel.UI);
            try
            {
                AssetDatabase.CreateAsset(spriteAtlas, AtlasResPath + name + ".spriteAtlas");
            }
            catch
            {
                GameLogger.LogError($"BuildAltasHelper.GerenateNewSprintAtlas CreateAsset failed. Key={name}", Channel.UI);
            }
            EditorUtility.SetDirty(spriteAtlas);
            AssetDatabase.Refresh();

            string[] pngNames = new string[picObjs.Length];
            int i = 0;
            foreach (var obj in picObjs)
            {
                pngNames[i] = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(obj));
                i++;
            }

            // 保存图集信息
            if (_curAtlasInfoByKey.HasKey(name))
            {
                _curAtlasInfoByKey[name].pngNames = pngNames;

                if (_changedAtlasFolders.TryGetValue(name, out var md5))
                    _curAtlasInfoByKey[name].md5 = md5;
                else
                    GameLogger.LogError($"BuildAltasHelper.GerenateNewSprintAtlas MD5 missing for existing saver. Key={name}", Channel.UI);
            }
            else
            {
                var saver = _atlasInfoRoot.GetOrAddComponent<SpriteAtlasInfoSaver>();
                saver.key = name;
                saver.pngNames = pngNames;
                if (_changedAtlasFolders.TryGetValue(saver.key, out var md5))
                    saver.md5 = md5;
                else
                    GameLogger.LogError($"BuildAltasHelper.GerenateNewSprintAtlas MD5 missing for new saver. Key={name}", Channel.UI);
            }
        }

        /// <summary>
        /// 检测图集数据是否成功生成
        /// </summary>
        private static void CheckSpriteAtlasIsSuccessBuild(int splitCount = 1)
        {
            float index = 0;
            foreach (var kvp in _changedAtlasFolders)
            {
                GetTextureCount(AssetDatabase.LoadAssetAtPath(AtlasResPath + kvp.Key + ".spriteAtlas", typeof(SpriteAtlas)) as SpriteAtlas);
                index++;

                if (!_isJenkinsBuild)
                    EditorUtility.DisplayProgressBar("校验图集生成结果中", "正在校验图集数据: " + kvp.Key, index / _changedAtlasFolders.Count);
            }
        }

        private static bool GetTextureCount(SpriteAtlas atlas)
        {
            if (atlas == null)
                return true;
            MethodInfo getPreviewTextureMI = typeof(SpriteAtlasExtensions).GetMethod("GetPreviewTextures", BindingFlags.Static | BindingFlags.NonPublic);
            Texture2D[] atlasTextures = (Texture2D[])getPreviewTextureMI.Invoke(null, new System.Object[] { atlas });
            var result = atlasTextures == null ? 0 : atlasTextures.Length;
            if (result > 1)
                GameLogger.LogError($"BuildAltasHelper.GetTextureCount atlas split into multiple groups, consider splitting. Key={atlas.name}, GroupCount={result}", Channel.UI);
            else if (result == 0)
            {
                GameLogger.LogError($"BuildAltasHelper.GetTextureCount atlas build failed, rebuild required. Key={atlas.name}", Channel.UI);
                return false;
            }

            return true;
        }

        private static string DataPathToAssetPath(string path)
        {
            return path.Substring(path.IndexOf("Assets/", StringComparison.Ordinal));
        }

        private static void RecursiveDirectory(string path, List<string> allfiles, bool recursive, params string[] ignoreExtensions)
        {
            string[] files = Directory.GetFiles(path);
            string[] dirs = Directory.GetDirectories(path);
            for (int i = 0, max = files.Length; i < max; i++)
            {
                string file = files[i].Replace('\\', '/');
                string ext = Path.GetExtension(file);
                bool findExt = false;
                for (int j = 0, count = ignoreExtensions.Length; j < count; j++)
                {
                    if (!ext.EndsWith(ignoreExtensions[j]))
                        continue;

                    findExt = true;
                    break;
                }

                if (findExt)
                    continue;
                allfiles.Add(file);
            }
            if (recursive)
            {
                for (int i = 0, max = dirs.Length; i < max; i++)
                    RecursiveDirectory(dirs[i].Replace('\\', '/'), allfiles, recursive, ignoreExtensions);
            }
        }
        private static bool IsHaveAlpha(string path)
        {
            try
            {
                TextureImporter import = AssetImporter.GetAtPath(path) as TextureImporter;
                if (import != null && import.DoesSourceTextureHaveAlpha())
                    return true;

                return false;
            }
            catch
            {
                GameLogger.LogError($"BuildAltasHelper.IsHaveAlpha texture import check failed. Path={path}", Channel.UI);
                return false;
            }
        }

        private static void CalculateFilesMD5(FileInfo[] infos, string path, StreamWriter sw)
        {
            foreach (var file in infos)
            {
                FileStream fs = new FileStream(Path.Combine(path, file.Name), FileMode.Open);
                var result = CalculateFileMD5(fs, file.Name);
                sw.WriteLine(result);
                fs.Close();
            }
        }
        private static string CalculateFileMD5(FileStream fs, string fileName, string fileCount = "")
        {
            MD5 md5 = MD5.Create();
            md5 = new MD5CryptoServiceProvider();
            byte[] targetData = md5.ComputeHash(fs);
            StringBuilder strBuilder = new StringBuilder();

            //文内内容的MD5再拼接文件名称的MD5 用来处理更改文件名的情况
            byte[] fileNameBytes = Encoding.UTF8.GetBytes(fileName);

            //再额外拼接对应的文件个数，用来处理美术导入失败，需要重新导入后再次触发图集生成
            byte[] fileCountBytes = Encoding.UTF8.GetBytes(fileCount);

            for (int i = 0; i < targetData.Length; i++)
                strBuilder.AppendFormat("{0:x2}", targetData[i]);

            for (int i = 0; i < fileNameBytes.Length; i++)
                strBuilder.AppendFormat("{0:x2}", fileNameBytes[i]);

            for (int i = 0; i < fileCountBytes.Length; i++)
                strBuilder.AppendFormat("{0:x2}", fileCountBytes[i]);

            return strBuilder.ToString();
        }
        private static bool CheckAndCompareMD5(string curMD5, string key)
        {
            bool result = false;
            if (_curAtlasInfoByKey.TryGetValue(key, out SpriteAtlasInfoSaver infoData))
            {
                if (HaveModify(curMD5, infoData.md5))
                {
                    _changedAtlasFolders.Add(key, curMD5);
                    result = true;
                }

                infoData.hasCheckModify = true;
            }
            else
            {
                _changedAtlasFolders.Add(key, curMD5);
                result = true;
            }

            return result;
        }
        private static bool HaveModify(string curMD5, string preMD5)
        {
            StringComparer comparer = StringComparer.OrdinalIgnoreCase;
            return comparer.Compare(curMD5, preMD5) != 0;
        }

        public struct SortStruct
        {
            public Object Obj;
            public string Path;
        }

        public sealed class ExtraObjsInfo
        {
            public bool IsHaveAlpha;
            public int PicSizeType;
        }

        public sealed class AtlasInfo
        {
            public List<Object> Objs;
            public List<ExtraObjsInfo> ObjsExtraInfo;
            public bool IsHaveAlpha;
            public string AtlasName;
        }

        private sealed class FileInfoComparer : IEqualityComparer<FileInfo>
        {
            public bool Equals(FileInfo x, FileInfo y)
            {
                if (ReferenceEquals(x, y))
                    return true;

                if (x is null || y is null)
                    return false;

                return string.Equals(x.FullName, y.FullName, StringComparison.OrdinalIgnoreCase);
            }

            public int GetHashCode(FileInfo obj)
            {
                return obj == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.FullName);
            }
        }
    }
}
