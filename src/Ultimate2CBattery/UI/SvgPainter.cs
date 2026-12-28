using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using D = System.Drawing;

namespace Ultimate2CBattery;

/// <summary>
/// Turns an SVG into plain images: PNG if it is still, animated WebP if it moves. The drawing opens in the isolated browser that
/// comes with Windows (WebView2), out of sight, with programs turned off and every request refused, and only the pixels come out.
/// </summary>
public static class SvgPainter
{
    const int PerSecond = 20, MaxSide = 800;
    const double Memory = 48 << 20;
    const string Page = "https://drawing.invalid/";
    const string Rules = "default-src 'none'; img-src data:; style-src 'unsafe-inline'";

    public static async Task<byte[]> Paint(SvgFile svg)
    {
        string folder = Path.Combine(Path.GetTempPath(), "u2c-svg-" + Guid.NewGuid().ToString("N"));
        CoreWebView2Controller? controller = null;
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var environment = await CoreWebView2Environment.CreateAsync(null, folder);
            controller = await environment.CreateCoreWebView2ControllerAsync(-3); // -3: a window that is never shown
            return await Paint(svg, environment, controller).WaitAsync(limit.Token);
        }
        catch (WebView2RuntimeNotFoundException) { throw new ThemeException(Loc.T("SVG needs Microsoft Edge WebView2, which is missing on this PC. Use PNG, GIF or WebP instead.", "SVG precisa do Microsoft Edge WebView2, que não está neste PC. Use PNG, GIF ou WebP.")); }
        catch (OperationCanceledException) { throw new ThemeException(Loc.T("This SVG takes too long to draw.", "Este SVG demora demais para ser desenhado.")); }
        catch (Exception e) when (e is System.Runtime.InteropServices.COMException or InvalidOperationException or IOException or JsonException or KeyNotFoundException) { throw new ThemeException(Loc.T("This SVG could not be drawn.", "Não foi possível desenhar este SVG.")); }
        finally
        {
            controller?.Close();
            _ = Task.Run(async () => { for (int i = 0; i < 20 && Directory.Exists(folder); i++) { await Task.Delay(500); try { Directory.Delete(folder, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } } });
        }
    }

    static async Task<byte[]> Paint(SvgFile svg, CoreWebView2Environment environment, CoreWebView2Controller controller)
    {
        int count = Math.Max(1, (int)Math.Round(svg.Seconds * PerSecond));
        double scale = Math.Min(MaxSide / Math.Max(svg.Width, svg.Height), Math.Sqrt(Memory / (count * 4 * svg.Width * svg.Height)));
        int w = Math.Max(1, (int)(svg.Width * scale)), h = Math.Max(1, (int)(svg.Height * scale));
        controller.ShouldDetectMonitorScaleChanges = false; controller.BoundsMode = CoreWebView2BoundsMode.UseRawPixels; controller.RasterizationScale = 1;
        controller.Bounds = new D.Rectangle(0, 0, w, h); controller.DefaultBackgroundColor = D.Color.Transparent;

        var web = controller.CoreWebView2;
        var s = web.Settings;
        s.IsScriptEnabled = s.IsWebMessageEnabled = s.AreDefaultScriptDialogsEnabled = s.AreHostObjectsAllowed = s.AreDevToolsEnabled = s.AreDefaultContextMenusEnabled = s.IsPasswordAutosaveEnabled = s.IsGeneralAutofillEnabled = false;
        byte[] html = Encoding.UTF8.GetBytes($"<!doctype html><meta charset=utf-8><style>html,body{{margin:0;width:100%;height:100%;overflow:hidden;background:transparent}}body>svg{{display:block}}</style><body>{svg.Markup}");
        web.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
        web.WebResourceRequested += (_, e) => e.Response = e.Request.Uri == Page
            ? environment.CreateWebResourceResponse(new MemoryStream(html), 200, "OK", $"Content-Type: text/html; charset=utf-8\r\nContent-Security-Policy: {Rules}")
            : environment.CreateWebResourceResponse(null, 403, "Blocked", "");
        web.NavigationStarting += (_, e) => e.Cancel = e.Uri != Page;
        web.FrameNavigationStarting += (_, e) => e.Cancel = true;
        web.NewWindowRequested += (_, e) => e.Handled = true;
        web.DownloadStarting += (_, e) => e.Cancel = true;
        web.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;

        var loaded = new TaskCompletionSource<bool>();
        web.NavigationCompleted += (_, e) => loaded.TrySetResult(e.IsSuccess);
        web.Navigate(Page);
        if (!await loaded.Task) throw new InvalidOperationException();

        var stills = new List<byte[]>();
        for (int i = 0; i < count; i++)
        {
            if (svg.Seconds > 0)
            {
                string t = ((svg.Loops ? svg.Seconds : 0) + i / (double)PerSecond).ToString(CultureInfo.InvariantCulture);
                await web.ExecuteScriptAsync($"for(const s of document.querySelectorAll('svg'))if(!s.ownerSVGElement){{s.pauseAnimations();s.setCurrentTime({t})}}for(const a of document.getAnimations()){{a.pause();a.currentTime={t}*1000}}");
            }
            string answer = await web.CallDevToolsProtocolMethodAsync("Page.captureScreenshot", count == 1 ? """{"format":"png"}""" : """{"format":"webp","quality":92}""");
            stills.Add(JsonDocument.Parse(answer).RootElement.GetProperty("data").GetBytesFromBase64());
        }
        return count == 1 ? stills[0] : WebP.Join(w, h, stills, 1000 / PerSecond);
    }
}
