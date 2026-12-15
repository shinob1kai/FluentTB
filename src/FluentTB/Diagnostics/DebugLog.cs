using System;
using System.Diagnostics;
using Newtonsoft.Json;

namespace FluentTB
{
    internal static class DebugLog
    {
        [Conditional("FLUENTTB_AGENT_DIAGNOSTICS")]
        public static void Write(string location, string message, object data, string hypothesisId, string runId = "pre-fix")
        {
            try
            {
                string line = JsonConvert.SerializeObject(new
                {
                    sessionId = "964ba0",
                    location,
                    message,
                    data,
                    hypothesisId,
                    runId,
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                });
                TaskbarDiagnostics.Log(line);
            }
            catch (Exception ex) { Trace.WriteLine("FluentTB diagnostic serialization failed: " + ex); }
        }
    }
}
