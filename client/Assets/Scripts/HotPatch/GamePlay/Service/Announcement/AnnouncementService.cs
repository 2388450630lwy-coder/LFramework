using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;

namespace Game.GamePlay.Service
{
    public sealed class AnnouncementService : GameService<AnnouncementService>
    {
        private const int ManifestSchemaVersion = 2;
        private const int InitialTextureSize = 2;
        private const float SpritePixelsPerUnit = 100f;

        private readonly Dictionary<string, Sprite> _spriteCache = new();
        private AnnouncementBackend _backend;

        protected override void OnInit()
        {
            _backend = new AnnouncementBackend();
        }

        public override void Dispose()
        {
            ClearSprites();
            _backend = null;
        }

        public bool TryLoadLocalSnapshot(out AnnouncementActiveSnapshot snapshot)
        {
            return _backend.TryLoadLocalSnapshot(out snapshot);
        }

        public async UniTask<AnnouncementActiveSnapshot> PrepareForLaunchAsync(CancellationToken cancellationToken = default)
        {
            _backend.TryLoadLocalSnapshot(out AnnouncementActiveSnapshot localSnapshot);
            byte[] manifestBytes = await _backend.DownloadBytesAsync(_backend.BuildManifestUrl(), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (manifestBytes == null)
                return localSnapshot;

            AnnouncementManifest manifest = _backend.DeserializeManifest(manifestBytes);
            if (!IsSupportedManifest(manifest))
            {
                GameLogger.LogError($"Announcement unsupported schema. Env={_backend.Environment}, Schema={manifest?.schemaVersion}", Game.Logger.Channel.Resource);
                return localSnapshot;
            }

            if (localSnapshot != null && string.Equals(localSnapshot.Version, manifest.version, StringComparison.Ordinal))
                return localSnapshot;

            AnnouncementActiveSnapshot downloaded = await DownloadAnnouncementSnapshotAsync(manifest, manifestBytes,
                cancellationToken);
            if (downloaded != null)
                return downloaded;

            AnnouncementActiveSnapshot retrySnapshot = await RetryAfterManifestRefreshAsync(cancellationToken);
            return retrySnapshot ?? localSnapshot;
        }

        public bool IsRead(string itemId)
        {
            return _backend.IsRead(itemId);
        }

        public void MarkRead(string itemId)
        {
            _backend.MarkRead(itemId);
        }

        public async UniTask<Sprite> GetSpriteAsync(AnnouncementManifest manifest, string pathInJson,
            CancellationToken cancellationToken = default)
        {
            if (manifest == null || string.IsNullOrEmpty(pathInJson))
                return null;

            if (!_backend.TryResolveFileEntry(manifest, pathInJson, out AnnouncementResourceEntry entry))
                return null;

            if (_spriteCache.TryGetValue(entry.FileHash, out Sprite cached))
                return cached;

            if (!_backend.TryReadImageBytes(entry.FileHash, out byte[] bytes))
            {
                bytes = await _backend.DownloadBytesAsync(_backend.BuildResourceUrl(entry.fileName), cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (bytes != null && _backend.TryValidateEntryBytes(bytes, entry, out _))
                    _backend.TryWriteImageBytes(entry.FileHash, bytes);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (bytes == null)
                return null;

            Sprite sprite = CreateSprite(entry.FileHash, bytes);
            if (sprite != null)
                _spriteCache[entry.FileHash] = sprite;

            return sprite;
        }

        private async UniTask<AnnouncementActiveSnapshot> DownloadAnnouncementSnapshotAsync(AnnouncementManifest manifest,
            byte[] manifestBytes, CancellationToken cancellationToken)
        {
            if (!_backend.TryGetManifestEntry(manifest, _backend.AnnouncementDataKey, out AnnouncementResourceEntry entry))
            {
                GameLogger.LogWarning($"Announcement manifest missing data key. Key={_backend.AnnouncementDataKey}, Env={_backend.Environment}", Game.Logger.Channel.Resource);
                return null;
            }

            byte[] bytes = await _backend.DownloadBytesAsync(_backend.BuildResourceUrl(entry.fileName), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (bytes == null)
                return null;

            if (!_backend.TryValidateEntryBytes(bytes, entry, out string reason))
            {
                GameLogger.LogError($"Announcement data validation failed. Reason={reason}, Env={_backend.Environment}", Game.Logger.Channel.Resource);
                return null;
            }

            AnnouncementData data = _backend.DeserializeAnnouncement(bytes);
            if (data == null || !_backend.TrySaveSnapshot(manifest.version, manifestBytes, bytes, manifest))
                return null;

            return new AnnouncementActiveSnapshot { Manifest = manifest, Data = data, Version = manifest.version };
        }

        private async UniTask<AnnouncementActiveSnapshot> RetryAfterManifestRefreshAsync(CancellationToken cancellationToken)
        {
            byte[] bytes = await _backend.DownloadBytesAsync(_backend.BuildManifestUrl(), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (bytes == null)
                return null;

            AnnouncementManifest manifest = _backend.DeserializeManifest(bytes);
            if (!IsSupportedManifest(manifest))
                return null;

            return await DownloadAnnouncementSnapshotAsync(manifest, bytes, cancellationToken);
        }

        private static bool IsSupportedManifest(AnnouncementManifest manifest)
        {
            return manifest != null && manifest.schemaVersion == ManifestSchemaVersion;
        }

        private static Sprite CreateSprite(string fileHash, byte[] bytes)
        {
            var texture = new Texture2D(InitialTextureSize, InitialTextureSize, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(bytes))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }

            texture.name = $"Announcement_{fileHash}";
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                SpritePixelsPerUnit);
        }

        private void ClearSprites()
        {
            foreach (Sprite sprite in _spriteCache.Values)
            {
                if (sprite == null)
                    continue;

                if (sprite.texture != null)
                    UnityEngine.Object.Destroy(sprite.texture);

                UnityEngine.Object.Destroy(sprite);
            }

            _spriteCache.Clear();
        }
    }
}
