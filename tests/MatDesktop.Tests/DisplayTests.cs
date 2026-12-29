namespace MatDesktop.Tests;

/// <summary>The start on a Mac whose display sleeps: a window waits, a job does not, an update is postponed and comes once.</summary>
[Collection(nameof(DisplayTests))]
[CollectionDefinition(nameof(DisplayTests), DisableParallelization = true)]
public sealed class DisplayTests : IDisposable
{
    private readonly Func<bool> _probe = MatDisplay.Probe;
    private readonly TimeSpan _interval = MatDisplay.Interval;
    private readonly TimeSpan _settling = MatDisplay.Settling;
    private volatile bool _isOn;

    public DisplayTests()
    {
        MatDisplay.Probe = () => _isOn;
        MatDisplay.Interval = TimeSpan.FromMilliseconds(5);
        MatDisplay.Settling = TimeSpan.Zero;
    }

    public void Dispose() => (MatDisplay.Probe, MatDisplay.Interval, MatDisplay.Settling) = (_probe, _interval, _settling);

    /// <summary>A Mac answers for its own display, which may sleep while the tests run; anywhere else a window can always start.</summary>
    [Fact]
    public void Only_a_Mac_can_say_no()
    {
        MatDisplay.Probe = _probe;
        Assert.True(MatDisplay.IsOn || OperatingSystem.IsMacOS());
    }

    [Fact]
    public async Task A_start_waits_until_the_display_is_on()
    {
        var start = Task.Run(() => MatDisplay.WaitUntilOn(["--tray"]));
        await Task.Delay(100);
        Assert.False(start.IsCompleted);

        _isOn = true;
        await start.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Theory]
    [InlineData("--configure", "--autostart=yes")]
    [InlineData("--self-test", "report.txt")]
    public async Task A_start_with_a_job_is_not_held_back(params string[] args) =>
        await Task.Run(() => MatDisplay.WaitUntilOn(args)).WaitAsync(TimeSpan.FromSeconds(10));

    [Fact]
    public async Task Postponed_work_comes_once_when_the_display_is_on()
    {
        var calls = 0;
        var done = new TaskCompletionSource();

        Task Work()
        {
            if (!MatDisplay.PostponeUntilOn(Work))
            {
                calls++;
                done.SetResult();
            }

            return Task.CompletedTask;
        }

        await Work();
        await Work(); // the timer of the next check, the display still sleeps
        await Task.Delay(100);
        Assert.Equal(0, calls);

        _isOn = true;
        await done.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(100);
        Assert.Equal(1, calls);

        // and it can be postponed again the next night
        (_isOn, done) = (false, new TaskCompletionSource());
        await Work();
        Assert.Equal(1, calls);
        _isOn = true;
        await done.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(2, calls);
    }

    [Fact]
    public void With_the_display_on_nothing_is_postponed()
    {
        _isOn = true;
        Assert.False(MatDisplay.PostponeUntilOn(() => throw new InvalidOperationException("not to be called")));
    }
}
