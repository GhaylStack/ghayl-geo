# المعمارية

تستدعي لوحة المؤسسة مسارات بإصدارات محددة داخل تطبيق واحد مقسّم إلى وحدات ASP.NET Core.

## مسار الطلب

1. `/geo` → `clients/dashboard/src/pages/geo/page.tsx`
2. `GET /api/v1/geo/workspace` · `POST /api/v1/geo/manage`
3. `src/Modules/Geo/Modules.Geo` → `GeoDbContext` → PostgreSQL 18.7

استخدم مسار الكتابة الثاني للتحديثات التشغيلية. `POST /api/v1/geo/update` · `GET /api/v1/geo/export?condition=repair`

## الصلاحيات والتخزين

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

يقرأ كل حامل لصلاحية العرض السجل المشترك داخل المستأجر. اختر وحدة مقيّدة قبل إدخال مواقع حساسة. تتطلب سجلات الوحدات منحًا تنظيمية سارية.

يحفظ صف JSONB واحد بيانات كل وحدة داخل المستأجر. يمثّل المعرّف الصفري السجل المشترك القديم. يحمي رقم المراجعة الصف كله. عند الخطأ 409 أعد التحميل قبل التعديل حتى لو غيّر المستخدم الآخر سجلًا مختلفًا.

يشترك الخادم وDbMigrator في تسجيل الوحدات. نفّذ الترحيلات عبر DbMigrator واستخدم مشاريع العقود للمراجع بين الوحدات.

[GitHub](https://github.com/GhaylStack/ghayl-geo/tree/codex/ghayl-experience/src/Modules/Geo) · [التطوير](development.md)
