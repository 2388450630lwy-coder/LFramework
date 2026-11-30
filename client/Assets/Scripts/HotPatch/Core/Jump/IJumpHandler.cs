using cfg;
using Cysharp.Threading.Tasks;

namespace Game.Core
{
    public interface IJumpHandler
    {
        JumpType JumpType { get; }
        JumpCheckResult Check(in JumpParam param);
        UniTask<bool> ExecuteAsync(JumpParam param);
    }
}
