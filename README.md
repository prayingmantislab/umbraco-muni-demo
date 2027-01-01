# אתר דמו של רשות מקומית ב-Umbraco 17 (LTS)

אתר לתרגול לפני תחילת העבודה מול Muni Services. "עיריית גבעת הדמו" היא רשות פיקטיבית.

## הרצה
```bash
cd MuniDemo
dotnet dev-certs https --trust        # ה-Backoffice עובד רק ב-HTTPS
dotnet run --urls "https://localhost:5443;http://localhost:5080"
```
- האתר: https://localhost:5443
- ה-Backoffice: https://localhost:5443/umbraco (משתמש admin@example.com, סיסמה DemoPass1234!, לפיתוח בלבד)
- Content Delivery API: https://localhost:5443/umbraco/delivery/api/v2/content/item/%2F

בהרצה הראשונה Umbraco מתקין את עצמו על SQLite (`umbraco/Data`), והקוד ב-`Seeding/MuniSiteSeeder.cs` בונה את האתר.
כדי להתחיל מחדש: לעצור את השרת ולמחוק את `umbraco/Data`.

## מה נבנה ואיפה

| מושג ב-Umbraco | בפרויקט | קובץ |
|---|---|---|
| Document Type (סוג דף) | `homePage`, `servicesPage`, `servicePage` | `Seeding/MuniSiteSeeder.cs` |
| Element Type (בלוק) | `heroBlock`, `alertBlock`, `quickLinkBlock` | `Seeding/MuniSiteSeeder.cs` |
| Data Type: Block List | "דף בית - בלוקים": העורך ברשות מרכיב את דף הבית מקוביות | `Seeding/MuniSiteSeeder.cs` |
| Template / View (Razor) | תבנית בסיס ושלוש תבניות דף | `Views/*.cshtml` |
| Content Tree | עמוד בית ← שירותים ← 3 עמודי שירות | נוצר בקוד, נערך ב-Backoffice |
| Content Delivery API | אותו תוכן כ-JSON (Headless) | `Program.cs` (`AddDeliveryApi`) |

## תרגילים
1. ב-Backoffice: להוסיף לדף הבית בלוק "הודעה דחופה" חדש, לפרסם, ולראות אותו באתר.
2. ב-Backoffice: להוסיף עמוד שירות רביעי (למשל "רישוי עסקים") ולראות שהוא מופיע ברשימה בלי שינוי קוד.
3. בקוד: להוסיף ל-`servicePage` שדה "מסמכים נדרשים" ולהציג אותו ב-`Views/servicePage.cshtml`.
   **פתור כשיעור מלא:** [docs/lesson-01-required-documents.md](docs/lesson-01-required-documents.md)
4. בקוד: בלוק חדש "שאלות נפוצות" (שאלה + תשובה) ותצוגה שלו ב-`homePage.cshtml`.
5. API: לשלוף את כל עמודי השירות:
   `/umbraco/delivery/api/v2/content?filter=contentType:servicePage`

## מערכי שיעור
- [שבוע 1: יסודות Umbraco](lessons/week-01/README.md): ארבעה מפגשים מעשיים, שאלות בדיקה ומפתח תשובות.

## הערות
- בפרויקט אמיתי סוגי המסמכים נבנים בדרך כלל ב-Backoffice ומסונכרנים בין סביבות (למשל עם uSync), ולא בקוד כמו כאן.
- ריבוי רשויות (multi-site): אפשר עץ תוכן נפרד לכל רשות עם דומיין משלה (Culture and Hostnames), והרשאות עורכים לפי צומת.
