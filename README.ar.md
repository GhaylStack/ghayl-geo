<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-geo/"><img src="branding/showcase/cover-ar.svg" width="100%" alt="غيل جيو — الأصول الجغرافية والتفتيش"></a>
</p>

<p align="center" dir="rtl"><strong>من الموقع على الخريطة إلى نتيجة الزيارة.</strong><br>
اعرض نقاط التفتيش وحالة كل موقع على شبكة واحدة. حدّد المواقع القريبة التي لم تُفحص وسجّل النتيجة في موقعها، فيتجنّب الفريق تكرار الزيارة.</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-geo/#case"><strong>جرّب المثال ←</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip"><strong>نزّل المصدر ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/#start"><strong>شغّل التطبيق محليًا ←</strong></a>
  · <a href="https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip.sha256">SHA-256</a>
</p>

<p align="center" dir="rtl">
  <a href="https://ghaylstack.github.io/ghayl-geo/#modules">المميزات</a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/#records">بيانات المثال</a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/#architecture">بنية النظام</a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/docs/ar/">دليل المطوّر</a> ·
  <a href="START-HERE.md">التجربة دون اتصال</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-geo/actions/workflows/ci.yml"><img alt="اختبارات المنتج" src="https://github.com/GhaylStack/ghayl-geo/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/GhaylStack/ghayl-geo/actions/workflows/compose-acceptance.yml"><img alt="قبول الحاويات" src="https://github.com/GhaylStack/ghayl-geo/actions/workflows/compose-acceptance.yml/badge.svg?event=pull_request"></a>
  <a href="https://github.com/GhaylStack/ghayl-geo/actions/workflows/pages/pages-build-deployment"><img alt="نشر الصفحات" src="https://github.com/GhaylStack/ghayl-geo/actions/workflows/pages/pages-build-deployment/badge.svg?branch=main"></a>
</p>

<p align="center"><strong>العربية</strong> · <a href="README.md">English</a> · <a href="RELEASE-CHECKLIST.md">قائمة الإصدار</a></p>

<div dir="rtl" lang="ar">

## استكشف غيل جيو

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-geo/#tour">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="site/showcase/desktop-ar-dark.png">
      <img src="site/showcase/desktop-ar-light.png" width="100%" alt="غيل جيو · الأصول الجغرافية والتفتيش">
    </picture>
  </a>
</p>

<p align="center" dir="rtl">
  <a href="site/showcase/desktop-en-light.png">English</a> ·
  <a href="site/showcase/desktop-ar-light.png">العربية</a> ·
  <a href="docs/ar/architecture.md">بنية النظام</a>
</p>

استخدم **لوحة الإدارة** لإعدادات المستأجر و**لوحة المؤسسة** للعمل اليومي. افتح `/geo` بعد تسجيل الدخول.

### جرّب التطبيق في المتصفّح

**[جولة تفتيش](https://ghaylstack.github.io/ghayl-geo/#case)** · يتفقد الفريق محطات ضخ موزّعة في مسقط. اختر نطاق البحث واعرض النقاط التي لم تُفحص بعد، ثم سجّل زيارة لترى كيف تتغيّر القائمة.

[تمرين إضافي](https://ghaylstack.github.io/ghayl-geo/#example). حرّك مركز البحث شرقًا وقارن النقاط التي تقع داخل الدائرة. تظلّ مواقع التفتيش ثابتة. استخدم زر الإعادة للبدء من جديد. تعمل التجربة ببيانات افتراضية دون حساب.

### أول مهمة بعد التشغيل المحلي

سجّل A-01 في مسقط عند خط الطول 58.4059 وخط العرض 23.5880، وسجّل حاجته إلى إصلاح وراجع ترتيب الإحداثيات في الملف.

## ما الذي يمكنك إنجازه؟

| المجال | جرّب بنفسك |
| --- | --- |
| المواقع | اعرض شبكة WGS84 دون خدمة خرائط عامة |
| قائمة النقاط | اختر النقاط المتطابقة في الموقع من صفوف منفصلة |
| التفتيش | قارن الملاحظات المؤرخة بالحالة الأخيرة |
| الزيارات | احفظ الملاحظات لمجموعة محددة عند انقطاع الاتصال |
| التصدير | صدّر النقاط بصيغة GeoJSON دون معرّفات المفتشين أو ملاحظاتهم |

[دليل الاستخدام](docs/ar/product.md) · [القيود الحالية](docs/ar/known-limitations.md) · [خطة التطوير](docs/ar/roadmap.md)

### من نقطة على الخريطة إلى تقرير التفتيش

يسع السجل ١٠٠٠ نقطة و٣٠٠٠ فحص و١٠٠٠ تصحيح للموقع ضمن أربعة ملايين محرف. تحفظ صفحة الميدان المشفّرة الملاحظات لمجموعة مصفّاة. لا توجد خريطة أساس عامة أو قياسات حية.

![من نقطة على الخريطة إلى تقرير التفتيش · الموقع · الإحداثيات · التفتيش · التصفية · التصدير](branding/showcase/request-ar.svg)

## بنية النظام

![تتصل لوحة الإدارة ولوحة المؤسسة والهاتف الاختياري بواجهة الخادم](branding/showcase/architecture-ar.svg)

تتصل واجهتا الويب بخادم ASP.NET Core 11 الذي يعزل المستأجرين ويتحقق من الصلاحيات. تُحفظ البيانات في PostgreSQL والملفات في RustFS ويُستخدم Valkey للتخزين المؤقت. ينسّق Aspire تشغيل الخدمات محليًا.

[تعرّف على بنية التطبيق](docs/ar/architecture.md)

## ابدأ العمل · غيل جيو

### 1. جهّز بيئة العمل

نزّل [مصدر 2026.12](https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip) و[ملف التحقق](https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip.sha256). قارن بصمة الملف قبل فكّه وفق [خطوات البدء](START-HERE.md).

فكّ ملف المصدر في مسار قصير. افتح `site/index.html` لتجربة المثال دون اتصال. لتشغيل التطبيق كاملًا استخدم بيئة تطوير معزولة. ثبّت حزمة تطوير ‎.NET بالإصدار 11.0.101 وNode.js بالإصدار 26.14.0 وشغّل Docker بحاويات لينكس. يعكس الدليل المضمّن في الملف نسخة الإصدار. يتوفّر [المثال الأحدث](https://ghaylstack.github.io/ghayl-geo/#case) على الموقع.

شغّل Docker أولًا. قبل الترقية، احتفظ بنسخة احتياطية من البيانات الدائمة والمفاتيح وراجع [تعليمات ملكية قاعدة البيانات](deploy/docker/README.md).

### 2. افحص نسخة المصدر وشغّلها

من جذر المستودع في PowerShell، افحص المتطلبات ثم شغّل Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- رابط لوحة المؤسسة الافتراضي · `http://localhost:5174/geo` · راجع المنفذ المخصص في Aspire.

### 3. اضبط صلاحيات الوصول

يقرأ كل حامل لصلاحية العرض السجل المشترك داخل المستأجر. اختر وحدة مقيّدة قبل إدخال مواقع حساسة. تتطلب سجلات الوحدات منحًا تنظيمية سارية.

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

## جودة الإصدار والتحقق

اجتاز [إصدار المصدر 2026.12](https://github.com/GhaylStack/ghayl-geo/releases/tag/source-2026.12) سبعة فحوص معزولة، منها صلاحيات قاعدة البيانات والكتابة بعد الاستعادة. لم تشمل الفحوص تكاملات موقعك أو الأجهزة الميدانية أو بيئة الإنتاج.

[اختبارات التطبيق](https://github.com/GhaylStack/ghayl-geo/actions/runs/49372694177) · [النشر والاستعادة](https://github.com/GhaylStack/ghayl-geo/actions/runs/49372692824)

[GitHub Actions](https://github.com/GhaylStack/ghayl-geo/actions) · [معايير القبول](docs/ACCEPTANCE.md) · [سجل الاختبارات السابق](docs/TEST-EVIDENCE.md) · [قائمة الإصدار](RELEASE-CHECKLIST.md)

قبل النشر، راجع [القيود المعروفة](KNOWN-LIMITATIONS.md) و[دليل النشر الآمن](docs/DEPLOY-HTTPS.md). تحقّق من إعدادات الأسرار والنسخ الاحتياطي والاستعادة في بيئة التشغيل المستهدفة.

## الأدلة والمجتمع

| المهمة | الدليل |
| --- | --- |
| البدء وحل المشكلات | [المقدمة](docs/ar/introduction.md) · [التشغيل السريع](https://ghaylstack.github.io/ghayl-geo/docs/ar/quickstart/) · [دليل ويندوز](docs/WINDOWS-LOCAL.md) |
| استخدام التطبيق | [دليل الاستخدام](docs/ar/product.md) · [الدليل المنشور](https://ghaylstack.github.io/ghayl-geo/docs/ar/) |
| التطوير والاختبار | [التطوير](docs/ar/development.md) · [الاختبارات](docs/ar/testing.md) |
| النشر والاستعادة | [النشر](docs/ar/deployment.md) · [التقدّم](PROGRESS.md) |
| الإبلاغ عن مشكلة | [المشكلات](https://github.com/GhaylStack/ghayl-geo/issues) · [الأمان](SECURITY.md) |

لبناء الدليل المحلي استخدم `npm ci --ignore-scripts` ثم `npm run docs:build`. افتح `site/index.html`.

[دراسة المنافسين](docs/research/competitors.md) · [سجل الاختبارات السابق](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[رخصة MIT](LICENSE) · [NOTICE](NOTICE) · [إشعارات الأطراف الأخرى](THIRD-PARTY-NOTICES.md)

احتفظ بالرخصة الأصلية وملف الإشعارات وإشعارات الأطراف الأخرى وتراخيص الخطوط عند توزيع المصدر.

</div>
