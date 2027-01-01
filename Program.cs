using System.Runtime.InteropServices.JavaScript;
using Avalonia;
using Avalonia.Browser;
using Dom;

internal static partial class Program
{
    [JSImport("globalThis.razem.listen")]
    private static partial void Listen([JSMarshalAs<JSType.Function<JSType.String,JSType.String,JSType.String>>] Action<string,string,string> callback);
    [JSImport("globalThis.razem.save")]
    private static partial Task<string> Save(string revision,string payload);
    [JSImport("globalThis.razem.logout")]
    private static partial void Logout();

    public static async Task Main(string[] args)
    {
        App.Connect=Listen;
        App.Write=Save;
        App.Exit=Logout;
        await AppBuilder.Configure<App>().WithInterFont().StartBrowserAppAsync("out");
        // Keep the WASM runtime alive for rendering and Firebase callbacks.
        await Task.Delay(Timeout.Infinite);
    }
}
