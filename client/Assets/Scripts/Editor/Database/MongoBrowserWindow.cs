using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Game.Editor.Common;
using Game.Editor.Server;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Database
{
    public sealed class MongoBrowserWindow : GameEditorWindow
    {
        private const string WindowTitle = "数据库浏览器";
        private const string AccountCollection = "Accounts";
        private const int DefaultPageSize = 20;
        private readonly EditorSession _session = new EditorSession();
        private string _connection = "mongodb://127.0.0.1:27017";
        private string _dotnetPath;
        private string _database = "fantasy_main";
        private string _collection = string.Empty;
        private string _search = string.Empty;
        private string _filter = "{}";
        private string _sort = "{\"_id\":1}";
        private string _projection = "{}";
        private string[] _databases = Array.Empty<string>();
        private string[] _collections = Array.Empty<string>();
        private string[] _documents = Array.Empty<string>();
        private string _error;
        private int _skip;
        private int _pageSize = DefaultPageSize;
        private bool _hasMore;
        private Vector2 _navigationScroll;
        private Vector2 _documentScroll;
        private Task<MongoBrowserResult> _pending;
        private Action<MongoBrowserResult> _applyResult;
        private CancellationTokenSource _cancellation;
        private IEditorCommand _connectCommand;
        private IEditorCommand _refreshCommand;
        private IEditorCommand _queryCommand;
        private IEditorCommand _previousCommand;
        private IEditorCommand _nextCommand;
        private IEditorCommand _clearSaveCommand;

        protected override bool HasLeftPane { get { return true; } }
        protected override Vector2 MinWindowSize { get { return new Vector2(960f, 600f); } }
        protected override IEditorSession Session { get { return _session; } }
        private bool IsBusy { get { return _pending != null; } }
        private string ProjectPath
        {
            get { return Path.Combine(FantasyServerPaths.ToolsRoot, "DatabaseBrowser", "DatabaseBrowser.csproj"); }
        }

        [MenuItem("游戏框架/服务器/数据库浏览器", false, 101)]
        public static void Open()
        {
            GetWindow<MongoBrowserWindow>().Show();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            titleContent = new GUIContent(WindowTitle);
            _dotnetPath = EditorPrefs.GetString("Game.DatabaseBrowser.DotnetPath",
                File.Exists("/usr/local/share/dotnet/dotnet") ? "/usr/local/share/dotnet/dotnet" : "dotnet");
            string configPath = Path.Combine(FantasyServerPaths.ServerRoot, "Fantasy.config");
            if (File.Exists(configPath))
            {
                XElement config = XElement.Load(configPath).Descendants("database")
                    .FirstOrDefault(element => (string)element.Attribute("dbType") == "MongoDB");
                if (config != null)
                {
                    _connection = (string)config.Attribute("dbConnection") ?? _connection;
                    _database = (string)config.Attribute("dbName") ?? _database;
                }
            }
            _connectCommand = new EditorCommand("连接", OnConnect, () => !IsBusy);
            _refreshCommand = new EditorCommand("刷新集合", OnLoadCollections,
                () => !IsBusy && !string.IsNullOrWhiteSpace(_database));
            _queryCommand = new EditorCommand("查询", OnQuery,
                () => !IsBusy && !string.IsNullOrEmpty(_collection));
            _previousCommand = new EditorCommand("上一页", () => LoadPage(_skip - _pageSize),
                () => !IsBusy && _skip > 0);
            _nextCommand = new EditorCommand("下一页", () => LoadPage(_skip + _pageSize),
                () => !IsBusy && _hasMore);
            _clearSaveCommand = new EditorCommand("一键删档", OnClearSave,
                () => !IsBusy && !string.IsNullOrWhiteSpace(_database));
            EditorApplication.update += OnEditorUpdate;
            _session.SetPresentation("就绪", "请连接数据库");
        }

        private void OnDisable()
        {
            EditorApplication.update -= OnEditorUpdate;
            _cancellation?.Cancel();
            _cancellation?.Dispose();
            _cancellation = null;
            _pending = null;
            _applyResult = null;
        }

        protected override void DrawToolbar()
        {
            EditorToolbar.Draw(() =>
            {
                EditorToolbar.Command(_connectCommand);
                EditorToolbar.Command(_refreshCommand, 72f);
                EditorToolbar.Space();
                EditorToolbar.Command(_queryCommand);
                EditorToolbar.Command(_previousCommand, 60f);
                EditorToolbar.Command(_nextCommand, 60f);
            }, () =>
            {
                EditorToolbar.Command(_clearSaveCommand, 72f);
                EditorToolbar.Label(IsBusy ? "正在执行…" : "浏览", 72f);
            });
        }

        protected override void DrawLeftPane()
        {
            _navigationScroll = EditorGUILayout.BeginScrollView(_navigationScroll);
            using (new EditorGUI.DisabledScope(IsBusy))
            {
                EditorPane.DrawHeader("连接设置");
                EditorGUILayout.LabelField("MongoDB URI");
                EditorGUI.BeginChangeCheck();
                _connection = EditorGUILayout.PasswordField(_connection);
                if (EditorGUI.EndChangeCheck())
                {
                    _databases = Array.Empty<string>();
                    ClearCollection();
                }
                EditorGUILayout.LabelField(".NET 可执行文件");
                EditorGUI.BeginChangeCheck();
                _dotnetPath = EditorGUILayout.TextField(_dotnetPath);
                if (EditorGUI.EndChangeCheck())
                    EditorPrefs.SetString("Game.DatabaseBrowser.DotnetPath", _dotnetPath);
                EditorGUILayout.LabelField("数据库（可直接填写）");
                EditorGUI.BeginChangeCheck();
                _database = EditorGUILayout.TextField(_database);
                if (EditorGUI.EndChangeCheck())
                    ClearCollection();
                foreach (string name in _databases)
                {
                    if (GUILayout.Toggle(_database == name, name, EditorStyles.miniButton))
                    {
                        if (_database != name)
                        {
                            _database = name;
                            OnLoadCollections();
                        }
                    }
                }
                EditorPane.DrawHeader("集合");
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                foreach (string name in _collections)
                {
                    if (name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    if (GUILayout.Toggle(_collection == name, name, EditorStyles.miniButton) && _collection != name)
                    {
                        _collection = name;
                        OnQuery();
                    }
                }
                if (_collections.Length == 0)
                    EditorGUILayout.HelpBox("填写连接与数据库后点击「刷新集合」。", MessageType.Info);
            }
            EditorGUILayout.EndScrollView();
        }

        protected override void DrawContent()
        {
            using (new EditorGUI.DisabledScope(IsBusy))
            {
                EditorGUILayout.LabelField(string.IsNullOrEmpty(_collection) ? "文档" : _database + "." + _collection,
                    EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                _filter = EditorGUILayout.TextField("筛选 Filter", _filter);
                _sort = EditorGUILayout.TextField("排序 Sort", _sort);
                _projection = EditorGUILayout.TextField("字段 Projection", _projection);
                _pageSize = Mathf.Clamp(EditorGUILayout.IntField("每页条数（1–100）", _pageSize), 1, 100);
                if (EditorGUI.EndChangeCheck())
                {
                    _documents = Array.Empty<string>();
                    _skip = 0;
                    _hasMore = false;
                    _session.SetPresentation("查询条件已修改，请点击查询", _database + "." + _collection);
                }
            }
            _documentScroll = EditorGUILayout.BeginScrollView(_documentScroll);
            if (!string.IsNullOrEmpty(_error))
                EditorGUILayout.HelpBox(_error, MessageType.Error);
            if (_documents.Length == 0)
                EditorGUILayout.HelpBox("选择集合并查询。筛选和排序使用 JSON，例如：{\"Level\":{\"$gte\":10}}。",
                    MessageType.Info);
            for (int i = 0; i < _documents.Length; i++)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField("文档 " + (_skip + i + 1), EditorStyles.miniBoldLabel);
                        if (GUILayout.Button("复制 JSON", GUILayout.Width(80f)))
                            EditorGUIUtility.systemCopyBuffer = _documents[i];
                    }
                    float height = EditorStyles.textArea.CalcHeight(new GUIContent(_documents[i]),
                        Mathf.Max(200f, position.width - 400f));
                    EditorGUILayout.SelectableLabel(_documents[i], EditorStyles.textArea,
                        GUILayout.Height(Mathf.Max(EditorGUIUtility.singleLineHeight * 2, height)));
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void OnConnect()
        {
            ClearCollection();
            _databases = Array.Empty<string>();
            BeginRequest("databases", result =>
            {
                _databases = result.Names;
                if (string.IsNullOrWhiteSpace(_database))
                    _database = _databases.FirstOrDefault() ?? string.Empty;
                if (!string.IsNullOrEmpty(_database))
                    OnLoadCollections();
            });
        }

        private void OnLoadCollections()
        {
            ClearCollection();
            BeginRequest("collections", result => _collections = result.Names);
        }

        private void ClearCollection()
        {
            _collection = string.Empty;
            _collections = Array.Empty<string>();
            _documents = Array.Empty<string>();
            _skip = 0;
            _hasMore = false;
        }

        private void OnClearSave()
        {
            bool confirmed = EditorUtility.DisplayDialog("删档",
                $"将删除数据库 {_database} 中 {AccountCollection} 集合的全部存档，此操作不可恢复。", "删除", "取消");
            if (!confirmed)
                return;

            BeginRequest("clearAccounts", result =>
            {
                if (_collection == AccountCollection)
                {
                    _documents = Array.Empty<string>();
                    _skip = 0;
                    _hasMore = false;
                }

                _session.SetPresentation($"已删除 {result.DeletedCount} 条存档", _database + "." + AccountCollection);
            });
        }

        private void OnQuery()
        {
            LoadPage(0);
        }

        private void LoadPage(int skip)
        {
            BeginRequest("find", result =>
            {
                _skip = skip;
                _documents = result.Documents;
                _hasMore = result.HasMore;
                _documentScroll = Vector2.zero;
                _session.SetPresentation($"已读取 {_documents.Length} 条 · 第 {_skip / _pageSize + 1} 页",
                    _database + "." + _collection);
            }, skip);
        }

        private void BeginRequest(string operation, Action<MongoBrowserResult> applyResult, int skip = 0)
        {
            if (IsBusy)
                return;
            _error = null;
            _hasMore = false;
            _cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            _applyResult = applyResult;
            var request = new MongoBrowserRequest
            {
                Operation = operation,
                Connection = _connection,
                Database = _database,
                Collection = _collection,
                Filter = _filter,
                Sort = _sort,
                Projection = _projection,
                Skip = skip,
                Limit = _pageSize
            };
            _pending = MongoBrowserClient.ExecuteAsync(_dotnetPath, ProjectPath, request, _cancellation.Token);
            _session.SetPresentation("正在读取（首次运行会还原并编译查询工具）…");
        }

        private void OnEditorUpdate()
        {
            if (_pending == null || !_pending.IsCompleted)
                return;
            Task<MongoBrowserResult> completed = _pending;
            Action<MongoBrowserResult> applyResult = _applyResult;
            _pending = null;
            _applyResult = null;
            _cancellation.Dispose();
            _cancellation = null;
            if (completed.IsFaulted || completed.IsCanceled)
            {
                _error = completed.IsCanceled ? "读取超时，请检查连接与 .NET SDK。"
                    : completed.Exception.GetBaseException().Message;
                _session.SetPresentation("读取失败", errorCount: 1);
            }
            else
            {
                _session.SetPresentation("读取完成", _database);
                applyResult(completed.Result);
            }
            Repaint();
        }
    }
}
