namespace Inmobiliaria.Presentation.Common;

/// <summary>
/// Searches while the operator types (Tomás, 2026-12-03): each keystroke restarts a short pause, and only when it ends
/// does the screen search, so typing "raul" asks the database once and not four times. If another operation of the
/// screen is still running when the pause ends, it waits another pause and tries again. Enter still searches at once:
/// the screen's own search calls <see cref="Cancel"/> first, so the pending one does not ask a second time.
/// <para>
/// Ordering is the screen's part: a search that answers after the text changed must drop its answer, because the
/// pending search for the newer text will bring the right one.
/// </para>
/// </summary>
public sealed class LiveSearch
{
    /// <summary>How long the operator must stop typing before the screen searches.</summary>
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(350);

    private readonly Func<Task> _search;
    private readonly Func<bool> _isBusy;
    private CancellationTokenSource? _pending;

    /// <param name="search">The screen's search, as Enter runs it.</param>
    /// <param name="isBusy">True while another operation of the screen runs.</param>
    public LiveSearch(Func<Task> search, Func<bool> isBusy)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(isBusy);

        _search = search;
        _isBusy = isBusy;
    }

    /// <summary>The pause after a keystroke; a test replaces it with one it ends by hand.</summary>
    public Func<CancellationToken, Task> Pause { get; set; } = ct => Task.Delay(Delay, ct);

    /// <summary>The search text changed: search once the operator stops typing.</summary>
    public async Task TypedAsync()
    {
        Cancel();
        var pending = new CancellationTokenSource();
        _pending = pending;
        try
        {
            do
            {
                await Pause(pending.Token);
            }
            while (_isBusy());
        }
        catch (OperationCanceledException)
        {
            return;
        }

        // A keystroke can land between the pause ending and this line: its own pause answers for it.
        if (pending.IsCancellationRequested)
        {
            return;
        }

        if (_pending == pending)
        {
            _pending = null;
        }

        pending.Dispose();
        await _search();
    }

    /// <summary>Drops the pending search, if any: Enter or "Limpiar" answered for it.</summary>
    public void Cancel()
    {
        var pending = _pending;
        _pending = null;
        if (pending is null)
        {
            return;
        }

        pending.Cancel();
        pending.Dispose();
    }
}
