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

## Windows follow-up · 2026-12-13

After the [second QA cycle](https://github.com/GhaylStack/ghayl-geo/blob/9b40be4/docs/QA-CYCLE-2.md) at `9b40be4`, field sync checks the encrypted copy, session and fixed expiry again after review and before each send. A storage event resets stale review prompts. GPS readings older than 60 seconds or with future or invalid times get a bilingual retry message. Both Python gates now read text as UTF-8 explicitly.

Windows, Node 26.13.1, `node --test --test-timeout=20000 scripts/geo-vault.test.mjs` passed 4/4, zero skips. The first run stalled after expiry with synchronous lock callbacks. Async callbacks fixed the rerun. Tests use Web Crypto, Web Locks and simulated local storage for stale writers, deadline and extension, sign-out and quota retry. The pinned runtime is 26.14.0.

تُراجع صلاحية المنطقة والجلسة قبل إرسال كل فحص. اجتازت اختبارات التخزين الأربع محليًا، ويبقى التحقق على جهاز ميداني.


## Windows checkpoint · a56590e

Release build, 13/13 unit, 64/64 architecture, 2/2 product HTTP and 106/106 additional HTTP tests passed. Chromium mocked suite, 2 passed. Connected login passed in both languages. See [test evidence](docs/TEST-EVIDENCE.md). Resume with clean Windows startup, data-preserving recovery, paired off-host recovery and remaining scope scenarios. Keep the draft open.

## Geo checkpoint · 0f51c48

Added server and local field identity checks, current unit grant checks on reconnect, stale area rejection, per-visit relocation review and local antivirus adapters for Geo evidence. [Acceptance](docs/ACCEPTANCE.md) tracks remaining verification. No schema change. Do not release this checkpoint.

Next, build the Release solution with warnings as errors and dashboard dist. Set GEO_DASHBOARD_DIST to that dist and Geo__EvidenceScanner to WindowsDefender for the disposable Windows run. Run Geo.Tests, Architecture.Tests, Integration.Tests filtered by FullyQualifiedName~Tests.Geo., Node vault tests and the Chromium dashboard spec. Regenerate the bilingual site and recheck the handbook. Keep hosted verification and deployment gates open.

## Geo verification checkpoint · d21d311

[Acceptance](docs/ACCEPTANCE.md) records ten software criteria. Backend `3ec07e9` passed Release, 17 unit, 64 architecture and 30 non-browser integration cases. One additional browser case failed before the form submission fix, then passed at `d21d311`. Direct API restart with bilingual persistence passed at that revision. The mocked suite passed 3/3 at `08befbc`. See [reproduction and limits](docs/TEST-EVIDENCE.md#candidate-http). The coordinator owns ClamAV and paired recovery. Physical device and deployment gates remain open.

## Paired recovery at 4e5a23a

Loaded synthetic capacity data by SQL, retaining an inspection with a private PNG uploaded via the application. After paired restore the authorized workspace returned 1000 points and 3000 inspections. Verified every GeoJSON feature ID and coordinate pair and the original photo bytes. Overflow attempts for an asset and a finding both returned 422 with no revision change. One authenticated read took 285 ms and export 153 ms on this machine. These are individual observations, not percentiles.

The private photo route used a separate loopback ClamAV container. The daemon reported ClamAV 1.5.5/28196/Sun Nov 29 06:25:42 2026. This verifies scanner interoperability only. Refresh and verify signature age before deployment. Windows Defender evidence remains separate.

Populated rollback exited nonzero at the ScopeGeoByUnit guard. It requires archiving scoped registers before reversal. Database and file recovery completed independently.

72 tables and 2 private objects matched on the same host. See [rollback impact](docs/TEST-EVIDENCE.md). Next verify independent-host recovery and hosted checks at the final commit.

## Primary button accessibility · f6ad8c1

Rebuilt both clients after the contrast correction. The focused 40-state Chromium check passed. [Evidence](docs/TEST-EVIDENCE.md)
