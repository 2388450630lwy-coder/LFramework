namespace Entity.Accounts;

public static class AccountOperations
{
    private static readonly object SyncRoot = new();
    private static readonly TaskCompletionSource Drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static int _activeCount;
    private static bool _isStopping;

    public static bool TryBegin()
    {
        lock (SyncRoot)
        {
            if (_isStopping)
            {
                return false;
            }
            _activeCount++;
            return true;
        }
    }

    public static void Complete()
    {
        lock (SyncRoot)
        {
            _activeCount--;
            if (_isStopping && _activeCount == 0)
            {
                Drained.TrySetResult();
            }
        }
    }

    public static Task StopAsync()
    {
        lock (SyncRoot)
        {
            _isStopping = true;
            if (_activeCount == 0)
            {
                Drained.TrySetResult();
            }
            return Drained.Task;
        }
    }
}
