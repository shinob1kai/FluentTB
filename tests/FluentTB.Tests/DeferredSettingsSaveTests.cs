using System;
using System.Windows.Threading;
using FluentTB.Public;

namespace FluentTB.Tests
{
    internal static class DeferredSettingsSaveTests
    {
        public static int Run()
        {
            int checks = 0;
            void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
            void Wait(int milliseconds)
            {
                var frame = new DispatcherFrame();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
                timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
                timer.Start();
                Dispatcher.PushFrame(frame);
            }

            int saves = 0;
            var save = new DeferredSettingsSave(() => { saves++; return true; });
            save.Flush();
            Check(saves == 0, "Opening or leaving an unchanged page does not save");
            save.Queue(); save.Queue();
            Check(saves == 0, "Rapid edits are deferred");
            Wait(500);
            Check(saves == 1, "Rapid edits are saved automatically once");
            Wait(400);
            Check(saves == 1, "A saved edit does not repeat");
            save.Queue(); save.Flush();
            Check(saves == 2, "Leaving before the delay flushes the pending edit");
            Wait(400);
            Check(saves == 2, "A flushed edit is not saved again by the timer");

            int attempts = 0;
            var retry = new DeferredSettingsSave(() => ++attempts > 1);
            retry.Queue(); retry.Flush(); retry.Flush(); retry.Flush();
            Check(attempts == 2, "A failed save stays pending for a later retry");
            return checks;
        }
    }
}
