using System;
namespace FluentTB
{
    // The public edition provides no handler and has no audio dependencies.
    public static class AppWheelBridge
    {
        public static Action Cancel { get; set; }
        public static Action<IntPtr, int, int, int> Adjust { get; set; }
    }
}
