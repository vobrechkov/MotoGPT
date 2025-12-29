using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;

namespace MotoGPT.Vehicles.Mcp;

public sealed class WidgetResourceProvider
{
    public const string WidgetTemplateUri = "ui://widget/motogpt-vehicle-browser.html";
    private readonly string _widgetHtml;

    private WidgetResourceProvider(string widgetHtml)
    {
        _widgetHtml = widgetHtml;
    }

    public static WidgetResourceProvider FromEnvironment(string contentRoot)
    {
        var assetsDir = Environment.GetEnvironmentVariable("UI_ASSETS_DIR")
                         ?? Path.Combine(contentRoot, "..", "MotoGPT.UI.OpenAI", "assets");

        var widgetHtml = LoadWidgetHtml(assetsDir);
        return new WidgetResourceProvider(widgetHtml);
    }

    public Resource Descriptor => new()
    {
        Uri = WidgetTemplateUri,
        Name = "MotoGPT vehicle finder",
        Description = "MotoGPT vehicle finder UI widget",
        MimeType = "text/html+skybridge",
        Meta = Meta
    };

    public ResourceTemplate Template => new()
    {
        UriTemplate = WidgetTemplateUri,
        Name = "MotoGPT vehicle finder",
        Description = "MotoGPT vehicle finder UI widget",
        MimeType = "text/html+skybridge",
        Meta = Meta
    };

    public ResourceContents Content => new TextResourceContents
    {
        Uri = WidgetTemplateUri,
        MimeType = "text/html+skybridge",
        Text = _widgetHtml,
        Meta = Meta
    };

    public JsonObject Meta => new()
    {
        ["openai/outputTemplate"] = WidgetTemplateUri,
        ["openai/toolInvocation/invoking"] = "Loading MotoGPT UI",
        ["openai/toolInvocation/invoked"] = "MotoGPT UI ready",
        ["openai/widgetAccessible"] = true,
        ["openai/widgetCSP"] = new JsonObject
        {
            ["connect_domains"] = new JsonArray(),
            ["resource_domains"] = new JsonArray(),
            ["redirect_domains"] = new JsonArray { "developers.openai.com" }
        }
    };

    private static string LoadWidgetHtml(string assetsDir)
    {
        if (!Directory.Exists(assetsDir))
        {
            throw new FileNotFoundException($"Widget assets directory not found: {assetsDir}");
        }

        var candidates = Directory
            .EnumerateFiles(assetsDir, "vehicle-widget*.html", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path.Equals(Path.Combine(assetsDir, "vehicle-widget.html"), StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ToList();

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }
        }

        throw new FileNotFoundException($"Widget HTML not found under {assetsDir}. Run `npm run build` in MotoGPT.UI.OpenAI first.");
    }
}
