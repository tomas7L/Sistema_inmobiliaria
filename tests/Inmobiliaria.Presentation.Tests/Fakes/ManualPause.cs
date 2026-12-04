namespace Inmobiliaria.Presentation.Tests.Fakes;

/// <summary>
/// A <see cref="Common.LiveSearch"/> pause the test ends by hand, so "the operator stopped typing" happens when the test
/// says and never on the machine's clock. Each pause asked for is kept; a cancelled one ends cancelled.
/// </summary>
internal sealed class ManualPause
{
    private readonly List<TaskCompletionSource> _pauses = [];

    /// <summary>How many pauses were asked for, cancelled ones included.</summary>
    public int Count => _pauses.Count;

    public Task WaitAsync(CancellationToken ct)
    {
        var pause = new TaskCompletionSource();
        ct.Register(() => pause.TrySetCanceled(ct));
        _pauses.Add(pause);
        return pause.Task;
    }

    /// <summary>Ends the latest pause, as the operator's stop would.</summary>
    public void Elapse() => _pauses[^1].TrySetResult();
}
