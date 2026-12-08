using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Provider;
using Android.Runtime;
using Android.Speech.Tts;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using Java.Util;

namespace RecallApp;

// Recall runs as a local web page (Assets/index.html) inside a WebView.
// The page talks to Android through window.AndroidBridge for speech and file saving.
[Activity(Label = "@string/app_name", MainLauncher = true, Exported = true,
    Theme = "@android:style/Theme.DeviceDefault.NoActionBar",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.ScreenLayout |
                           ConfigChanges.SmallestScreenSize | ConfigChanges.KeyboardHidden | ConfigChanges.UiMode,
    WindowSoftInputMode = SoftInput.AdjustResize)]
public class MainActivity : Activity, TextToSpeech.IOnInitListener
{
    const int PickFileRequest = 42;
    internal WebView Web = null!;
    internal TextToSpeech? Tts;
    internal bool TtsReady;
    IValueCallback? fileCallback;
    BackCallback? backCallback;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Black behind the status and navigation bars, matching the page's black header (white system icons)
        var frame = new FrameLayout(this);
        frame.SetBackgroundColor(Color.ParseColor("#111111"));
        // Keep the page clear of the status bar and navigation bar (Android 15+ draws edge to edge)
        frame.SetOnApplyWindowInsetsListener(new InsetsListener());

        Web = new WebView(this);
        var s = Web.Settings;
        s.JavaScriptEnabled = true;
        s.DomStorageEnabled = true;          // localStorage keeps decks and progress
        s.AllowFileAccess = true;
        s.MediaPlaybackRequiresUserGesture = false;
        Web.SetWebViewClient(new LocalOnlyClient());
        Web.SetWebChromeClient(new Chrome(this));
        s.UserAgentString += " RecallApp/1"; // lets the page know it runs inside the app
        frame.AddView(Web, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        SetContentView(frame);
        // Only after SetContentView: the window's decor view (and its insets controller) doesn't exist before that
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
            Window?.DecorView?.WindowInsetsController?.SetSystemBarsAppearance(0,
                (int)(WindowInsetsControllerAppearance.LightStatusBars | WindowInsetsControllerAppearance.LightNavigationBars));

        Tts = new TextToSpeech(this, this);

        if (savedInstanceState != null) Web.RestoreState(savedInstanceState);
        else Web.LoadUrl("file:///android_asset/index.html");

        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            backCallback = new BackCallback(this);
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, backCallback);
        }
    }

    internal void GoBack()
    {
        if (Web.CanGoBack()) Web.GoBack(); else Finish();
    }

#pragma warning disable CA1422 // OnBackPressed is only used below Android 13
    public override void OnBackPressed() => GoBack();
#pragma warning restore CA1422

    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        Web.SaveState(outState);
    }

    protected override void OnPause()
    {
        base.OnPause();
        Tts?.Stop();
    }

    protected override void OnDestroy()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33) && backCallback != null)
            OnBackInvokedDispatcher.UnregisterOnBackInvokedCallback(backCallback);
        Tts?.Shutdown();
        base.OnDestroy();
    }

    // ---------- text-to-speech ----------
    public void OnInit(OperationResult status)
    {
        TtsReady = status == OperationResult.Success;
        Tts?.SetOnUtteranceProgressListener(new SpeechListener(this));
    }

    internal void Speak(string text, string lang, float rate)
    {
        if (!TtsReady || Tts == null) return;
        Tts.SetLanguage(Locale.ForLanguageTag(lang));
        Tts.SetSpeechRate(rate);
        Tts.Speak(text, QueueMode.Flush, null, "u" + Java.Lang.JavaSystem.CurrentTimeMillis());
    }

    internal bool HasVoice(string lang)
    {
        if (!TtsReady || Tts == null) return true; // don't warn before the engine is ready
        return (int)Tts.IsLanguageAvailable(Locale.ForLanguageTag(lang)) >= 0;
    }

    internal void NotifySpeechDone() =>
        RunOnUiThread(() => Web.EvaluateJavascript("window.__ttsDone && window.__ttsDone()", null));

    // ---------- export: save a deck file to Downloads/Recall ----------
    internal string SaveFile(string name, string text)
    {
        try
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(text);
            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                var values = new ContentValues();
                values.Put(MediaStore.IMediaColumns.DisplayName, name);
                values.Put(MediaStore.IMediaColumns.MimeType, "application/json");
                values.Put(MediaStore.IMediaColumns.RelativePath, Android.OS.Environment.DirectoryDownloads + "/Einfuck");
                var uri = ContentResolver!.Insert(MediaStore.Downloads.ExternalContentUri, values)
                          ?? throw new IOException("no file created");
                using var stream = ContentResolver.OpenOutputStream(uri) ?? throw new IOException("can't write");
                stream.Write(bytes, 0, bytes.Length);
                return $"Saved to Downloads/Einfuck/{name}";
            }
            var dir = GetExternalFilesDir(null)!.AbsolutePath;
            var path = System.IO.Path.Combine(dir, name);
            File.WriteAllBytes(path, bytes);
            return $"Saved to {path}";
        }
        catch (Exception e)
        {
            return "Couldn't save the file: " + e.Message;
        }
    }

    // ---------- import: let the page's <input type=file> pick a file ----------
    internal bool PickFile(IValueCallback callback)
    {
        fileCallback?.OnReceiveValue(null);
        fileCallback = callback;
        var intent = new Intent(Intent.ActionGetContent);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("*/*");
        intent.PutExtra(Intent.ExtraMimeTypes, new[] { "application/json", "text/plain", "application/octet-stream" });
        try { StartActivityForResult(Intent.CreateChooser(intent, "Choose an Einfuck deck (.json)"), PickFileRequest); }
        catch { fileCallback = null; return false; }
        return true;
    }

    protected override void OnActivityResult(int requestCode, [GeneratedEnum] Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode != PickFileRequest || fileCallback == null) return;
        var uris = WebChromeClient.FileChooserParams.ParseResult((int)resultCode, data);
        fileCallback.OnReceiveValue(uris == null ? null
            : new Java.Lang.Object(JNIEnv.NewArray(uris), JniHandleOwnership.TransferLocalRef));
        fileCallback = null;
    }
}

// The page calls prompt("__recall__", '{"cmd":"speak","args":[...]}'); we answer synchronously.
static class Bridge
{
    public const string Tag = "__recall__";

    public static string Handle(MainActivity a, string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;
        var cmd = root.GetProperty("cmd").GetString();
        var args = root.TryGetProperty("args", out var x) ? x : default;
        string Arg(int i) => args.ValueKind == System.Text.Json.JsonValueKind.Array && args.GetArrayLength() > i
            ? (args[i].ValueKind == System.Text.Json.JsonValueKind.String ? args[i].GetString() ?? "" : args[i].GetRawText()) : "";
        switch (cmd)
        {
            case "speak":
                a.Speak(Arg(0), Arg(1), float.TryParse(Arg(2), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : 1f);
                return "ok";
            case "stop": a.Tts?.Stop(); return "ok";
            case "hasVoice": return a.HasVoice(Arg(0)) ? "1" : "0";
            case "saveFile": return a.SaveFile(Arg(0), Arg(1));
            default: return "";
        }
    }
}

class SpeechListener : UtteranceProgressListener
{
    readonly MainActivity a;
    public SpeechListener(MainActivity activity) => a = activity;
    public override void OnStart(string? utteranceId) { }
    public override void OnDone(string? utteranceId) => a.NotifySpeechDone();
#pragma warning disable CS0672, CS0618
    public override void OnError(string? utteranceId) => a.NotifySpeechDone();
#pragma warning restore CS0672, CS0618
}

class Chrome : WebChromeClient
{
    readonly MainActivity a;
    public Chrome(MainActivity activity) => a = activity;
    public override bool OnJsPrompt(WebView? view, string? url, string? message, string? defaultValue, JsPromptResult? result)
    {
        if (message != Bridge.Tag || result == null) return base.OnJsPrompt(view, url, message, defaultValue, result);
        string reply;
        try { reply = Bridge.Handle(a, defaultValue ?? "{}"); } catch (Exception e) { reply = "Error: " + e.Message; }
        result.Confirm(reply);
        return true;
    }

    public override bool OnShowFileChooser(WebView? webView, IValueCallback? filePathCallback, FileChooserParams? fileChooserParams)
        => filePathCallback != null && a.PickFile(filePathCallback);
}

// Everything is bundled offline; links to other sites open in the phone's browser
class LocalOnlyClient : WebViewClient
{
    public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request)
    {
        var url = request?.Url;
        if (url == null || url.Scheme == "file") return false;
        try { view!.Context!.StartActivity(new Intent(Intent.ActionView, url)); } catch { }
        return true;
    }
}

class InsetsListener : Java.Lang.Object, View.IOnApplyWindowInsetsListener
{
    public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            var bars = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout() | WindowInsets.Type.Ime());
            v.SetPadding(bars.Left, bars.Top, bars.Right, bars.Bottom);
        }
        return insets;
    }
}

class BackCallback : Java.Lang.Object, Android.Window.IOnBackInvokedCallback
{
    readonly MainActivity a;
    public BackCallback(MainActivity activity) => a = activity;
    public void OnBackInvoked() => a.GoBack();
}
