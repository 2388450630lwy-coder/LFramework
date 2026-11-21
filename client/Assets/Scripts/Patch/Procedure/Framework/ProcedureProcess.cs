using System;
using UnityEngine;

namespace Patch
{
    public class ProcedureProcess : MonoBehaviour
    {
        private IProcedure _curProcedure;
        private IProcedure[] _procedureList;
        private ProcedureSession _session;

        private void Start()
        {
            InitialCtrl.ResetLoading();
            _session = new ProcedureSession();
            CreateProcedureList();
            StartProcedure();
        }

        private void Update()
        {
            InitialCtrl.OnUpdate();
        }

        private void OnDestroy()
        {
            _curProcedure?.Exit();
            _curProcedure = null;
            _procedureList = null;
            _session = null;
            InitialCtrl.Dispose();
        }

        private void StartProcedure()
        {
            var procedureLaunch = GetProcedureObject<ProcedureLaunch>(ProcedureName.ProcedureLaunch);
            _curProcedure = procedureLaunch;
            _curProcedure?.Execute();
        }

        private void CreateProcedureList()
        {
            _procedureList = new IProcedure[(int)ProcedureName.MaxCount];
            RegisterProcedureList();
            InitProcedureList();
        }

        private void RegisterProcedureList()
        {
            RegisterProcedure<ProcedureLaunch>(ProcedureName.ProcedureLaunch);
            RegisterProcedure<ProcedureSplash>(ProcedureName.ProcedureSplash);
            RegisterProcedure<ProcedureInitPackage>(ProcedureName.ProcedureInitPackage);
            RegisterProcedure<ProcedureUpdateVersion>(ProcedureName.ProcedureUpdateVersion);
            RegisterProcedure<ProcedureUpdateManifest>(ProcedureName.ProcedureUpdateManifest);
            RegisterProcedure<ProcedureCreateDownloader>(ProcedureName.ProcedureCreateDownloader);
            RegisterProcedure<ProcedureDownloadFile>(ProcedureName.ProcedureDownloadFile);
            RegisterProcedure<ProcedureDownloadOver>(ProcedureName.ProcedureDownloadOver);
            RegisterProcedure<ProcedureClearCache>(ProcedureName.ProcedureClearCache);
            RegisterProcedure<ProcedureLoadAssembly>(ProcedureName.ProcedureLoadAssembly);
            RegisterProcedure<ProcedureStartGame>(ProcedureName.ProcedureStartGame);
        }

        private void InitProcedureList()
        {
            if (_procedureList == null || _procedureList.Length == 0)
                return;

            for (int i = 0; i < _procedureList.Length; i++)
            {
                try
                {
                    var procedure = _procedureList[i];
                    procedure?.Init(_session, this);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Init ProcedureList[{i}] Error {ex}");
                }
            }
        }

        private void RegisterProcedure<TProcedure>(ProcedureName procedureName) where TProcedure : ProcedureBase, new()
        {
            int index = (int)procedureName;
            if (index < 0 || index >= _procedureList.Length)
                return;

            TProcedure procedure = new TProcedure();
            _procedureList[index] = procedure;
        }

        private TProcedure GetProcedureObject<TProcedure>(ProcedureName procedureName) where TProcedure : ProcedureBase
        {
            int index = (int)procedureName;
            if (index < 0 || index >= _procedureList.Length)
                return null;

            var procedure = _procedureList[index];
            return procedure as TProcedure;
        }

        public void ChangeProcedure<TProcedure>(ProcedureName procedureName) where TProcedure : ProcedureBase
        {
            if (_curProcedure == null)
            {
                Debug.LogError("CurProcedure is null");
                return;
            }

            var procedure = GetProcedureObject<TProcedure>(procedureName);
            if (procedure == null)
            {
                Debug.LogError($"ChangeProcedure {_curProcedure} can't change procedure to {procedureName}");
                return;
            }

            _curProcedure?.Exit();
            _curProcedure = procedure;
            InitialCtrl.ResetLoading();
            InitialCtrl.SetProgress(1f);
            _curProcedure.Execute();
        }

        public void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Release()
        {
            _curProcedure?.Exit();
            _curProcedure = null;
            _procedureList = null;
            _session = null;
            if (this != null && gameObject != null)
                Destroy(gameObject, 0.5f);
        }
    }
}
