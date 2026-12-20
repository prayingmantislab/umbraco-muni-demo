using System.Text.Json;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace MuniDemo.Seeding;

/// <summary>
/// בונה בקוד אתר דמו של רשות מקומית: סוגי מסמכים (Document Types), רשימת בלוקים (Block List),
/// תבניות Razor ותוכן לדוגמה. בפרויקט אמיתי עושים את רוב זה ב-Backoffice ומסנכרנים בין סביבות
/// (למשל עם uSync); כאן זה בקוד כדי שאפשר יהיה לקרוא ולהבין כל שלב.
/// רץ פעם אחת: אם סוג המסמך homePage כבר קיים, לא עושה כלום.
/// </summary>
public class MuniSiteSeeder : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private static readonly Guid User = Constants.Security.SuperUserKey;

    private readonly IRuntimeState _runtime;
    private readonly IContentTypeService _contentTypes;
    private readonly IDataTypeService _dataTypes;
    private readonly ITemplateService _templates;
    private readonly IContentService _content;
    private readonly IShortStringHelper _strings;
    private readonly PropertyEditorCollection _editors;
    private readonly IConfigurationEditorJsonSerializer _configSerializer;
    private readonly ILogger<MuniSiteSeeder> _logger;

    public MuniSiteSeeder(IRuntimeState runtime, IContentTypeService contentTypes, IDataTypeService dataTypes,
        ITemplateService templates, IContentService content, IShortStringHelper strings,
        PropertyEditorCollection editors, IConfigurationEditorJsonSerializer configSerializer,
        ILogger<MuniSiteSeeder> logger)
    {
        _runtime = runtime;
        _contentTypes = contentTypes;
        _dataTypes = dataTypes;
        _templates = templates;
        _content = content;
        _strings = strings;
        _editors = editors;
        _configSerializer = configSerializer;
        _logger = logger;
    }

    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken ct)
    {
        if (_runtime.Level != RuntimeLevel.Run)
            return;

        // בנייה ראשונית: רק כשהמסד ריק.
        if (_contentTypes.Get("homePage") is null)
            await SeedSiteAsync();

        // שדרוגים: רצים בכל עלייה, וכל אחד בודק בעצמו אם כבר בוצע.
        // ככה אתר קיים (עם תוכן שעורכים כבר שינו) מקבל את השינוי בלי למחוק את המסד.
        await AddRequiredDocumentsAsync();
        ReplacePlaceholderFormUrl();
    }

    // טופס דמו סטטי שנמצא ב-wwwroot/forms/demo.html, כדי שכפתור "הגשת בקשה" לא יוביל ל-404.
    private const string DemoFormUrl = "/forms/demo.html";

    /// <summary>
    /// שדרוג 2: גרסה קודמת של ה-Seeder שמה בכל עמוד שירות כתובת example.com שמחזירה 404.
    /// מחליפים רק את הערך הזה בדיוק, כך שכתובת שעורך הזין נשארת כמו שהיא.
    /// </summary>
    private void ReplacePlaceholderFormUrl()
    {
        const string oldUrl = "https://example.com/forms/demo";
        var service = _contentTypes.Get("servicePage");
        if (service is null)
            return;

        foreach (var page in _content.GetPagedOfType(service.Id, 0, 500, out _, filter: null!))
        {
            if (page.GetValue<string>("formUrl") != oldUrl)
                continue;

            page.SetValue("formUrl", DemoFormUrl);
            if (page.Published)
                Publish(page);
            else
                _content.Save(page);
        }
    }

    private async Task SeedSiteAsync()
    {
        _logger.LogWarning("Seeding municipality demo site");

        // ---------- 1. סוגי נתונים (Data Types) מובנים ----------
        var textstring = await DataType(Constants.DataTypes.Guids.TextstringGuid);
        var textarea = await DataType(Constants.DataTypes.Guids.TextareaGuid);
        var numeric = await DataType(Constants.DataTypes.Guids.NumericGuid);
        var checkbox = await DataType(Constants.DataTypes.Guids.CheckboxGuid);

        // ---------- 2. Element Types: ה"קוביות" שהעורך ברשות מרכיב בדף ----------
        var hero = await CreateType("heroBlock", "באנר ראשי", "icon-picture", isElement: true,
            ("title", "כותרת", textstring), ("text", "טקסט", textarea));
        var alert = await CreateType("alertBlock", "הודעה דחופה", "icon-alert", isElement: true,
            ("message", "הודעה", textarea));
        var link = await CreateType("quickLinkBlock", "קישור מהיר", "icon-link", isElement: true,
            ("label", "טקסט הקישור", textstring), ("url", "כתובת", textstring));

        // ---------- 3. Block List: זה החלק שהכי דומה ל-Wix ----------
        var blocks = await CreateBlockList("דף בית - בלוקים", hero, alert, link);
        // ---------- 4. תבניות Razor ----------
        // תבנית האב (Layout) חייבת להירשם ראשונה, כי שאר התבניות יורשות ממנה.
        await CreateTemplate("תבנית בסיס", "muniLayout");
        var homeTpl = await CreateTemplate("עמוד בית", "homePage");
        var servicesTpl = await CreateTemplate("רשימת שירותים", "servicesPage");
        var serviceTpl = await CreateTemplate("עמוד שירות", "servicePage");

        // ---------- 5. סוגי דפים (Document Types) ----------
        var service = await CreateType("servicePage", "עמוד שירות", "icon-document", isElement: false,
            ("description", "תיאור השירות", textarea),
            ("slaDays", "זמן טיפול (ימים)", numeric),
            ("requiresLogin", "דורש הזדהות", checkbox),
            ("formUrl", "קישור לטופס", textstring));
        await AttachTemplate(service, serviceTpl);

        var services = await CreateType("servicesPage", "רשימת שירותים", "icon-list", isElement: false,
            ("intro", "פתיח", textarea));
        services.AllowedContentTypes = [new ContentTypeSort(service.Key, 0, service.Alias)];
        await AttachTemplate(services, servicesTpl);

        var home = await CreateType("homePage", "עמוד בית של רשות", "icon-home", isElement: false,
            ("municipalityName", "שם הרשות", textstring),
            ("content", "תוכן העמוד", blocks));
        home.AllowedAsRoot = true;
        home.AllowedContentTypes = [new ContentTypeSort(services.Key, 0, services.Alias)];
        await AttachTemplate(home, homeTpl);

        // ---------- 6. תוכן לדוגמה ----------
        var homeNode = _content.Create("עיריית גבעת הדמו", Constants.System.Root, "homePage");
        homeNode.SetValue("municipalityName", "עיריית גבעת הדמו");
        homeNode.SetValue("content", BlockListValue(
            (alert, new() { ["message"] = "בשל עבודות תשתית, רחוב הרצל ייסגר לתנועה ביום ראשון 07:00-15:00." }),
            (hero, new() { ["title"] = "ברוכים הבאים לאתר העירייה", ["text"] = "כל השירותים העירוניים במקום אחד, 24/7." }),
            (link, new() { ["label"] = "תשלום ארנונה", ["url"] = "/שירותים/הנחה-בארנונה/" }),
            (link, new() { ["label"] = "הבקשות שלי", ["url"] = "#" })));
        Publish(homeNode);

        var servicesNode = _content.Create("שירותים", homeNode, "servicesPage");
        servicesNode.SetValue("intro", "בחרו שירות כדי לקרוא פרטים ולהגיש בקשה מקוונת.");
        Publish(servicesNode);

        AddService(servicesNode, "הנחה בארנונה", "בקשה להנחה בארנונה לפי מבחן הכנסה, נכות, גיל או מצב משפחתי.", 30, true);
        AddService(servicesNode, "תו חניה לתושב", "תו חניה לרכב הרשום בכתובת מגורים בעיר.", 14, true);
        AddService(servicesNode, "דיווח על מפגע", "בור בכביש, תאורה תקולה או פסולת. אין צורך בהזדהות.", 3, false);

        _logger.LogWarning("Municipality demo site seeded");
    }

    /// <summary>
    /// שדרוג 1: שדה "מסמכים נדרשים" בעמוד שירות.
    /// Textarea רגיל, מסמך אחד בכל שורה; ה-View מפצל לשורות ומציג רשימה.
    /// </summary>
    private async Task AddRequiredDocumentsAsync()
    {
        const string alias = "requiredDocuments";
        var service = _contentTypes.Get("servicePage");
        if (service is null || service.PropertyTypeExists(alias))
            return; // אין עמוד שירות, או שהשדרוג כבר רץ

        _logger.LogWarning("Adding {Alias} to servicePage", alias);

        // שינוי הסכמה: הוספת Property Type לקבוצה "content" הקיימת (אותה קבוצה שבה נמצאים שאר השדות).
        var textarea = await DataType(Constants.DataTypes.Guids.TextareaGuid);
        service.AddPropertyType(new PropertyType(_strings, textarea, alias) { Name = "מסמכים נדרשים" }, "content", "תוכן");
        var result = await _contentTypes.UpdateAsync(service, User);
        if (!result.Success)
            throw new InvalidOperationException($"Updating servicePage failed: {result.Result}");

        // מילוי ערכים לדוגמה. דורסים רק שדה ריק, ומפרסמים רק עמוד שכבר היה מפורסם,
        // כדי לא לפרסם בטעות טיוטה שעורך עובד עליה.
        var samples = new Dictionary<string, string>
        {
            ["הנחה בארנונה"] = "תעודת זהות כולל ספח\nאישורי הכנסה של 3 החודשים האחרונים\nאישור זכאות (נכות, גיל או מצב משפחתי)",
            ["תו חניה לתושב"] = "תעודת זהות עם כתובת בעיר\nרישיון רכב על שם התושב או בן/בת הזוג",
        };
        var pages = _content.GetPagedOfType(service.Id, 0, 500, out _, filter: null!);
        foreach (var page in pages)
        {
            if (page.Name is null || !samples.TryGetValue(page.Name, out var docs)
                || !string.IsNullOrWhiteSpace(page.GetValue<string>(alias)))
                continue;

            page.SetValue(alias, docs);
            if (page.Published)
                Publish(page);
            else
                _content.Save(page);
        }
    }

    private void AddService(IContent parent, string name, string description, int slaDays, bool requiresLogin)
    {
        var node = _content.Create(name, parent, "servicePage");
        node.SetValue("description", description);
        node.SetValue("slaDays", slaDays);
        node.SetValue("requiresLogin", requiresLogin);
        node.SetValue("formUrl", DemoFormUrl);
        Publish(node);
    }

    private void Publish(IContent node)
    {
        _content.Save(node);
        var result = _content.Publish(node, ["*"]);
        if (!result.Success)
            throw new InvalidOperationException($"Publish failed for '{node.Name}': {result.Result}");
    }

    private async Task<IDataType> DataType(Guid key) =>
        await _dataTypes.GetAsync(key) ?? throw new InvalidOperationException($"Data type {key} not found");

    private async Task<IContentType> CreateType(string alias, string name, string icon, bool isElement,
        params (string Alias, string Name, IDataType DataType)[] properties)
    {
        var type = new ContentType(_strings, Constants.System.Root)
        {
            Alias = alias,
            Name = name,
            Icon = icon,
            IsElement = isElement,
        };
        foreach (var (propAlias, propName, dataType) in properties)
            type.AddPropertyType(new PropertyType(_strings, dataType, propAlias) { Name = propName }, "content", "תוכן");

        var result = await _contentTypes.CreateAsync(type, User);
        if (!result.Success)
            throw new InvalidOperationException($"Creating content type {alias} failed: {result.Result}");
        return type;
    }

    private async Task<IDataType> CreateBlockList(string name, params IContentType[] elementTypes)
    {
        var dataType = new DataType(_editors[Constants.PropertyEditors.Aliases.BlockList], _configSerializer)
        {
            Name = name,
            // ה-Backoffice החדש (Umbraco 14+) צריך לדעת איזה רכיב UI מציג את העורך.
            EditorUiAlias = "Umb.PropertyEditorUi.BlockList",
            DatabaseType = ValueStorageType.Ntext,
            ConfigurationData = new Dictionary<string, object>
            {
                ["blocks"] = elementTypes.Select(t => new Dictionary<string, object>
                {
                    ["contentElementTypeKey"] = t.Key,
                    ["label"] = t.Name ?? t.Alias,
                }).ToArray(),
            },
        };
        var result = await _dataTypes.CreateAsync(dataType, User);
        if (!result.Success)
            throw new InvalidOperationException($"Creating block list failed: {result.Status}");
        return dataType;
    }

    private async Task<ITemplate> CreateTemplate(string name, string alias)
    {
        // תוכן התבנית עצמו נמצא ב-Views/{alias}.cshtml שבפרויקט. כאן רק רושמים אותה ב-Umbraco.
        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Views", $"{alias}.cshtml");
        var body = System.IO.File.Exists(path) ? await System.IO.File.ReadAllTextAsync(path) : null;
        var result = await _templates.CreateAsync(name, alias, body, User);
        if (!result.Success)
            throw new InvalidOperationException($"Creating template {alias} failed: {result.Status}");
        return result.Result;
    }

    private async Task AttachTemplate(IContentType type, ITemplate template)
    {
        type.AllowedTemplates = [template];
        type.SetDefaultTemplate(template);
        var result = await _contentTypes.UpdateAsync(type, User);
        if (!result.Success)
            throw new InvalidOperationException($"Updating content type {type.Alias} failed: {result.Result}");
    }

    /// <summary>הפורמט של ערך Block List (Umbraco 15+): layout, contentData ו-expose.</summary>
    private static string BlockListValue(params (IContentType Type, Dictionary<string, object> Values)[] items)
    {
        var keyed = items.Select(i => (Key: Guid.NewGuid(), i.Type, i.Values)).ToArray();
        var value = new
        {
            layout = new Dictionary<string, object>
            {
                ["Umbraco.BlockList"] = keyed.Select(k => new { contentKey = k.Key }).ToArray(),
            },
            contentData = keyed.Select(k => new
            {
                key = k.Key,
                contentTypeKey = k.Type.Key,
                values = k.Values.Select(v => new { alias = v.Key, value = v.Value }).ToArray(),
            }).ToArray(),
            settingsData = Array.Empty<object>(),
            expose = keyed.Select(k => new { contentKey = k.Key, culture = (string?)null, segment = (string?)null }).ToArray(),
        };
        return JsonSerializer.Serialize(value);
    }
}

public class MuniSiteComposer : Umbraco.Cms.Core.Composing.IComposer
{
    public void Compose(Umbraco.Cms.Core.DependencyInjection.IUmbracoBuilder builder) =>
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, MuniSiteSeeder>();
}
