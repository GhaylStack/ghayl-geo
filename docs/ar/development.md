# التطوير

ابنِ المنتج في نسخة مصدر مكتملة وطابق قواعد الخادم مع لغتَي لوحة المؤسسة.

## مرجع المصدر

[GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b) · `8de49efb83121816f5842628946ce6a6096fc94b`

تولّد مرحلة التجهيز الحل المستقل وتطبّق سكربت دمج المنتج وتوثّق مرجع المصدر في `.ghayl-foundation.json`. اعمل في فرع منفصل واحتفظ بالمصدر المولّد وإشعارات الرخص.

```sh
dotnet restore src/GhaylGeo.slnx
dotnet build src/GhaylGeo.slnx -c Release -warnaserror
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
```

## إجراء تعديل

1. ابدأ بحالة اختبار تكشف المشكلة في `src/Tests/Geo.Tests`.
2. اجعل التحقق من صلاحيات المستأجر وصحة البيانات داخل وحدة الخادم `Modules.Geo`. يحفظ صف JSONB واحد بيانات كل وحدة داخل المستأجر. يمثّل المعرّف الصفري السجل المشترك القديم. يحمي رقم المراجعة الصف كله. عند الخطأ 409 أعد التحميل قبل التعديل حتى لو غيّر المستخدم الآخر سجلًا مختلفًا.
3. حدّث الصفحة ونصوص اللغتين معًا واختبر التنقل بلوحة المفاتيح بعرض شاشة هاتف. `clients/dashboard/src/pages/geo/page.tsx`
4. سجّل A-01 في مسقط عند خط الطول 58.4059 وخط العرض 23.5880، وسجّل حاجته إلى إصلاح وراجع ترتيب الإحداثيات في الملف.

## بناء هذا الدليل

```sh
npm install --ignore-scripts
npm run docs:build
```

ينشئ التثبيت الأول ملف قفل الحزم في الجذر. عند توفره استخدم npm ci --ignore-scripts. يستعمل المولّد marked 17.0.5 والأصول المحلية وينسخ خط تجوّل مع رخصة OFL عند توفره وإلا يستخدم خط النظام. افتح site/index.html واختبر البحث وتبديل اللغة والمظهر.
