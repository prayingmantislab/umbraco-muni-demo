# שיעור 1: הוספת שדה לסוג דף קיים — "מסמכים נדרשים"

**משך:** כ-90 דקות · **רמה:** מכיר C# ו-ASP.NET בסיסי, ראה את האתר רץ פעם אחת · **מבוסס על:** תרגיל 3 ב-README

## מטרות השיעור
בסוף השיעור המשתתף יודע:
1. מה ההבדל בין **סכמה** (Document Type ו-Property Type) לבין **תוכן** (עמוד ב-Content Tree), ולמה שינוי בסכמה לא משנה תוכן קיים.
2. להוסיף שדה לסוג דף **באתר שכבר יש בו תוכן**, בלי למחוק את המסד.
3. לקרוא ערך של שדה ב-Razor ולהציג אותו בצורה בטוחה (ערך ריק, קידוד HTML).
4. לראות שה-Content Delivery API חושף את השדה החדש בלי שורת קוד נוספת.

## הבעיה שהשיעור פותר
עמוד שירות (`servicePage`) מציג תיאור, זמן טיפול והאם נדרשת הזדהות. תושב שנכנס ל"הנחה בארנונה" לא יודע אילו מסמכים להכין. רוצים שהעורך ברשות יוכל לרשום אותם, ושהם יוצגו כרשימה.

למה זה לא טריוויאלי בפרויקט הזה? ה-Seeder ב-[MuniSiteSeeder.cs](../MuniDemo/Seeding/MuniSiteSeeder.cs) רץ רק כשהמסד ריק. מי שכבר הריץ את האתר לא יקבל את השדה החדש אם רק נוסיף אותו לרשימת השדות של `servicePage`. זו בדיוק הבעיה שתפגשו בפרויקט אמיתי: יש סביבת Production עם תוכן שעורכים עבדו עליו, ואי אפשר "להתחיל מחדש".

---

## חלק א' — רקע (15 דק')

### סכמה מול תוכן
| | מה זה | איפה נשמר | מי משנה |
|---|---|---|---|
| Document Type `servicePage` | התבנית: אילו שדות יש לעמוד שירות | טבלאות `cmsContentType`, `cmsPropertyType` | מפתח (או מנהל ב-Backoffice) |
| Property Type `requiredDocuments` | שדה אחד: alias, שם, Data Type | `cmsPropertyType` | מפתח |
| Data Type `Textarea` | **איך** עורכים את השדה ואיך הוא נשמר | `umbracoDataType` | מפתח |
| עמוד "הנחה בארנונה" | מופע של `servicePage` עם ערכים | `umbracoContent`, `umbracoPropertyData` | עורך תוכן |

כשמוסיפים Property Type, כל העמודים הקיימים מקבלים את השדה **עם ערך ריק**. הקוד שמציג את השדה חייב להתמודד עם זה.

### בחירת Data Type
אפשרויות לשדה "רשימת מסמכים":
- **Textarea, מסמך בכל שורה** — מובנה בכל התקנה, פשוט לעורך, ה-View מפצל לשורות. **זה מה שנבחר.**
- **Repeatable Textstrings** (`Umbraco.MultipleTextstring`) — מחזיר `IEnumerable<string>`, נוח יותר, אבל צריך ליצור Data Type חדש.
- **Block List עם Element Type "מסמך"** — מתאים כשלכל מסמך יש כמה שדות (שם, קישור לטופס, חובה/רשות). עדיף להשאיר את זה לשיעור על בלוקים.

שאלה לדיון: מתי הייתם עוברים מ-Textarea ל-Block List? (תשובה: כשמסמך מפסיק להיות "שורת טקסט" ומקבל מאפיינים משלו.)

---

## חלק ב' — שינוי הקוד, צעד אחר צעד (40 דק')

### צעד 1: לפצל את ה-Seeder ל"בנייה" ו"שדרוגים"
לפני השינוי, `HandleAsync` יצא מיד אם `homePage` קיים. אחרי השינוי ([MuniSiteSeeder.cs:49-61](../MuniDemo/Seeding/MuniSiteSeeder.cs#L49-L61)):

```csharp
public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken ct)
{
    if (_runtime.Level != RuntimeLevel.Run)
        return;

    // בנייה ראשונית: רק כשהמסד ריק.
    if (_contentTypes.Get("homePage") is null)
        await SeedSiteAsync();

    // שדרוגים: רצים בכל עלייה, וכל אחד בודק בעצמו אם כבר בוצע.
    await AddRequiredDocumentsAsync();
}
```

הסבר:
- `UmbracoApplicationStartedNotification` — אירוע ש-Umbraco שולח כשהאפליקציה עלתה. נרשמים אליו ב-`MuniSiteComposer` בתחתית הקובץ. Composer הוא נקודת ההרחבה של Umbraco ל-DI, ו-Umbraco מוצא אותו לבד (`AddComposers()` ב-[Program.cs](../MuniDemo/Program.cs)).
- `RuntimeLevel.Run` — בזמן ההתקנה הראשונה או בזמן שדרוג גרסת Umbraco המסד עוד לא מוכן. לא נוגעים בו.
- **נקודה מרכזית:** אתר חדש עובר באותו מסלול כמו אתר קיים. `SeedSiteAsync` בונה את `servicePage` בלי השדה, ומיד אחריו `AddRequiredDocumentsAsync` מוסיף אותו. כך יש מסלול קוד אחד לבדוק, לא שניים.

### צעד 2: השדרוג עצמו — אידמפוטנטי
[MuniSiteSeeder.cs:136-170](../MuniDemo/Seeding/MuniSiteSeeder.cs#L136-L170)

```csharp
var service = _contentTypes.Get("servicePage");
if (service is null || service.PropertyTypeExists(alias))
    return; // אין עמוד שירות, או שהשדרוג כבר רץ
```
**אידמפוטנטי** = אפשר להריץ אותו פעם, פעמיים או מאה פעמים, והתוצאה זהה. הבדיקה כאן היא על **המצב בפועל** (האם השדה קיים), לא על דגל "כבר רצתי". אם מישהו הוסיף את השדה ידנית ב-Backoffice, הקוד לא ינסה להוסיף אותו שוב.

```csharp
var textarea = await DataType(Constants.DataTypes.Guids.TextareaGuid);
service.AddPropertyType(new PropertyType(_strings, textarea, alias) { Name = "מסמכים נדרשים" }, "content", "תוכן");
var result = await _contentTypes.UpdateAsync(service, User);
```
- `TextareaGuid` — מפתח קבוע של Data Type מובנה. אותו GUID בכל התקנת Umbraco, ולכן בטוח להשתמש בו.
- `"content", "תוכן"` — alias ושם של **קבוצת השדות** (Group, הטאב/הכותרת ב-Backoffice). אותו alias כמו בשאר השדות, אז השדה נכנס לקבוצה הקיימת ולא יוצר קבוצה חדשה.
- `_strings` (`IShortStringHelper`) — Umbraco משתמש בו לנרמל aliases.
- `UpdateAsync` מחזיר `Attempt` ולא זורק חריגה. חייבים לבדוק `result.Success`, אחרת כישלון עובר בשקט.

```csharp
var pages = _content.GetPagedOfType(service.Id, 0, 500, out _, filter: null!);
foreach (var page in pages)
{
    if (page.Name is null || !samples.TryGetValue(page.Name, out var docs)
        || !string.IsNullOrWhiteSpace(page.GetValue<string>(alias)))
        continue;

    page.SetValue(alias, docs);
    if (page.Published) Publish(page);
    else _content.Save(page);
}
```
- `IContentService` עובד מול **המסד** (גם טיוטות). זה שונה מ-`Model` ב-Razor, שקורא מה-**cache של התוכן המפורסם**. כלל אצבע: כותבים דרך `IContentService`, קוראים לתצוגה דרך `IPublishedContent`.
- שלוש הגנות על תוכן של עורכים:
  1. ממלאים רק עמודים שיש להם ערך לדוגמה (לפי שם).
  2. לא דורסים ערך קיים.
  3. מפרסמים רק עמוד **שכבר היה מפורסם**. עמוד שהוא טיוטה רק נשמר, כדי לא לחשוף לציבור משהו שעורך עוד עובד עליו.
- `Save` בלי `Publish` = הערך נשמר, אבל האתר לא רואה אותו. זו טעות נפוצה ("שמרתי ולא רואה כלום").

### צעד 3: התצוגה ב-Razor
[servicePage.cshtml](../MuniDemo/Views/servicePage.cshtml)

```cshtml
var requiredDocs = (Model.Value<string>("requiredDocuments") ?? "")
    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
...
@if (requiredDocs.Length > 0)
{
    <h2>מסמכים נדרשים</h2>
    <ul>
        @foreach (var doc in requiredDocs) { <li>@doc</li> }
    </ul>
}
```
- `Model.Value<string>("...")` — קורא ערך מפורסם לפי alias. מחזיר `null` כשהשדה ריק, ולכן `?? ""`.
- `TrimEntries` מנקה גם `\r`: עורך שמדביק טקסט מ-Word או מ-Windows שולח `\r\n`.
- `@if (Length > 0)` — ב"דיווח על מפגע" אין מסמכים, ולכן אין כותרת ריקה.
- `@doc` מקודד HTML אוטומטית. אם עורך כותב `<script>`, הוא יוצג כטקסט. **לא** להשתמש ב-`@Html.Raw` על טקסט חופשי של עורכים. (בקוד המקור של הדף תראו את העברית כ-`&#x5D4;...` — זה הקידוד, והדפדפן מציג עברית רגילה.)
- אין צורך לקמפל מחדש בשביל שינוי ב-View. `RazorCompileOnBuild=false` ב-csproj, ו-Views נטענים מהדיסק.

### צעד 4: ה-API — בלי קוד
```
/umbraco/delivery/api/v2/content?filter=contentType:servicePage
```
התוצאה (מקוצרת):
```json
"properties": {
  "description": "...", "slaDays": 30, "requiresLogin": true,
  "requiredDocuments": "תעודת זהות כולל ספח\nאישורי הכנסה של 3 החודשים האחרונים\n..."
}
```
ה-API חושף כל Property Type אוטומטית. שימו לב: ב-API הערך הוא מחרוזת עם `\n`, והפיצול לרשימה הוא אחריות הצרכן (אפליקציה, Next.js). זה טיעון לטובת Repeatable Textstrings, שמחזיר מערך JSON.

---

## חלק ג' — הרצה ובדיקה (15 דק')
```bash
cd MuniDemo
dotnet build
dotnet run --urls "https://localhost:5443;http://localhost:5080"
```
מה לבדוק:
1. בלוג מופיע פעם אחת `Adding requiredDocuments to servicePage`.
2. ב-`/שירותים/הנחה-בארנונה/` מופיעה רשימה של 3 מסמכים, וב-`/שירותים/דיווח-על-מפגע/` אין כותרת "מסמכים נדרשים".
3. ב-Backoffice, בעמוד שירות, השדה "מסמכים נדרשים" מופיע בקבוצה "תוכן".
4. ה-API מחזיר את השדה (כתובת למעלה).
5. **הפעלה שנייה:** עוצרים ומריצים שוב. הודעת ה-`Adding` לא מופיעה. זו ההוכחה לאידמפוטנטיות.

> אם ה-API מחזיר `"total":0` מיד אחרי מחיקת `umbraco/Data/TEMP`: ה-API קורא מאינדקס Examine שנבנה מחדש ברקע. מחכים כמה שניות.

---

## חלק ד' — תרגול עצמאי (15 דק')
1. **ב-Backoffice:** מוסיפים ל"דיווח על מפגע" מסמך ("תמונה של המפגע"), מפרסמים, ובודקים שהרשימה מופיעה.
2. **בקוד:** מוסיפים לסוף `AddRequiredDocumentsAsync` ערך לדוגמה גם ל"דיווח על מפגע" ומריצים שוב. **למה הוא לא מופיע?** (תשובה: השדרוג יוצא כבר בבדיקה הראשונה, כי השדה קיים. אידמפוטנטיות לפי מצב הסכמה פירושה ששינוי ב"נתוני ההתחלה" דורש שדרוג **חדש**. בדיוק כמו מיגרציות של EF.)
3. **אתגר:** כותבים שדרוג שני, `AddSlaNoteAsync`, שמוסיף שדה "הערה לזמן טיפול" (Textstring), ומציגים אותו ליד "עד X ימים" רק כשיש ערך.

## שאלות לבדיקת הבנה
1. מה יקרה לעמוד שירות חמישי שעורך יצר **אחרי** השדרוג? (יש לו את השדה, ריק. ה-View מסתיר את הקטע.)
2. למה אסור לקרוא ל-`Publish` על כל עמוד בלולאה בלי לבדוק `page.Published`?
3. מה ההבדל בין `IContentService.GetValue` לבין `Model.Value` ב-Razor?
4. בפרויקט אמיתי עם uSync, איך השדה הזה היה מגיע מסביבת פיתוח ל-Production? (מוסיפים ב-Backoffice, uSync כותב קובץ ‎`.config`‎, הקובץ נכנס ל-git, ובפריסה uSync מייבא אותו. ערכי תוכן לא עוברים כך, רק סכמה.)

## למה בקוד ולא ב-Backoffice?
בפרויקט הזה הכל בקוד כדי שאפשר יהיה לקרוא כל שלב. בעבודה מול Muni Services הסכמה כנראה תנוהל ב-Backoffice ותסונכרן עם uSync, או דרך Package Migrations (`PackageMigrationPlan`) כשמדובר בחבילה שמותקנת אצל כמה רשויות. העיקרון שנלמד כאן זהה בכל הדרכים: **שינוי סכמה באתר חי חייב להיות אידמפוטנטי ולא לגעת בתוכן של עורכים.**
