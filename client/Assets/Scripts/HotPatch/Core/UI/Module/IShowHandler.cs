namespace Game.Core.UI.Module
{
    public interface IShowHandler<TData>
    {
        void OnShowData(TData data);
    }
}
