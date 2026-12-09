using System.Collections.Generic;

namespace Game.Core
{
    public readonly struct JumpParam
    {
        public int JumpId { get; }
        public IReadOnlyList<int> IntParams { get; }
        public IReadOnlyList<string> StrParams { get; }

        public JumpParam(int jumpId, IReadOnlyList<int> intParams, IReadOnlyList<string> strParams)
        {
            JumpId = jumpId;
            IntParams = intParams;
            StrParams = strParams;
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
