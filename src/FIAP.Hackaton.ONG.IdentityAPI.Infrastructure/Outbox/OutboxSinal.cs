namespace FIAP.Hackaton.ONG.IdentityAPI.Infrastructure.Outbox;

public sealed class OutboxSinal : IDisposable
{
    private readonly SemaphoreSlim _sinal = new(0, 1);

    public void Notificar()
    {
        if (_sinal.CurrentCount == 0)
        {
            try
            {
                _sinal.Release();
            }
            catch (SemaphoreFullException)
            {
                return;
            }
        }
    }

    public Task<bool> AguardarAsync(TimeSpan limite, CancellationToken cancellationToken) =>
        _sinal.WaitAsync(limite, cancellationToken);

    public void Dispose() => _sinal.Dispose();
}
