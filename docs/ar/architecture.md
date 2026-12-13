# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/geo` → `clients/dashboard/src/pages/geo/page.tsx`
2. `GET /api/v1/geo/workspace` · `POST /api/v1/geo/manage`
3. `src/Modules/Geo/Modules.Geo` → `GeoDbContext` → PostgreSQL 18.7

استخدم مسار الكتابة الثاني للتحديثات التشغيلية. `POST /api/v1/geo/update` · `GET /api/v1/geo/export?condition=repair`

## الصلاحيات والتخزين

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

تشترك المؤسسة المستأجرة في مساحة عمل واحدة. امنح الصلاحيات لمن يحق له الاطلاع على كامل سجلاتها فقط.

يحفظ صف JSONB واحد بيانات كل مستأجر بسعة محدودة. يحمي رقم المراجعة الصف كله. عند الخطأ 409 أعد التحميل قبل التعديل حتى لو غيّر المستخدم الآخر سجلًا مختلفًا.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-geo/tree/main/src/Modules/Geo) · [التطوير](development.md)
