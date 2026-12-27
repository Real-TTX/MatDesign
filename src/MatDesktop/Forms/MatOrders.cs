// Plain C#, only System: the core of a program can use it.
namespace MatDesktop;

/// <summary>
/// What somebody does in the window, on its way to somebody else who does it (a page, a server). Every order has a number, and the answer carries the number of the last one that was carried out: what
/// was said before that is older than what somebody has done since, and would move the slider back under the hand. While something moves only one value is on its way; the end of it always arrives.
/// For one thread.
/// </summary>
/// <param name="tell">Sends an order by its name; false when nobody listens.</param>
/// <param name="clock">For tests.</param>
public sealed class MatOrders(Func<string, object, bool> tell, TimeProvider? clock = null)
{
    /// <summary>Who has not answered for so long is not going to.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(1);

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private int _last;
    private int _answered;
    private long _began;
    private (string Name, Func<int, object> Make)? _next;

    /// <summary>The last order is not answered yet: what comes now may be older than it.</summary>
    public bool IsWaiting => _last > _answered && _clock.GetElapsedTime(_began) < Patience;

    /// <summary>Sends an order.</summary>
    /// <param name="name">What it is called.</param>
    /// <param name="make">Makes it with its number.</param>
    /// <param name="isMoving">There is more to come: what there is no time for is left out.</param>
    public void Send(string name, Func<int, object> make, bool isMoving = false)
    {
        ArgumentNullException.ThrowIfNull(make);
        if (isMoving && IsWaiting)
        {
            _next = (name, make);
            return;
        }

        _next = null;
        if (!tell(name, make(_last + 1)))
        {
            return;
        }

        _last++;
        _began = _clock.GetTimestamp();
    }

    /// <summary>The other side has said how things are.</summary>
    /// <param name="number">Of the last order it has carried out.</param>
    /// <returns>False when that is older than what somebody has done since.</returns>
    public bool Take(int number)
    {
        _answered = Math.Max(_answered, number);
        if (IsWaiting)
        {
            return false;
        }

        if (_next is not { } next)
        {
            return true;
        }

        Send(next.Name, next.Make);
        return false;
    }

    /// <summary>Somebody new is there, who counts from the beginning.</summary>
    public void Forget() => (_last, _answered, _next) = (0, 0, null);
}
