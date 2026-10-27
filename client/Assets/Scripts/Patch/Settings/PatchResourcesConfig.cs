using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 资源存放地
/// </summary>
[Serializable]
public class PatchResourcesConfig
{
    [SerializeField] 
    private PatchServerTypeEnum _serverType = PatchServerTypeEnum.Intranet;
    public PatchServerTypeEnum ServerType => _serverType;

    [Tooltip("资源包名")] 
    public List<string> _resPackageNames = new List<string> { "Res", "Table", "DLL"};
    public List<string> ResPackageNames => _resPackageNames;

    [Tooltip("游戏场景名")]
    [SerializeField]
    private string _gameSceneName = "GameApp";
    public string GameSceneName => _gameSceneName;

    [Tooltip("是否在构建资源的时候清理上传到服务端目录的老资源")]
    [SerializeField]
    private bool _cleanCommitPathRes = true;
    public bool CleanCommitPathRes => _cleanCommitPathRes;

    [Tooltip("编辑器地址")]
    [SerializeField] 
    private string _editorResourceSourceUrl = "http://127.0.0.1:8081";
    public string EditorResourceSourceUrl => _editorResourceSourceUrl;

    [Tooltip("内网地址")]
    [SerializeField] 
    private string _innerResourceSourceUrl = "http://127.0.0.1:8081";
    public string InnerResourceSourceUrl => _innerResourceSourceUrl;

    [Tooltip("外网地址")]
    [SerializeField] 
    private string _extraResourceSourceUrl = "http://127.0.0.1:8081";
    public string ExtraResourceSourceUrl => _extraResourceSourceUrl;

    [Tooltip("正式地址")]
    [SerializeField] 
    private string _formalResourceSourceUrl = "http://127.0.0.1:8081";
    public string FormalResourceSourceUrl => _formalResourceSourceUrl;
}
