using System;
using System.IO;
using Gree.UnityWebView;
using UnityEngine;

namespace Sprint2.Programming
{
    // Isolated compatibility probe. No game commands or network state are executed here.
    public sealed class BlocklyProbe : MonoBehaviour
    {
        public WebViewObject WebView;
        public string LastMessage;
        public string LastError;
        public bool Loaded;

        private void Start()
        {
            Application.runInBackground = true;
            WebView.Init(cb: message => LastMessage = message,
                err: message => { LastError = message; Debug.LogError(message); },
                ld: _ => Loaded = true);
            WebView.SetMargins(0, 0, 0, 0);
            WebView.SetVisibility(true);
            WebView.LoadURL(new Uri(Path.Combine(Application.streamingAssetsPath, "Blockly", "probe.html")).AbsoluteUri);

            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-blockly-self-test") >= 0)
                StartCoroutine(BlocklyProbeSelfTest.Run(this));
        }

        public void CheckBridge()
        {
            WebView.EvaluateJS("window.probe.check();");
        }
    }
}
