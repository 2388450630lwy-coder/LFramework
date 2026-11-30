using System.Collections.Generic;

namespace Game.Core
{
    public readonly struct JumpParam
    {
        public int JumpId { get; }
        public IReadOnlyList<int> IntParams { get; }
        public IReadOnlyList<string> StrParams { get; }
        public object RuntimeArg { get; }

        public bool HasArgs
        {
            get
            {
                return (IntParams != null && IntParams.Count > 0)
                    || (StrParams != null && StrParams.Count > 0)
                    || RuntimeArg != null;
            }
        }

        public JumpParam(int jumpId, IReadOnlyList<int> intParams, IReadOnlyList<string> strParams,
            object runtimeArg = null)
        {
            JumpId = jumpId;
            IntParams = intParams;
            StrParams = strParams;
            RuntimeArg = runtimeArg;
        }

        public int GetInt(int index, int defaultValue = 0)
        {
            if (IntParams == null || index < 0 || index >= IntParams.Count)
                return defaultValue;

            return IntParams[index];
        }

        public string GetString(int index, string defaultValue = "")
        {
            if (StrParams == null || index < 0 || index >= StrParams.Count)
                return defaultValue;

            return StrParams[index] ?? defaultValue;
        }
    }

    public readonly struct JumpCheckResult
    {
        public static readonly JumpCheckResult Ok = new(true, null);

        public bool IsSuccess { get; }
        public string FailTipKey { get; }

        private JumpCheckResult(bool isSuccess, string failTipKey)
        {
            IsSuccess = isSuccess;
            FailTipKey = failTipKey;
        }

        public static JumpCheckResult Fail(string failTipKey = null)
        {
            return new JumpCheckResult(false, failTipKey);
        }
    }
}
