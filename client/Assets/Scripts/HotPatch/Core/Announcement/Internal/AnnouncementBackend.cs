using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Logger;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class AnnouncementBackend
    {
        private const string CacheFolderName = "AnnouncementCache";
        private const string ActiveFileName = "active.json";
        private const string SnapshotsFolderName = "snapshots";
        private const string ImagesFolderName = "images";
        private const string ReadStatePrefsKeyPrefix = "AnnouncementReadIds_";
        private const int DownloadTimeoutSeconds = 15;
        private const int DownloadAttemptCount = 3;

        private readonly string _environment;
        private readonly string _baseUrl;
        private readonly string _announcementDataKey;

        public AnnouncementBackend()
        {
            _environment = AnnouncementEnvironment.GetActiveEnvironment();
            _baseUrl = AnnouncementEnvironment.GetBaseUrl(_environment);
            _announcementDataKey = AnnouncementEnvironment.GetAnnouncementDataKey(_environment);
        }

        public string Environment => _environment;
        public string AnnouncementDataKey => _announcementDataKey;

        public string GetCacheRoot()
        {
            return Path.Combine(Application.persistentDataPath, CacheFolderName, _environment);
        }

        public async UniTask<byte[]> DownloadBytesAsync(string url, CancellationToken cancellationToken)
        {
            if (!HttpManager.TryGetInstance(out HttpManager httpManager))
            {
                GameLogger.LogError("AnnouncementBackend.DownloadBytesAsync failed, HttpManager unavailable.", Game.Logger.Channel.NetWork);
                return null;
            }

            var config = new HttpRequestConfig { TimeoutSeconds = DownloadTimeoutSeconds, MaxRetryCount = 0 };
            for (int attempt = 0; attempt < DownloadAttemptCount; attempt++)
            {
                if (cancellationToken.IsCancellationRequested)
                    return null;

                if (attempt > 0)
                {
                    int delayMs = attempt == 1 ? 1000 : 3000;
                    delayMs += UnityEngine.Random.Range(0, 200);
                    await UniTask.Delay(delayMs, cancellationToken: cancellationToken);
                }

                HttpResponse response = await httpManager.GetAsync(url, config, cancellationToken);
                if (response.IsSuccess && response.RawData != null && response.RawData.Length > 0)
                    return response.RawData;

                GameLogger.LogWarning(
                    $"Announcement download failed. Env={_environment}, Url={url}, Attempt={attempt + 1}, Status={response.StatusCode}, Error={response.ErrorMessage}",
                    Game.Logger.Channel.NetWork);
            }

            return null;
        }

        public string BuildManifestUrl()
        {
            long ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return CombineUrl(_baseUrl, $"manifest.json?ts={ts}");
        }

        public string BuildResourceUrl(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return null;

            return CombineUrl(_baseUrl, fileName);
        }

        public bool TryLoadLocalSnapshot(out AnnouncementActiveSnapshot snapshot)
        {
            snapshot = null;
            if (!TryReadActivePointer(out AnnouncementActivePointer pointer) || string.IsNullOrEmpty(pointer.version))
                return false;

            string snapshotDir = GetSnapshotDirectory(pointer.version);
            string manifestPath = Path.Combine(snapshotDir, "manifest.json");
            string announcementPath = Path.Combine(snapshotDir, "announcement.json");
            if (!File.Exists(manifestPath) || !File.Exists(announcementPath))
                return false;

            try
            {
                byte[] manifestBytes = File.ReadAllBytes(manifestPath);
                byte[] announcementBytes = File.ReadAllBytes(announcementPath);
                AnnouncementManifest manifest = DeserializeManifest(manifestBytes);
                AnnouncementData data = DeserializeAnnouncement(announcementBytes);
                if (manifest == null || data == null)
                    return false;

                snapshot = new AnnouncementActiveSnapshot
                {
                    Manifest = manifest,
                    Data = data,
                    Version = pointer.version,
                };
                return true;
            }
            catch (Exception ex)
            {
                GameLogger.LogWarning($"AnnouncementBackend.TryLoadLocalSnapshot failed. Env={_environment}, Error={ex.Message}", Game.Logger.Channel.Resource);
                return false;
            }
        }

        public bool TrySaveSnapshot(string version, byte[] manifestBytes, byte[] announcementBytes, AnnouncementManifest manifest)
        {
            if (string.IsNullOrEmpty(version) || manifestBytes == null || announcementBytes == null || manifest == null)
                return false;

            try
            {
                string cacheRoot = GetCacheRoot();
                Directory.CreateDirectory(cacheRoot);
                string snapshotDir = GetSnapshotDirectory(version);
                Directory.CreateDirectory(snapshotDir);

                string manifestPath = Path.Combine(snapshotDir, "manifest.json");
                string announcementPath = Path.Combine(snapshotDir, "announcement.json");
                WriteAllBytesAtomic(manifestPath, manifestBytes);
                WriteAllBytesAtomic(announcementPath, announcementBytes);

                var pointer = new AnnouncementActivePointer { version = version, revision = manifest.revision };
                string activeJson = JsonConvert.SerializeObject(pointer);
                WriteAllTextAtomic(Path.Combine(cacheRoot, ActiveFileName), activeJson);
                return true;
            }
            catch (Exception ex)
            {
                GameLogger.LogError($"AnnouncementBackend.TrySaveSnapshot failed. Env={_environment}, Version={version}, Error={ex.Message}", Game.Logger.Channel.Resource);
                return false;
            }
        }

        public AnnouncementManifest DeserializeManifest(byte[] bytes) => Deserialize<AnnouncementManifest>(bytes, "manifest");

        public AnnouncementData DeserializeAnnouncement(byte[] bytes) => Deserialize<AnnouncementData>(bytes, "data");

        private static T Deserialize<T>(byte[] bytes, string kind) where T : class
        {
            if (bytes == null || bytes.Length == 0)
                return null;

            try
            {
                string json = Encoding.UTF8.GetString(bytes);
                return JsonConvert.DeserializeObject<T>(json);
            }
            catch (Exception ex)
            {
                GameLogger.LogWarning($"Announcement {kind} parse failed. Error={ex.Message}", Game.Logger.Channel.Resource);
                return null;
            }
        }

        public bool TryValidateEntryBytes(byte[] bytes, AnnouncementResourceEntry entry, out string reason)
        {
            reason = null;
            if (entry == null)
            {
                reason = "entry is null";
                return false;
            }

            if (bytes == null)
            {
                reason = "bytes is null";
                return false;
            }

            if (bytes.LongLength != entry.size)
            {
                reason = $"size mismatch expected={entry.size} actual={bytes.LongLength}";
                return false;
            }

            string hash = ComputeSha256Hex(bytes);
            if (!string.Equals(hash, entry.FileHash, StringComparison.Ordinal))
            {
                reason = $"hash mismatch expected={entry.FileHash} actual={hash}";
                return false;
            }

            return true;
        }

        public bool TryGetManifestEntry(AnnouncementManifest manifest, string logicalKey, out AnnouncementResourceEntry entry)
        {
            entry = null;
            if (manifest?.files == null || string.IsNullOrEmpty(logicalKey))
                return false;

            return manifest.files.TryGetValue(logicalKey, out entry) && entry != null;
        }

        public bool TryResolveFileEntry(AnnouncementManifest manifest, string pathInJson, out AnnouncementResourceEntry entry)
        {
            entry = null;
            if (manifest?.files == null || string.IsNullOrEmpty(pathInJson))
                return false;

            if (manifest.files.TryGetValue(pathInJson, out entry) && entry != null)
                return true;

            foreach (KeyValuePair<string, AnnouncementResourceEntry> pair in manifest.files)
            {
                if (pair.Value != null && string.Equals(pair.Value.fileName, pathInJson, StringComparison.Ordinal))
                {
                    entry = pair.Value;
                    return true;
                }
            }

            return false;
        }

        public bool TryReadImageBytes(string fileHash, out byte[] bytes)
        {
            bytes = null;
            if (string.IsNullOrEmpty(fileHash))
                return false;

            string path = GetImageFilePathInternal(fileHash);
            if (!File.Exists(path))
                return false;

            try
            {
                bytes = File.ReadAllBytes(path);
                return bytes != null && bytes.Length > 0;
            }
            catch (Exception ex)
            {
                GameLogger.LogWarning($"AnnouncementBackend.TryReadImageBytes failed. Hash={fileHash}, Error={ex.Message}", Game.Logger.Channel.Resource);
                return false;
            }
        }

        public bool TryWriteImageBytes(string fileHash, byte[] bytes)
        {
            if (string.IsNullOrEmpty(fileHash) || bytes == null || bytes.Length == 0)
                return false;

            try
            {
                string imagesDir = Path.Combine(GetCacheRoot(), ImagesFolderName);
                Directory.CreateDirectory(imagesDir);
                WriteAllBytesAtomic(GetImageFilePathInternal(fileHash), bytes);
                return true;
            }
            catch (Exception ex)
            {
                GameLogger.LogWarning($"AnnouncementBackend.TryWriteImageBytes failed. Hash={fileHash}, Error={ex.Message}", Game.Logger.Channel.Resource);
                return false;
            }
        }

        public bool IsRead(string announcementId)
        {
            if (string.IsNullOrEmpty(announcementId))
                return false;

            HashSet<string> ids = LoadReadIds();
            return ids.Contains(announcementId);
        }

        public void MarkRead(string announcementId)
        {
            if (string.IsNullOrEmpty(announcementId))
                return;

            HashSet<string> ids = LoadReadIds();
            if (!ids.Add(announcementId))
                return;

            SaveReadIds(ids);
        }

        public static string ComputeSha256Hex(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return string.Empty;

            using SHA256 sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(bytes);
            var builder = new StringBuilder(hash.Length * 2);
            for (int i = 0; i < hash.Length; i++)
                builder.Append(hash[i].ToString("x2"));

            return builder.ToString();
        }

        private HashSet<string> LoadReadIds()
        {
            string key = ReadStatePrefsKeyPrefix + _environment;
            List<string> list = LocalDataPrefs.Global.GetObject(key, new List<string>());
            return list != null ? new HashSet<string>(list) : new HashSet<string>();
        }

        private void SaveReadIds(HashSet<string> ids)
        {
            string key = ReadStatePrefsKeyPrefix + _environment;
            LocalDataPrefs.Global.SetObject(key, new List<string>(ids));
        }

        private bool TryReadActivePointer(out AnnouncementActivePointer pointer)
        {
            pointer = null;
            string path = Path.Combine(GetCacheRoot(), ActiveFileName);
            if (!File.Exists(path))
                return false;

            try
            {
                string json = File.ReadAllText(path);
                pointer = JsonConvert.DeserializeObject<AnnouncementActivePointer>(json);
                return pointer != null && !string.IsNullOrEmpty(pointer.version);
            }
            catch (Exception ex)
            {
                GameLogger.LogWarning($"AnnouncementBackend.TryReadActivePointer failed. Error={ex.Message}", Game.Logger.Channel.Resource);
                return false;
            }
        }

        private string GetSnapshotDirectory(string version)
        {
            return Path.Combine(GetCacheRoot(), SnapshotsFolderName, SanitizeDirectoryName(version));
        }

        private string GetImageFilePathInternal(string fileHash)
        {
            return Path.Combine(GetCacheRoot(), ImagesFolderName, SanitizeDirectoryName(fileHash) + ".bin");
        }

        private static string SanitizeDirectoryName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "unknown";

            foreach (char invalid in Path.GetInvalidFileNameChars())
                name = name.Replace(invalid, '_');

            return name;
        }

        private static void WriteAllBytesAtomic(string targetPath, byte[] bytes)
        {
            string directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string tempPath = targetPath + ".tmp";
            File.WriteAllBytes(tempPath, bytes);
            if (File.Exists(targetPath))
                File.Delete(targetPath);

            File.Move(tempPath, targetPath);
        }

        private static void WriteAllTextAtomic(string targetPath, string text)
        {
            WriteAllBytesAtomic(targetPath, Encoding.UTF8.GetBytes(text ?? string.Empty));
        }

        private static string CombineUrl(string baseUrl, string relative)
        {
            if (string.IsNullOrEmpty(baseUrl) || string.IsNullOrEmpty(relative))
                return null;

            if (relative.Contains('\\') || relative.Contains("..") ||
                relative.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                relative.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                GameLogger.LogError($"AnnouncementBackend invalid relative url. Relative={relative}", Game.Logger.Channel.NetWork);
                return null;
            }

            if (!baseUrl.EndsWith("/", StringComparison.Ordinal))
                baseUrl += "/";

            return baseUrl + relative.TrimStart('/');
        }
    }
}
