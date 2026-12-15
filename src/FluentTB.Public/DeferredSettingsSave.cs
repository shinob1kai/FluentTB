using System;
using System.Windows.Threading;

namespace FluentTB.Public;

internal sealed class DeferredSettingsSave
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly Func<bool> save;
    private bool pending;

    public DeferredSettingsSave(Func<bool> save)
    {
        this.save = save;
        timer.Tick += (_, _) => Flush();
    }

    public void Queue()
    {
        pending = true;
        timer.Stop();
        timer.Start();
    }

    public void Flush()
    {
        timer.Stop();
        if (pending && save()) pending = false;
    }
}
