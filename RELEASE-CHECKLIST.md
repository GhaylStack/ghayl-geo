# Release review · مراجعة الإصدار

**Private draft · مسودة خاصة.** The coordinator owns acceptance, merge and deployment. No stable version has been published.

## Verified locally · تحقق محلي

- [x] Detached source, attribution, pinned SDK and Node, and unchanged historical Geo migration.
- [x] Release build, unit, architecture, auditing and focused PostgreSQL, RustFS, sessions, organization and HTTP suites. See [commands and counts](docs/TEST-EVIDENCE.md).
- [x] Arabic RTL dark and English LTR light at 390 px with keyboard selection and search. Chromium tested encrypted local visits and replay against the ASP.NET test host.
- [x] One-shot migration and seed, second apply, standalone Geo SQL rollback/reapply and a synthetic PostgreSQL dump/restore comparison.
- [x] Both web builds and lint, dependency reports, handbook render and local links.

## Open gates · بوابات معلّقة

- [ ] Restore runner capacity and verify immutable Product CI on the exact candidate. Recheck the branch after integrating coordinator scope. No bootstrap-pending run counts.
- [ ] Resolve build-container connectivity to Go and Alpine. Prove end-to-end clean Linux and Windows launch with the pinned serviced images, HTTPS trust, health endpoints, logs and shutdown/restart.
- [ ] Repeat the offline, denial, quota and worker-upgrade scenarios on physical devices. Include suspension, both languages and themes, keyboard and assistive technology.
- [ ] Validate scanner signature freshness, file retention, URL lifetime, orphan cleanup, audit delivery and least privilege in the operational deployment. Review historical tenant-wide records.
- [ ] Establish a measured concurrent HTTP latency budget on representative hardware. Repeat service restarts and recovery under load. Re-run dependency and secret scans before distribution.
- [ ] Keep external maps disabled. Any imagery requires recorded provider approval, attribution and offline rights, then a licensed fixture test. The current local point grid contains no third-party tiles.
- [ ] Obtain coordinator approval for an actual release, version, signed artifacts, checksums, operational target and rollback rehearsal.

يحظر اعتماد الإصدار قبل توثيق نجاح CI على النسخة المطلوبة، والبدء النظيف على Windows وLinux، والتحقق على أجهزة حقيقية وفي الاتجاهين والمظهرين، وفحص المحتوى واستعادة الملفات والبيانات واختبار الأداء تحت حمل متزامن. لا تُفعّل مزوّد خرائط دون اعتماد الحقوق والإسناد والتخزين. يبقى الدمج والنشر لدى المنسق.

- [x] Rechecked tests/geo/workspace.spec.ts, GeoBrowserTests and the connected field page. See [browser evidence](docs/TEST-EVIDENCE.md#candidate-browser).


## Windows review · a56590e

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Confirm clean-host startup, operational and independent recovery, assistive technology, service latency budget and CI at the final candidate.

## Field and evidence candidate

- [x] Verify all [P0 and P1 scenarios](docs/ACCEPTANCE.md) against the candidate including reconnect denial, competing tabs and worker update.
- [ ] Verify a trusted local scanner with the deployed service identity and same-origin field API routing. Check both a clean file and scanner unavailability. Keep development credentials and fixtures out of production.

- [x] Windows Defender-backed photo tests, GeoBrowserTests, authenticated API process restart and [bilingual checks](docs/TEST-EVIDENCE.md#candidate-browser).
- [ ] Qualify real mobile hardware, operating-system suspension, operational scanner signatures, independent paired recovery and CI on the final release candidate.

- [x] Restored 1,000 points, 3,000 inspections, private image and all exported coordinates. Both overflow writes were rejected. Verified a local ClamAV-backed photo upload.

- [x] Populated rollback impact and same-host database and object-store restore with tenant denials at 4e5a23a. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Verify independent-host recovery and the exact reviewed commit in CI.

- [x] Both client builds and lint exited 0 at f6ad8c1. All 40 primary button color and focus states passed. [Details](docs/TEST-EVIDENCE.md)
