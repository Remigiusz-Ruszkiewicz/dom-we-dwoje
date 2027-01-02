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

    [JSImport("globalThis.razem.actor")]
    private static partial string Actor();
    [JSImport("globalThis.razem.dark")]
    private static partial bool Dark();
    [JSImport("globalThis.razem.theme")]
    private static partial void Theme(bool dark);

    [JSImport("globalThis.razem.space")]
    private static partial void Space([JSMarshalAs<JSType.Function>] Action insert);

    public static async Task Main(string[] args)
    {
        App.Actor=Actor();
        App.ConnectSpace=Space;
        App.Dark=Dark();
        App.ChangeTheme=Theme;
        App.Connect=Listen;
        App.Write=Save;
        App.Exit=Logout;
        await AppBuilder.Configure<App>().WithInterFont().StartBrowserAppAsync("out");
    }
}
