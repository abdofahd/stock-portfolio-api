# Stock-Management-App

ASP.NET Core Web API (.NET 10) لإدارة الأسهم والتعليقات عليها، مع Identity و JWT.
اسم المشروع والـ namespace: `WebApplication1`.

## التقنيات
- EF Core 10 + SQL Server (داتابيز `finshark`، Windows Auth)
- ASP.NET Identity + JWT Bearer
- Swagger (في Development بس)، و Newtonsoft.Json (تجاهل ReferenceLoop)

## الهيكل
- `README.md`: شرح المشروع وطريقة التشغيل (بالإنجليزي)
- `Controllers/`: Account, Stock, Comment, Portfolio
- `Repository/` + `Interfaces/`: الوصول للبيانات
- `Extensions/ClaimsExtensions.cs`: `User.GetUsername()` من الـ token
- `Services/TokenService.cs`: إنشاء الـ JWT
- `Services/IdempotencyService.cs`: حجز وحفظ مفاتيح الـ idempotency (بيستخدم `AppDBContext` مباشرة، استثناء من الـ Repository)
- `Middleware/`: `IdempotencyMiddleware` و `[Idempotent]`
- `Filters/`: إظهار header الـ `Idempotency-Key` في Swagger
- `DTOs/` + `Mappers/`: التحويل بين الـ entities والـ API (extension methods)
- `Data/AppDBContext.cs`: `Stocks`, `Comments`, `Portfolios`، و seed للأدوار `Admin` و `User`
- علاقة many-to-many بين `AppUser` و `Stock` عن طريق `Portfolio` (composite key: `AppUserId` + `StockId`)
- `Models/`: Stock, Comment, AppUser, Portfolio
- `Helpers/QueryObject.cs`: فلترة وترتيب و pagination

## الـ Endpoints
| Route | Methods | Auth |
|---|---|---|
| `api/account/register`, `api/account/login` | POST | لا |
| `api/stock` | GET (Symbol, CompanyName, SortBy=Symbol, isDescending, PageNumber, PageSize), POST | نعم |
| `api/stock/{id}` | GET, PUT, PATCH, DELETE | نعم |
| `api/comment` | GET | نعم |
| `api/comment/{id}` | GET, PUT, DELETE | نعم |
| `api/comment/{stockId}` | POST | نعم |
| `api/portfolio` | GET (أسهم الـ user الحالي) | نعم |
| `api/portfolio/{stockId}` | POST, DELETE | نعم |

## Idempotency
- الـ header `Idempotency-Key` اختياري (من 1 لـ 100 حرف) على `POST api/stock` و `POST api/comment/{stockId}` بس.
- الـ primary key (`UserName` + `Key`) هو اللي بيحدد مين يحجز المفتاح، والحجز والحفظ في transaction واحدة.
- نفس المفتاح ونفس الـ request بيرجع الرد المحفوظ، و request مختلف بيرجع 422.
- الردود غير 2xx مش بتتحفظ. المفتاح صالح 24 ساعة، ومفيش مسح دوري للصفوف القديمة.
- migration `AddIdempotency` متطبق على الداتابيس. اتجرب: الإعادة، والطلبات المتزامنة، و 422، وفك المفتاح بعد الفشل. انتهاء الـ 24 ساعة ما اتجربش.

## Rate limiting والـ proxy
- `POST api/account/login` ليه حد 5 محاولات في الدقيقة لكل IP، وبعدها بيرجع 429 (من غير body).
- العدادات في الـ memory: بتتصفر مع الـ restart ومش مشتركة بين أكتر من server.
- Forwarded Headers (`X-Forwarded-For` و `X-Forwarded-Proto`) بتتقبل بس من proxy على نفس الجهاز (localhost).

## طريقة الكود المتبعة
Controller ثم Repository (interface متسجل Scoped في `Program.cs`) ثم DbContext.

## ملاحظات محتاجة مراجعة
- `DELETE api/stock/{id}` بيرجع 500 لو السهم عليه تعليقات (foreign key `FK_Comments_Stocks_StockId`).
- إضافة نفس السهم للـ portfolio بطلبات متزامنة ممكن ترجع 500 (الداتابيس بيمنع التكرار).
- migration `AddPortfolio` متطبق على الداتابيس (جدول `Portfolios` موجود).
- `PortfolioController` بيجيب الـ user من claim الـ username (الـ token مفيهوش user id). اتجرب: العرض والإضافة والمسح شغالين.
- الـ paging: `PageNumber` من 1 لـ 1000000 و `PageSize` من 1 لـ 100، وغير كده بيرجع 400.
- `JWT:SigningKey` فاضي في `appsettings.json`. غالبًا القيمة في User Secrets (محتاج تأكيد).
- الـ token مفيهوش role claims، فـ `[Authorize(Roles = ...)]` مش هيشتغل.
- أي user مسجل يقدر يضيف ويعدل ويمسح الأسهم والتعليقات.
- `Register` لو حصل exception بيسجله بـ `ILogger` ويرجع 500 برسالة عامة من غير تفاصيل.
- `PATCH api/stock/{id}` بيعدل بس القيم المبعوتة من `Symbol` و `CompanyName` و `Purchase` (null يعني ما تتغيرش).

## قواعد الشغل
- ما تعدلش كود أو migrations غير بعد الموافقة.
- ما تكتبش secrets في الملف ده ولا في الـ repo.
