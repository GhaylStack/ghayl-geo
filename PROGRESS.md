# Ghayl Geo · حالة التنفيذ

2026-12-13 · [Draft #2](https://github.com/GhaylStack/ghayl-geo/pull/2) · `codex/geo-release` → `build/initial-foundation` at `ef24b2b`. The coordinator maintains [scope #1](https://github.com/GhaylStack/ghayl-geo/pull/1). No merge, release, account change or deployment.

## نقطة الاستئناف

نُفّذ التوليد من التثبيت المحدد وأُضيف عزل الوحدات، واستيراد النقاط وتصفية التصدير، وتصحيح المواقع بسجل تدقيق، والصور الخاصة، والعمل الميداني المشفّر. مراجعة الشيفرة عند `bee7edf` اجتازت ٢٩٣ اختبار ‎.NET واختبارَي واجهة إضافيين. لا تعتمد النسخة للإنتاج قبل استكمال [البوابات](RELEASE-CHECKLIST.md). تعذر بدء الحزمة الكاملة في Linux بسبب اتصال بناء الحاويات. تتطلب Windows والأجهزة الفعلية وفحص الملفات وبوابات الإصدار أدلة منفصلة.

تحقق من رأس الفرع بعد جلبه. أعد بناء الصور أدناه على شبكة تتيح مستودعات Go وAlpine بشهادات موثوقة ثم شغّل الحزمة. لم يُعدَّل فرع الأساس أو main أو ملف مصفوفة المنسق.

## Resume on a clean host

1. Fetch and inspect the current draft head. Earlier checkpoints were rewritten solely to remove synthetic audit output. Re-clone for verification. Discard obsolete test artifacts through your normal secure retention process. Signed test URLs pointed to disposable storage that has stopped. Audit files must never enter version control.
2. Build the exact Dockerfiles below on an approved network with working TLS, then verify Aspire, DbMigrator, storage, API readiness and both UIs together. Repeat on Windows with Docker Desktop Linux containers. Do not bypass package verification.
3. Follow [test evidence](docs/TEST-EVIDENCE.md) and the [release checklist](RELEASE-CHECKLIST.md). Re-run against the exact integrated SHA when the coordinator restores CI capacity. The existing CI trigger excludes pushes to this branch and PRs targeting build/initial-foundation. Preparation writes only on the foundation branch and was reproduced locally without its push step.

```sh
git clone -b codex/geo-release https://github.com/GhaylStack/ghayl-geo.git
cd ghayl-geo
git rev-parse HEAD
docker build --progress=plain deploy/docker/postgres
docker build --progress=plain --target valkey-alpine deploy/docker/maintenance
docker build --progress=plain --target rustfs deploy/docker/maintenance
bash run-local.sh
```

## Review order

- `921d820` contains the 2,995-file detached generation from `8de49efb83121816f5842628946ce6a6096fc94b`. LICENSE, NOTICE, third-party notices and Tajawal OFL match the starter.
- `1cd63d4` and `a3a3ffd` cover initial scope, EF migration, GeoJSON, API composition and tenant fixtures. Geo endpoints use direct minimal API mapping. Neither host asks Mediator to scan an assembly containing no messages.
- `c66b81c`, `b73067c` and `a325eeb` cover private evidence, field storage, retry identity, revision checks, relocation and browser tests.
- `db7c1df` and `bee7edf` exclude audit runtime files, suppress sensitive HTTP body previews and mask the JSON payload while retaining change metadata.

The requested model and effort are recorded in product.json. Active session settings were unavailable for independent verification.
