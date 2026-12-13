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
- [ ] Test physical devices, geolocation denial and stale readings, browser restart, passphrase expiry, logout across tabs, conflicting tabs, storage exhaustion and offline access revocation. Test both themes in both languages, keyboard, screen reader and WCAG contrast.
- [ ] Validate real malware scanning, full image decoding and metadata policy, URL lifetime, orphan cleanup, audit delivery, backup restoration of both objects and SQL, and least privilege for the operational tenant hierarchy. Existing tenant-wide records require explicit review.
- [ ] Establish a measured concurrent HTTP latency budget on representative hardware. Repeat service restarts and recovery under load. Re-run dependency and secret scans before distribution.
- [ ] Keep external maps disabled. Any imagery requires recorded provider approval, attribution and offline rights, then a licensed fixture test. The current local point grid contains no third-party tiles.
- [ ] Obtain coordinator approval for an actual release, version, signed artifacts, checksums, operational target and rollback rehearsal.

يحظر اعتماد الإصدار قبل توثيق نجاح CI على النسخة المطلوبة، والبدء النظيف على Windows وLinux، والتحقق على أجهزة حقيقية وفي الاتجاهين والمظهرين، وفحص المحتوى واستعادة الملفات والبيانات واختبار الأداء تحت حمل متزامن. لا تُفعّل مزوّد خرائط دون اعتماد الحقوق والإسناد والتخزين. يبقى الدمج والنشر لدى المنسق.

- [ ] Recheck tests/geo/workspace.spec.ts, GeoBrowserTests and the field page on the pinned runtime. Verify stale GPS and permission denial on physical devices, suspended tabs and service worker upgrade with a pending visit.


## Windows review · a56590e

- [x] Release build, both clients, scoped tests, authenticated bilingual smoke and isolated database inventory restore. [Evidence](docs/TEST-EVIDENCE.md)
- [ ] Confirm clean-host startup, full P0/P1 journeys, production recovery, off-host recovery, accessibility, performance and CI at the final candidate.

## Field and evidence candidate

- [x] Verify all [P0 and P1 scenarios](docs/ACCEPTANCE.md) against the candidate including reconnect denial, competing tabs and worker update.
- [ ] Verify a trusted local scanner with the deployed service identity and same-origin field API routing. Check both a clean file and scanner unavailability. Keep development credentials and fixtures out of production.

- [x] Windows Defender-backed photo tests, GeoBrowserTests, authenticated API process restart and [bilingual checks](docs/TEST-EVIDENCE.md#candidate-browser).
- [ ] Qualify real mobile hardware, operating-system suspension, operational scanner signatures, independent paired recovery and CI on the final release candidate.
