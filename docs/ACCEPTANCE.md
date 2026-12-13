# Geo acceptance · قبول غيل جيو

Private draft. [Scope decision](https://github.com/GhaylStack/ghayl-geo/pull/1) and [implementation](https://github.com/GhaylStack/ghayl-geo/pull/2). Each proved row covers the stated software scenario on the listed revisions. Device qualification, deployment and hosted CI are separate gates. External tiles and P2 geometry remain out of scope.

| ID | Priority | Criterion | Status | Remaining work | Owner | Tested SHA | Evidence path | Blocker |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| GEO-01 | P0 | Deny viewer writes and exports, foreign IDs, unit queries and private file reads | proved | None for the recorded criterion | Geo QA | 3ec07e9 | [HTTP](TEST-EVIDENCE.md#candidate-http) | None for recorded conditions |
| GEO-02 | P0 | Preview longitude first and import [58.4059,23.588]. Reject malformed, duplicate, out-of-range or non-Point rows atomically | proved | None for the recorded criterion | Geo QA | 3ec07e9, 08befbc | [HTTP](TEST-EVIDENCE.md#candidate-http) | None for recorded conditions |
| GEO-03 | P0 | Select co-located sites separately by keyboard, keep east right in both languages with no third-party requests | proved | None for the recorded criterion | Geo QA | d21d311, 08befbc | [Browser](TEST-EVIDENCE.md#candidate-browser) | None for recorded conditions |
| GEO-04 | P0 | Persist Arabic repair and good findings in order with server author and time. Keep uninspected points unknown | proved | None for the recorded criterion | Geo QA | d21d311 | [Restart](TEST-EVIDENCE.md#candidate-restart) | None for recorded conditions |
| GEO-05 | P0 | Lost replies show failed save. Two retries commit one visit. Conflicting revision requires review | proved | None for the recorded criterion | Geo QA | 3ec07e9, d21d311 | [Browser](TEST-EVIDENCE.md#candidate-browser) | None for recorded conditions |
| GEO-06 | P0 | Export filtered IDs with longitude first and without note, author, URL or attachment | proved | None for the recorded criterion | Geo QA | 3ec07e9, d21d311 | [Browser](TEST-EVIDENCE.md#candidate-browser) | None for recorded conditions |
| GEO-07 | P1 | Combine register, category, Arabic name or code and latest condition through zero matches | proved | None for the recorded criterion | Geo QA | 3ec07e9, d21d311 | [Restart](TEST-EVIDENCE.md#candidate-restart) | None for recorded conditions |
| GEO-08 | P1 | Accept valid private evidence, reject metadata, bad types, oversize, foreign references and revoked reads. Return identical bytes | proved | Refresh definitions before deployment and repeat on target devices | Geo QA | 3ec07e9, 830949e, 4e5a23a | [HTTP](TEST-EVIDENCE.md#candidate-http) | None for recorded conditions |
| GEO-09 | P1 | Denied or stale GPS preserves manual coordinates. Valid fix displays time and accuracy, relocation requires confirmation | proved | Qualify real GPS hardware and suspension separately | Geo QA | d21d311, 08befbc | [Browser](TEST-EVIDENCE.md#candidate-browser) | None for recorded conditions |
| GEO-10 | P1 | Bounded encrypted local area, explicit freshness and source, two offline visits survive restart and sync twice exactly once. Review moves, logout, revocation and storage failures | proved | Repeat on operational field devices before rollout | Geo QA | 1da7a1b, d21d311, 08befbc | [Browser](TEST-EVIDENCE.md#candidate-browser) | None for recorded conditions |

توثّق النتائج سيناريوهات البرمجيات ضمن بيئة الاختبار المحدّدة. يبقى التحقق من جهاز ميداني حقيقي وبيئة التشغيل وCI مستقلًا عن هذه النتائج.
