using System;
using System.Collections.Generic;
using System.IO;
using Game.Logger;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 区分「全局」与「当前玩家」两套数据；每次 Set 后会自动保存。
    /// </summary>
    public static class LocalDataPrefs
    {
        private const string LogTag = "[LocalDataPrefs]";
        private const string ClientDataDirectoryName = "ClientData";
        private const string GlobalDirectoryName = "Global";
        private const string UserDirectoryName = "User";
        private const string DefaultPrefsFileName = "Default.json";
        private const string LocalRedDotPrefsFileName = "LocalRedDot.json";

        private static readonly string DataRoot = Path.Combine(Application.persistentDataPath, ClientDataDirectoryName);

        private static long _playerId;
        private static LocalDataPrefsScope _globalScope;
        private static LocalDataPrefsScope _playerScope;
        private static LocalDataPrefsScope _playerRedDotScope;

        /// <summary>全局本地数据（与账号无关，本机共用）</summary>
        public static LocalDataPrefsScope Global
        {
            get
            {
                if (_globalScope == null)
                {
                    string path = Path.Combine(DataRoot, GlobalDirectoryName, DefaultPrefsFileName);
                    _globalScope = new LocalDataPrefsScope(() => path);

                }

                return _globalScope;
            }
        }

        /// <summary>当前玩家本地数据（按 SetPlayerId 区分账号）</summary>
        public static LocalDataPrefsScope Player
        {
            get
            {
                if (_playerScope == null)
                {
                    string path = Path.Combine(DataRoot, UserDirectoryName, _playerId.ToString(), DefaultPrefsFileName);
                    _playerScope = new LocalDataPrefsScope(() => path);
                }

                return _playerScope;
            }
        }

        /// <summary>当前玩家本地红点记录数据</summary>
        public static LocalDataPrefsScope PlayerRedDot
        {
            get
            {
                if (_playerRedDotScope == null)
                {
                    string path = Path.Combine(DataRoot, UserDirectoryName, _playerId.ToString(), LocalRedDotPrefsFileName);
                    _playerRedDotScope = new LocalDataPrefsScope(() => path);
                }
                
                return _playerRedDotScope;
            }
        }

        /// <summary>设置当前玩家 ID（登录/切换账号时调用），玩家数据将写入对应 User/{uid}/ 目录</summary>
        public static void SetPlayerId(long uid)
        {
            if (_playerId == uid)
                return;

            _playerId = uid;
            _playerScope?.Invalidate();
            _playerRedDotScope?.Invalidate();
        }

        public static long GetPlayerId()
        {
            return _playerId;
        }

        public class LocalDataPrefsScope
        {
            private const string IntDataKey = "intData";
            private const string FloatDataKey = "floatData";
            private const string StringDataKey = "stringData";
            private const string BoolDataKey = "boolData";
            private const string ObjectDataKey = "objectData";

            private static readonly string[] TypeKeys = { IntDataKey, FloatDataKey, StringDataKey, BoolDataKey, ObjectDataKey };

            private readonly Func<string> _pathGetter;
            private Dictionary<string, JToken> _cache;
            private bool _dirty;
            private bool _hasRecoveredBackup;

            internal LocalDataPrefsScope(Func<string> pathGetter)
            {
                if (pathGetter == null)
                {
                    GameLogger.LogError($"{LogTag} LocalDataPrefsScope 创建失败: pathGetter 为 null");
                    _pathGetter = () => string.Empty;
                    return;
                }

                _pathGetter = pathGetter;
            }

            private string PrefsPath
            {
                get { return _pathGetter(); }
            }

            private Dictionary<string, JToken> Cache
            {
                get
                {
                    if (_cache == null)
                        Load();

                    return _cache;
                }
            }

            /// <summary>使缓存失效，下次访问时按当前路径重新加载（如切换玩家后调用）</summary>
            public void Invalidate()
            {
                _cache = null;
            }

            /// <summary>从 JSON 文件加载到内存</summary>
            public void Load()
            {
                _cache = new Dictionary<string, JToken>(StringComparer.Ordinal);
                _dirty = false;
                _hasRecoveredBackup = false;
                for (int i = 0; i < TypeKeys.Length; i++)
                    _cache[TypeKeys[i]] = new JObject();

                string path = PrefsPath;
                if (TryLoadFile(path))
                    return;

                _hasRecoveredBackup = TryLoadFile(path + ".bak");
            }

            private bool TryLoadFile(string path)
            {
                try
                {
                    if (!File.Exists(path))
                        return false;

                    JObject obj = JObject.Parse(File.ReadAllText(path));
                    foreach (JProperty property in obj.Properties())
                        _cache[property.Name] = property.Value;

                    for (int i = 0; i < TypeKeys.Length; i++)
                    {
                        if (!(_cache[TypeKeys[i]] is JObject))
                            _cache[TypeKeys[i]] = new JObject();
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    GameLogger.LogWarning($"{LogTag} Load failed, path={path}, error={ex.Message}");
                    return false;
                }
            }

            /// <summary>将当前内存中的数据写回 JSON 文件</summary>
            public void Save()
            {
                TrySave();
            }

            public bool TrySave()
            {
                if (_cache == null || !_dirty)
                    return true;

                string path = PrefsPath;
                string temporaryPath = path + ".tmp";
                try
                {
                    string directory = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(directory))
                        Directory.CreateDirectory(directory);

                    JObject obj = new JObject();
                    foreach (KeyValuePair<string, JToken> entry in _cache)
                        obj[entry.Key] = entry.Value;

                    using (FileStream stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write))
                    {
                        using (StreamWriter writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false), 1024, true))
                        {
                            writer.Write(obj.ToString(Formatting.Indented));
                            writer.Flush();
                        }
                        stream.Flush(true);
                    }

                    ReplaceFile(temporaryPath, path);
                    _dirty = false;
                    _hasRecoveredBackup = false;
                    return true;
                }
                catch (Exception ex)
                {
                    // Reload committed data before any later save can publish this failed mutation.
                    Invalidate();
                    _dirty = false;
                    GameLogger.LogError($"{LogTag} TrySave failed, path={path}, error={ex.Message}");
                    return false;
                }
            }

            private void ReplaceFile(string temporaryPath, string path)
            {
                if (!File.Exists(path))
                {
                    File.Move(temporaryPath, path);
                    return;
                }

                string backupPath = path + ".bak";
                try
                {
                    File.Replace(temporaryPath, path, _hasRecoveredBackup ? null : backupPath);
                    return;
                }
                catch (PlatformNotSupportedException)
                {
                    // Some Unity platforms lack atomic replacement; retain a readable recovery copy.
                }

                if (!_hasRecoveredBackup)
                    File.Copy(path, backupPath, true);
                File.Delete(path);
                File.Move(temporaryPath, path);
            }

            private JObject GetOrCreateTypeBucket(string typeKey)
            {
                JObject bucket = Cache[typeKey] as JObject;
                if (bucket == null)
                {
                    bucket = new JObject();
                    Cache[typeKey] = bucket;
                }

                return bucket;
            }

            private void SetValue(string typeKey, string key, JToken value)
            {
                if (string.IsNullOrEmpty(key))
                    return;

                JObject bucket = GetOrCreateTypeBucket(typeKey);
                bucket[key] = value ?? JValue.CreateNull();
                _dirty = true;
                Save();
            }

            private JToken GetValue(string typeKey, string key)
            {
                if (string.IsNullOrEmpty(key))
                    return null;

                if (!(Cache[typeKey] is JObject bucket))
                    return null;

                return bucket[key];
            }

            private bool DeleteFromBucket(string typeKey, string key)
            {
                if (!(Cache[typeKey] is JObject bucket))
                    return false;

                if (!bucket.Remove(key))
                    return false;

                _dirty = true;
                return true;
            }

            public void SetInt(string key, int value)
            {
                SetValue(IntDataKey, key, new JValue(value));
            }

            public int GetInt(string key, int defaultValue = 0)
            {
                JToken token = GetValue(IntDataKey, key);
                if (token == null)
                    return defaultValue;

                if (token.Type == JTokenType.Integer)
                    return token.Value<int>();

                if (token.Type == JTokenType.String && int.TryParse(token.Value<string>(), out int parsed))
                    return parsed;

                return defaultValue;
            }

            public void SetFloat(string key, float value)
            {
                SetValue(FloatDataKey, key, new JValue(value));
            }

            public float GetFloat(string key, float defaultValue = 0f)
            {
                JToken token = GetValue(FloatDataKey, key);
                if (token == null)
                    return defaultValue;

                if (token.Type == JTokenType.Float || token.Type == JTokenType.Integer)
                    return token.Value<float>();

                if (token.Type == JTokenType.String && float.TryParse(token.Value<string>(), out float parsed))
                    return parsed;

                return defaultValue;
            }

            public void SetString(string key, string value)
            {
                SetValue(StringDataKey, key, value != null ? new JValue(value) : JValue.CreateNull());
            }

            public string GetString(string key, string defaultValue = "")
            {
                JToken token = GetValue(StringDataKey, key);
                if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                    return defaultValue ?? string.Empty;

                if (token.Type == JTokenType.String)
                    return token.Value<string>() ?? defaultValue ?? string.Empty;

                return token.ToString();
            }

            public void SetBool(string key, bool value)
            {
                SetValue(BoolDataKey, key, new JValue(value));
            }

            public bool GetBool(string key, bool defaultValue = false)
            {
                JToken token = GetValue(BoolDataKey, key);
                if (token == null)
                    return defaultValue;

                if (token.Type == JTokenType.Boolean)
                    return token.Value<bool>();

                if (token.Type == JTokenType.Integer)
                    return token.Value<int>() != 0;

                if (token.Type == JTokenType.String)
                    return bool.TryParse(token.Value<string>(), out bool parsed) && parsed;

                return defaultValue;
            }

            public void SetObject<T>(string key, T value)
            {
                TrySetObject(key, value);
            }

            public bool TrySetObject<T>(string key, T value)
            {
                if (string.IsNullOrEmpty(key))
                    return false;

                try
                {
                    JToken token = value == null ? JValue.CreateNull() : JToken.FromObject(value);
                    GetOrCreateTypeBucket(ObjectDataKey)[key] = token;
                    _dirty = true;
                    return TrySave();
                }
                catch (Exception ex)
                {
                    GameLogger.LogError($"{LogTag} TrySetObject failed, key={key}, error={ex.Message}");
                    return false;
                }
            }

            public T GetObject<T>(string key, T defaultValue = default)
            {
                JToken token = GetValue(ObjectDataKey, key);
                if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                    return defaultValue;

                try
                {
                    return token.ToObject<T>();
                }
                catch (Exception ex)
                {
                    GameLogger.LogWarning($"{LogTag} GetObject 反序列化失败, key={key}, type={typeof(T).Name}, error={ex.Message}");
                    return defaultValue;
                }
            }

            public bool HasKey(string key)
            {
                if (string.IsNullOrEmpty(key))
                    return false;

                for (int i = 0; i < TypeKeys.Length; i++)
                {
                    JToken token = GetValue(TypeKeys[i], key);
                    if (token != null && token.Type != JTokenType.Null && token.Type != JTokenType.Undefined)
                        return true;
                }

                return false;
            }

            public void DeleteKey(string key)
            {
                if (string.IsNullOrEmpty(key))
                    return;

                bool removed = false;
                for (int i = 0; i < TypeKeys.Length; i++)
                    removed |= DeleteFromBucket(TypeKeys[i], key);

                if (removed)
                    Save();
            }

            public void DeleteAll()
            {
                if (_cache == null)
                    return;

                for (int i = 0; i < TypeKeys.Length; i++)
                    Cache[TypeKeys[i]] = new JObject();

                _dirty = true;
                Save();
            }

            public string GetFilePath()
            {
                return PrefsPath;
            }
        }
    }
}
