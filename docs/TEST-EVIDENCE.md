# Ghayl Geo verification record

[Actions](https://github.com/GhaylStack/ghayl-geo/actions) · [English procedure](en/testing.md) · [إجراءات التحقق](ar/testing.md)

This file lists the evidence required for a candidate commit. No CI outcome is asserted here. Check the run for that exact commit and record failed or skipped jobs separately.

لا يثبت وجود أوامر الاختبار نجاحها. طابق معرّف النسخة مع تشغيل GitHub Actions وأرفق النتائج الفعلية وسجّل أي إخفاق أو تخطٍّ.

| Check | Evidence to retain |
| --- | --- |
| Foundation | Pinned commit `8de49efb83121816f5842628946ce6a6096fc94b`, prepared solution and reviewed `InitialGeo` migration |
| Domain | Release build, architecture report and `Geo.Tests` results |
| Persistence | Docker-backed integration report with `FullyQualifiedName~GeoWorkspaceHttpTests` and tenant isolation results |
| Browser | Chromium report and screenshots for `tests/geo/workspace.spec.ts`. HTTP is mocked. |
| Deployment | PostgreSQL upgrade, restart, second migration and backup restoration with synthetic records |

## Live acceptance

Register A-01 in Muscat at longitude 58.4059 and latitude 23.5880. Record a repair need and check the exported coordinate order.

سجّل A-01 في مسقط عند خط الطول 58.4059 وخط العرض 23.5880، وسجّل حاجته إلى إصلاح وراجع ترتيب الإحداثيات في الملف.

```sh
dotnet build src/GhaylGeo.slnx -c Release -warnaserror
dotnet test src/Tests/Geo.Tests/Geo.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~GeoWorkspaceHttpTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/geo/workspace.spec.ts
```
