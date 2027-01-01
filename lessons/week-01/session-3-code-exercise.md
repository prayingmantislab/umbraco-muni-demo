# מפגש 3: מפת ה־Seeder ותרגיל קוד — שדה חדש בעמוד שירות

> 🍅 **להדליק עכשיו שעון פומודורו.** 25 דקות, טלפון בצד. זה המפגש הכי קשה בשבוע, ולכן הכי חשוב לא לברוח ממנו.

**מה תדע בסוף המפגש:** לקרוא את `MuniSiteSeeder.cs` ולהצביע על המקום שבו נוצר כל Document Type, ‏Element Type ו־Template, ולהוסיף בעצמך שדה לעמוד שירות באתר שכבר יש בו תוכן.

| 🍅 | תחנה |
|---|---|
| 1 | מפת ה־Seeder, חלק א': למלא את הטבלה |
| 2 | מפת ה־Seeder, חלק ב': ארבע שאלות על הקוד |
| 3 | לקרוא את הפתרון של תרגיל 3 ("מסמכים נדרשים") |
| 4 | לכתוב בעצמך: שדה "טלפון המחלקה" בקוד |
| 5 | להציג את השדה ב־Template, ולבדוק |
| 6 | שאלות הבדיקה של מפגש 3 |

---

## 🍅 1: מפת ה־Seeder, חלק א'

פתח את `MuniDemo/Seeding/MuniSiteSeeder.cs` בעורך עם מספרי שורות. **אל תפתח את answers.md.**

העתק את הטבלה ל־`my-notes.md` ומלא אותה:

| מה נוצר | סוג (Document Type / Element Type / Data Type / Template / תוכן) | מספר שורה | איך זיהית? |
|---|---|---|---|
| `heroBlock` | | | |
| `alertBlock` | | | |
| `quickLinkBlock` | | | |
| "דף בית - בלוקים" | | | |
| `muniLayout` | | | |
| `servicePage` (הסוג) | | | |
| `servicesPage` (הסוג) | | | |
| `homePage` (הסוג) | | | |
| "עיריית גבעת הדמו" | | | |
| "הנחה בארנונה" | | | |
| השדה `requiredDocuments` | | | |

**רמזים, רק אם נתקעת יותר מ־10 דקות:**
- חפש את המילה `isElement`. מה ההבדל בין `true` ל־`false`?
- חפש את `CreateTemplate` ואת `_content.Create`.

---

## 🍅 2: מפת ה־Seeder, חלק ב'

ענה ב־`my-notes.md`, משפט או שניים לכל שאלה:

1. הפונקציה `CreateType` יוצרת גם Document Types וגם Element Types. **מה הדבר היחיד** שמבדיל ביניהם בקריאה לפונקציה?
2. התבניות נוצרות (שורות 113 עד 116) **לפני** סוגי הדפים (שורה 119 והלאה). למה? רמז: מה עושה `AttachTemplate`?
3. הפונקציה `CreateTemplate` רושמת תבנית ב־Umbraco. **איפה נמצא הקוד של התבנית עצמה**, ה־HTML?
4. `SeedSiteAsync` רץ רק כשאין עדיין `homePage`. אז איך אתר שכבר רץ לפני חודש קיבל את השדה `requiredDocuments`? רמז: קרא את `HandleAsync` בשורות 49 עד 62.

---

## 🍅 3: לקרוא את הפתרון של תרגיל 3

תרגיל 3 ב־README ("להוסיף ל־`servicePage` שדה מסמכים נדרשים") **כבר פתור בריפו**. יש עליו שיעור מלא: [docs/lesson-01-required-documents.md](../../docs/lesson-01-required-documents.md).

קרא בשיעור הזה רק את **חלק ב'** (ארבעת הצעדים), עם הקוד פתוח לידך. תוך כדי, סמן ב־`my-notes.md` תשובה לשלוש שאלות:
1. מה זה "אידמפוטנטי", במילים שלך?
2. למה הקוד מפרסם רק עמוד **שכבר היה מפורסם**?
3. ב־View, למה צריך `?? ""` אחרי `Model.Value<string>("requiredDocuments")`?

עכשיו אתה כותב בעצמך שדרוג דומה.

---

## 🍅 4: לכתוב בעצמך — שדה "טלפון המחלקה"

**הבקשה של מנהלת המוצר:** "בכל עמוד שירות צריך טלפון של המחלקה שמטפלת בו. העורכים ימלאו את המספר בעצמם."

**שאלה לפני הקוד** (ב־`my-notes.md`): זה שינוי ב־Document Type, ב־Template, בתוכן, או בכמה מהם? מי עושה כל חלק?

### צעד 1: להוסיף שדרוג חדש ב־Seeder
ב־`MuniSiteSeeder.cs`, מתחת לפונקציה `AddRequiredDocumentsAsync`, הוסף את השלד הזה והשלם את ה־TODO:

```csharp
/// <summary>
/// שדרוג 3: שדה "טלפון המחלקה" בעמוד שירות. העורכים ממלאים אותו ב-Backoffice.
/// </summary>
private async Task AddDepartmentPhoneAsync()
{
    const string alias = "departmentPhone";
    var service = _contentTypes.Get("servicePage");

    // TODO 1: לצאת מהפונקציה אם אין servicePage, או שהשדה כבר קיים.
    //         (העתק את הרעיון מ-AddRequiredDocumentsAsync)

    _logger.LogWarning("Adding {Alias} to servicePage", alias);

    // TODO 2: להביא את ה-Data Type של Textstring (שדה טקסט בשורה אחת).
    //         רמז: ב-SeedSiteAsync יש שורה שעושה בדיוק את זה.

    // TODO 3: להוסיף PropertyType עם השם "טלפון המחלקה" לקבוצה "content" ("תוכן").

    // TODO 4: לשמור עם _contentTypes.UpdateAsync ולזרוק חריגה אם result.Success הוא false.
}
```

הפעם **לא** ממלאים ערכים לדוגמה. את המספרים יקליד עורך תוכן, כלומר אתה, ב־Backoffice.

### צעד 2: להפעיל את השדרוג
ב־`HandleAsync`, הוסף קריאה ל־`AddDepartmentPhoneAsync()` אחרי שני השדרוגים הקיימים.

**שאלה:** למה אחרי, ולא לפני `SeedSiteAsync`?

---

## 🍅 5: להציג ב־Template ולבדוק

### צעד 3: ה־View
ב־`MuniDemo/Views/servicePage.cshtml`:
1. בבלוק ה־`@{ ... }` שבראש הקובץ, קרא את הערך למשתנה `phone`.
2. בתוך ה־`<dl>`, אחרי שורת ההזדהות, הצג `<dt>טלפון המחלקה</dt>` ו־`<dd>` עם המספר, **רק אם יש ערך**. אם תרצה, הפוך את המספר לקישור `tel:`.

### צעד 4: להריץ ולבדוק
עצור את השרת (Ctrl+C) והרץ שוב `dotnet run ...`. שינוי ב־Seeder דורש הרצה מחדש; שינוי ב־View לא.

- [ ] בלוג מופיעה פעם אחת השורה `Adding departmentPhone to servicePage`
- [ ] ב־Backoffice, בעמוד "תו חניה לתושב", השדה "טלפון המחלקה" מופיע, ריק
- [ ] מלא מספר (למשל `08-1234567`), **Save and publish**, והמספר מופיע באתר
- [ ] ב"דיווח על מפגע", שלא מילאת, אין שורת טלפון ריקה
- [ ] ה־API מחזיר את השדה: https://localhost:5443/umbraco/delivery/api/v2/content?filter=contentType:servicePage
- [ ] עצור והרץ שוב: השורה `Adding departmentPhone` **לא** מופיעה. זו ההוכחה שהשדרוג אידמפוטנטי

נכשל? קרא את השגיאה בלוג, בדוק מול `AddRequiredDocumentsAsync`, ורק אם נתקעת יותר מ־20 דקות, הצץ בפתרון ב־[answers.md](answers.md#מפגש-3).

---

## 🍅 6: שאלות בדיקה
ענה על שאלות מפגש 3 ב־[check-questions.md](check-questions.md).

## סוף המפגש
```bash
git add -A
git commit -m "week 1, session 3: departmentPhone field"
```
