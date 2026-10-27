namespace Game.Core
{
    public abstract class SingleObject<TObject> : SingleCase where TObject : SingleContext
    {
        public TObject Context { get; internal set; }

        internal override void Release()
        {
            base.Release();
            Context = null;
        }
    }
}
