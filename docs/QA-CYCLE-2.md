# Ghayl Geo · دورة التحقق الثانية · QA cycle 2

2026-12-13 · [Draft #2](https://github.com/GhaylStack/ghayl-geo/pull/2) · `codex/geo-release` → `build/initial-foundation`

Started from `20881ddcbb58eda58bc5f25b8b8aa14512bd1a44`. Reviewed PROGRESS.md and [PR #1 matrix](https://github.com/GhaylStack/ghayl-geo/blob/b1e8cfb3e27a3551d4a3ab7f6dae701130cab199/FEATURE-MATRIX.md). Tested commit **79c948f5609dc247c4df8081d57a64c07b4edf5a**. The follow-up records evidence and normalizes license text file permissions.

## نتائج الدورة

نجح ١٣ اختبار وحدة و٧٦ اختبار تكامل دون تخطٍّ. استُعيدت زيارتان بعد إغلاق المتصفح وتشغيله دون شبكة. رفض المتصفح إذن الموقع وبقي الإدخال اليدوي كما هو. أعادت ثمانية طلبات متزامنة متطابقة نجاحًا وحُفظ فحص واحد. رُفض تغيير محتوى الطلب بالمفتاح نفسه. لم تسمح الخدمة بربط الصورة بأصل آخر. بعد سحب المنحة من المشاهد رفض الخادم تنزيل الصورة وقراءة بياناتها وبقيت النسخة المعتمدة متاحة للمخوّل.

## Reproduction

Linux, four CPU quota, 16 GiB memory limit, .NET SDK 11.0.101, Node 26.14.0, Docker 29.9.2. Reused restored dashboard dependencies, Playwright Chromium and disposable Testcontainers with PostgreSQL 18.7 Alpine and RustFS 1.0.7. See [first cycle](TEST-EVIDENCE.md) for setup and unrelated gates. Keep raw test results private.

```sh
export DOTNET_PROCESSOR_COUNT=4
node scripts/build-docs.mjs
git diff --exit-code --stat site/docs
(cd clients/dashboard && npx --no-install eslint src/pages/geo/page.tsx src/api/geo.ts && npm run build)
dotnet build src/Tests/Integration.Tests -c Release -warnaserror
dotnet test src/Tests/Geo.Tests -c Release
dotnet package list --project src/Modules/Geo/Modules.Geo --vulnerable --include-transitive --no-restore
export GEO_DASHBOARD_DIST=$PWD/clients/dashboard/dist
dotnet test src/Tests/Integration.Tests -c Release --no-build \
  --filter 'FullyQualifiedName~Tests.Geo.|FullyQualifiedName~Tests.Files.' \
  --logger 'console;verbosity=detailed' --logger 'trx;LogFileName=QA2.trx' \
  --results-directory "$PWD/TestResults"
```

Dashboard build and scoped ESLint passed. Regenerated 18 handbook articles with no diff. Release build had zero warnings and errors. NuGet reported no known vulnerable packages for Modules.Geo including transitive dependencies. This check depends on available advisories.

## Coverage

13/13 Geo unit tests and 76/76 integration tests (4 Geo, 72 Files). Zero failures or skips. The browser case counts once within Geo.

- Two decoder tests exercise 12 assertions including valid JPEG and PNG, corrupt pixel data with valid PNG CRCs, wrong MIME or length, PNG text, JPEG APP1 and comments, truncation and trailing bytes. The server rejects unsupported metadata and preserves accepted bytes. SkiaSharp decoding is bounded to two concurrent decodes per process, 5 MiB, 8,192 pixels per side and 16 MP.
- Chromium at 390 × 844 reported denied geolocation and preserved manual latitude. The dashboard ran from local Kestrel with API requests forwarded to ASP.NET TestServer. Two Arabic visits survived browser shutdown and offline relaunch using the same persistent profile. Two sync attempts resulted in exactly two visits. A third visit was blocked after relocation. No external HTTP(S) page requests were observed in the checked windows.
- Eight concurrent identical inspection submissions plus a sequential retry returned HTTP 200 with one persisted inspection. Reusing the key with a different note returned 409. Tenant isolation and stale revisions remained covered.
- Real storage rejected three invalid uploads. Reusing the original PUT ticket after finalization did not alter approved bytes. Unlinked downloads and a foreign asset binding were refused. A linked viewer received identical bytes with no-store. The generic signed URL route returned 404. Revoking the grant changed the same viewer's workspace to 403 and both metadata and evidence to 404. The administrator retained byte-identical access.

## Capacity sample · قياس السعة

HTTP imported 1,000 synthetic Muscat points in 66.8 ms. A parameterized PostgreSQL fixture seeded 3,000 inspections directly. One extra asset and one extra visit each returned 422 without changing revision. Each route received one warmup and ten batches of four concurrent authenticated requests using one administrator. Timing includes in-process HTTP and client JSON parsing. Percentiles use nearest rank. Throughput includes assertions. These local figures exclude WAN latency, real device rendering and sustained write load.

| Route | Samples | p50 ms | p95 ms | Max ms | Requests/s |
| --- | ---: | ---: | ---: | ---: | ---: |
| Workspace, 1,000 points and 3,000 inspections | 40 | 76.8 | 98.4 | 104.2 | 47.2 |
| GeoJSON, Park and repair, 250 points | 40 | 58.0 | 75.5 | 81.1 | 59.8 |

استُوردت ألف نقطة عبر HTTP وجُهّزت ثلاثة آلاف زيارة مباشرة في PostgreSQL. شمل القياس ٨٠ طلبًا بعد الإحماء بأربعة طلبات متزامنة لكل دفعة. أعاد التصدير ٢٥٠ نقطة مطابقة في كل مرة. يقتصر القياس على بيئة الاختبار المحلية.

## Remaining gates · نقطة الاستئناف

The inherited malware scanner remains a no-op. Validate a real scanner, native decoder support on deployment targets, legacy signed URL expiry and cleanup of abandoned staging or sealed objects after interruptions. Previously downloaded copies cannot be recalled. Metadata filtering cannot remove information visible in pixels. Managed Chromium simulation leaves physical device GPS and storage eviction unverified. The coordinator owns Windows startup, independent checks and merges. Prior serviced image build connectivity and hosted CI gates remain open. See [release checklist](../RELEASE-CHECKLIST.md).

يلزم تفعيل فحص البرمجيات الخبيثة واختباره، والتحقق من مكتبة فك الترميز على بيئة النشر وتنظيف الملفات المتروكة وانتهاء الروابط القديمة. لا يمكن استرجاع النسخ المنزّلة. تبقى اختبارات الأجهزة الفعلية وبوابات التشغيل والتكامل المستمر مفتوحة. يتولى المنسق اختبارات Windows والتحقق المستقل والدمج.
