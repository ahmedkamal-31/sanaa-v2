# صنعة (Sanaa)

[![Live Demo](https://img.shields.io/badge/Live%20Demo-sanaaa.runasp.net-512BD4?style=for-the-badge)](http://sanaaa.runasp.net/)


منصة عربية (RTL) تربط العملاء بالصنايعية والفنيين المحليين: بحث وفلترة، حجز مواعيد، محادثات فورية، تقييمات، ولوحة تحكم إدارية.

نسخة جديدة مستقلة مبنية من الصفر حسب المواصفات. النسخة القديمة (مشروع MVC السابق) لم تُمس وتُستخدم كمرجع فقط.

## التقنيات

- **الواجهة:** React 18 + TypeScript + Vite + React Router + Axios (أيقونات SVG داخلية بدون خطوط إيموجي)
- **الخادم:** ASP.NET Core 8 Web API + EF Core + ASP.NET Core Identity + JWT + SignalR
- **قاعدة البيانات:** SQL Server للإنتاج، SQLite للتطوير المحلي فقط (تُختار عبر الإعدادات)

## هيكل المشروع

```
src/Sanaa.Api/        الخادم (الموديلات، الكنترولرز، الخدمات، SignalR Hub، السيدر)
src/sanaa-web/        الواجهة (React/TS)
tests/Sanaa.Tests/    اختبارات تكامل (xUnit + WebApplicationFactory) — 14 اختباراً
database/             InitialCreate.sql — سكريبت SQL Server جاهز للتطبيق
docs/COVERAGE.md      مصفوفة تغطية بنود المواصفات الـ25
```

## التشغيل محلياً (من أرشيف نظيف)

المتطلبات: .NET 8 SDK و Node 18+.

```bash
# 1) فك الأرشيف
tar -xzf sanaa-source.tar.gz && cd sanaa

# 2) الإعداد الأولي: يولّد appsettings.Development.json بمفتاح JWT عشوائي
#    وكلمات مرور محلية عشوائية، ويبني الواجهة والخادم
./scripts/dev-setup.sh

# 3) التشغيل — الخادم يقدّم الـAPI والواجهة معاً على نفس المنفذ
cd src/Sanaa.Api
ASPNETCORE_ENVIRONMENT=Development dotnet run    # http://localhost:5080
```

لا توجد أي أسرار ثابتة في الحزمة: `dev-setup.sh` يولّد المفتاح وكلمات المرور محلياً ويطبعها مرة واحدة، والملف المولّد مستبعد من الحزمة ومن git. مرجع الإعدادات: `src/Sanaa.Api/appsettings.Development.json.example`.

تطوير الواجهة منفصلة (اختياري): `cd src/sanaa-web && npm run dev` على http://localhost:5173.

## الحسابات التجريبية (تطوير فقط)

تُزرع عند التشغيل في بيئة Development؛ كلمات مرورها هي ما يولّده `dev-setup.sh` (مطبوعة في مخرجاته):

- أدمن: `admin@sanaa.local`
- عملاء: `customer1@sanaa.local` … `customer3@sanaa.local`
- صنايعية معتمدون: `craftsman1@sanaa.local` … `craftsman8@sanaa.local`

كل الحسابات المزروعة موسومة `IsDemo` وتظهر في الواجهة بشارة «حساب تجريبي» وشريط تنبيه أن البيانات تجريبية.

## الاختبارات

```bash
cd tests/Sanaa.Tests
dotnet test                                   # 16 اختبار تكامل
./scripts/acceptance.sh                        # سيناريو القبول (15 خطوة + حالات سالبة) — يتطلب خادماً يعمل
node scripts/e2e-browser.mjs                   # اختبار متصفح كامل — يتطلب خادماً يعمل و Chrome
# لقطات شاشة: node scripts/screenshots.mjs
```

تتطلب السكربتات متغيرات بيئة: `ADMIN_PASSWORD` و`DEMO_PASSWORD` و`TEST_PASSWORD` (للقبول/اللقطات)، وتولّد `e2e-browser.mjs` حسابها الخاص.

تغطية الاختبارات: التسجيل والدخول، صلاحيات الأدوار، إخفاء الحرفي قبل الاعتماد، دورة الحجز كاملة، شروط التقييم، المواعيد، خصوصية المحادثات، الإلغاء، إبطال التوكن عند الخروج والإيقاف، منع الحجز المكرر (بما فيه طلبات متوازية)، خصوصية مرفقات الحجز (مالك/حرفي/أدمن فقط)، رفض الملفات غير الصورية، تذكير المواعيد (إرسال مرة واحدة لكل حجز)، سير البلاغات (منع الإبلاغ عن النفس والتكرار، صلاحيات قائمة الإدارة، المعالجة والتجاهل)، ونقطة صحة التطبيق `/health`.

## إعدادات الإنتاج (SQL Server)

تُضبط عبر متغيرات البيئة:

| المتغير | الوصف |
|---|---|
| `Database__Provider` | `SqlServer` |
| `ConnectionStrings__DefaultConnection` | سلسلة اتصال SQL Server |
| `Jwt__Key` | مفتاح توقيع (32 حرفاً على الأقل) — **إلزامي** |
| `Jwt__Issuer` / `Jwt__Audience` | مُصدر وجمهور التوكن |
| `Cors__AllowedOrigins__0` | أصل الواجهة المسموح |
| `Seed__Enabled` | فعّال في Development فقط |

تطبيق قاعدة البيانات: الخادم ينفّذ `MigrateAsync()` تلقائياً مع مزود SQL Server، أو طبّق `database/InitialCreate.sql` يدوياً. ملفات الـmigrations في `src/Sanaa.Api/Data/Migrations`.

### التحقق من مزود SQL Server لاحقاً

الـmigrations وسكريبت `database/InitialCreate.sql` مولّدان بمزود SQL Server، لكنهما لم يُنفَّذا بعد على خادم حقيقي (لا يتوفر خادم SQL Server في بيئة البناء الحالية). عند توفر أي بيئة فيها SQL Server — سواء مثيل محلي، حاوية، أو قاعدة مُدارة على الاستضافة المختارة — مسار التحقق هو:

1. ضبط `Database__Provider=SqlServer` و`ConnectionStrings__DefaultConnection` لذلك المثيل.
2. تشغيل التطبيق؛ يطبّق الـmigrations تلقائياً عند الإقلاع (أو تنفيذ `InitialCreate.sql` يدوياً).
3. تشغيل `scripts/acceptance.sh` ضد الخادم للتأكد أن كل سير العمل يعمل على SQL Server كما يعمل على SQLite.

اختيار الاستضافة/المثيل الفعلي قرار لاحق يُحسم عند النشر، وهذا التحقق هو بوابة الإطلاق.

## حدود معروفة (بصراحة)

- مزود SQL Server لم يُختبر ضد خادم حقيقي بعد (لا يتوفر خادم في بيئة البناء)؛ الـmigrations والسكريبت جاهزان.
- خرائط تفاعلية (Map tiles) غير منفذة؛ البحث بالمسافة والإحداثيات يعمل. بند مشروط بقرار المستخدم.
- إرسال البريد واستعادة كلمة المرور غير منفذين؛ الحسابات مؤكدة افتراضياً في التطوير. بند مشروط بقرار المستخدم.
