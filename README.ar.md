# غيل جيو

[English](README.md) · [GitHub](https://github.com/GhaylStack/ghayl-geo) · [Actions](https://github.com/GhaylStack/ghayl-geo/actions)

يستطيع المفتش تحديد نقطة مسجلة وتوثيق حالتها وتزويد المشرف بملف GeoJSON يضم النتائج المطلوبة.

**نسخة تطوير خاصة** · الأصول الجغرافية والتفتيش · `/geo`

## التشغيل المحلي

استخدم نسخة المصدر المجهزة التي تتضمن الحل والترحيل. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس.

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/geo` · راجع المنفذ المخصص في Aspire.

يقرأ كل حامل لصلاحية العرض السجل المشترك داخل المستأجر. اختر وحدة مقيّدة قبل إدخال مواقع حساسة. تتطلب سجلات الوحدات منحًا تنظيمية سارية.

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

## أول تجربة

سجّل A-01 في مسقط عند خط الطول 58.4059 وخط العرض 23.5880، وسجّل حاجته إلى إصلاح وراجع ترتيب الإحداثيات في الملف.

يسع السجل ١٠٠٠ نقطة و٣٠٠٠ فحص و١٠٠٠ تصحيح للموقع ضمن أربعة ملايين محرف. تحفظ صفحة الميدان المشفّرة الملاحظات لمجموعة مصفّاة. لا توجد خريطة أساس عامة أو قياسات حية.

## الدليل

[مقدمة](docs/ar/introduction.md) · [التشغيل السريع](docs/ar/quickstart.md) · [دليل الاستخدام](docs/ar/product.md) · [المعمارية](docs/ar/architecture.md) · [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) · [النشر](docs/ar/deployment.md) · [القيود المعروفة](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

لبناء الدليل المحلي استخدم `npm install --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [حالة التحقق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.
