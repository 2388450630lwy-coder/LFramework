using System;
using System.Collections.Generic;

namespace Game.Core
{
    public static class AnnouncementEnvironment
    {
        public const string EditorEnv = "editor";
        public const string PreEnv = "pre";
        public const string ProdEnv = "prod";

        public const string EditorBaseUrl = "https://www.lwyzyc.com/game-notices/editor/";
        public const string PreBaseUrl = "https://www.lwyzyc.com/game-notices/pre/";
        public const string ProdBaseUrl = "https://www.lwyzyc.com/game-notices/prod/";

        public const string EditorDataKey = "editor_notice_data.json";
        public const string PreDataKey = "pre_notice_data.json";
        public const string ProdDataKey = "prod_notice_data.json";

        public static string GetActiveEnvironment() => EditorEnv;

        public static string GetBaseUrl(string env)
        {
            return env switch
            {
                EditorEnv => EditorBaseUrl,
                PreEnv => PreBaseUrl,
                ProdEnv => ProdBaseUrl,
                _ => EditorBaseUrl,
            };
        }

        public static string GetAnnouncementDataKey(string env)
        {
            return env switch
            {
                EditorEnv => EditorDataKey,
                PreEnv => PreDataKey,
                ProdEnv => ProdDataKey,
                _ => EditorDataKey,
            };
        }
    }

    [Serializable]
    public sealed class AnnouncementResourceEntry
    {
        public string FileHash;
        public string fileName;
        public long size;
    }

    [Serializable]
    public sealed class AnnouncementManifest
    {
        public Dictionary<string, AnnouncementResourceEntry> files;
        public long revision;
        public int schemaVersion;
        public string version;
    }

    [Serializable]
    public sealed class AnnouncementLocalizedText
    {
        public string cht;
        public string en;
        public string kr;
    }

    [Serializable]
    public sealed class AnnouncementTab
    {
        public int id;
        public int sortOrder;
        public AnnouncementLocalizedText name;
    }

    [Serializable]
    public sealed class AnnouncementItem
    {
        public string id;
        public int tabId;
        public int sortOrder;
        public long startAt;
        public long endAt;
        public bool showRedDot;
        public string entryImage;
        public string contentImage;
        public AnnouncementLocalizedText title;
        public AnnouncementLocalizedText content;
    }

    [Serializable]
    public sealed class AnnouncementData
    {
        public AnnouncementTab[] tabs;
        public AnnouncementItem[] items;
    }

    public sealed class AnnouncementActiveSnapshot
    {
        public AnnouncementManifest Manifest;
        public AnnouncementData Data;
        public string Version;
    }

    public sealed class AnnouncementPrepareResult
    {
        public bool HasDisplayableData;
        public string ActiveVersion;
    }

    public sealed class AnnouncementTabData
    {
        public int Id;
        public string Title;
    }

    public sealed class AnnouncementItemViewData
    {
        public string Id;
        public int TabId;
        public string Title;
        public string Content;
        public string EntryImagePath;
        public string ContentImagePath;
        public bool ShowRedDot;
    }

    public sealed class AnnouncementActivePointer
    {
        public string version;
        public long revision;
    }
}
