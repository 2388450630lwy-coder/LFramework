using Fantasy;
using Fantasy.Async;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Game.Core;
using Game.GamePlay.Model;

namespace Game.GamePlay.Service
{
    public sealed class G2C_PlayerSyncHandler : Message<G2C_PlayerSync>
    {
        protected override async FTask Run(Session session, G2C_PlayerSync message)
        {
            if (NetWorkManager.Instance.Session == session && LoginModel.Instance.State == LoginState.Succeeded
                && PlayerModel.Instance.PlayerId == message.Player.PlayerId)
            {
                PlayerModel.Instance.Apply(message.Player);
                ItemModel.Instance.Apply(message.Player.Items);
            }
            await FTask.CompletedTask;
        }
    }
}
