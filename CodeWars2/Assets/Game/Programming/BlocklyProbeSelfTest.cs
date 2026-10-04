using System;
using System.Collections;
using UnityEngine;

namespace Sprint2.Programming
{
    // Opt-in Player check; the normal interactive probe is unchanged.
    internal static class BlocklyProbeSelfTest
    {
        [Serializable]
        private sealed class Reply
        {
            public string type;
            public bool passed;
        }

        public static IEnumerator Run(BlocklyProbe probe)
        {
            float deadline = Time.realtimeSinceStartup + 40f;
            bool requested = false;

            while (Time.realtimeSinceStartup < deadline && string.IsNullOrEmpty(probe.LastError))
            {
                if (!string.IsNullOrEmpty(probe.LastMessage))
                {
                    var reply = JsonUtility.FromJson<Reply>(probe.LastMessage);
                    if (!requested && reply.type == "ready")
                    {
                        requested = true;
                        probe.WebView.EvaluateJS("window.probe.selfTest();");
                    }
                    else if (reply.type == "self-test")
                    {
                        Finish(reply.passed, probe.LastMessage);
                        yield break;
                    }
                }

                yield return null;
            }

            Finish(false, "Timeout or WebView error: " + probe.LastError);
        }

        private static void Finish(bool passed, string detail)
        {
            if (passed) Debug.Log("BLOCKLY_SELF_TEST_PASS " + detail);
            else Debug.LogError("BLOCKLY_SELF_TEST_FAIL " + detail);

            Application.Quit(passed ? 0 : 1);
        }
    }
}
