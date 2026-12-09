# STATE.md — Medilog Project State

> **Live status of the current delivery.** Read after `AGENTS.md` at the start of every AI session.
> Records *status, decisions, blockers, next steps*. It does **not** define rules (`AGENTS.md` does) and must **not** change approved scope, ownership, or acceptance criteria.
> **Updated by:** the contributor at the end of each Cycle, through a PR reviewed by the Tech Lead. The AI only proposes the update (`ElwakeelBuild` → `done`).

- **Last updated:** 2026-12-09 (approved account-deletion and Google-verification addenda; implementation in progress)
- **Final delivery:** 2026-11-15 (night)
- **Tech Lead:** Abdullah
- **Integration branch:** `main`
- **Database:** MySQL
- **Current phase:** Phase 2 — MVP Integration (F6–F11)
- **Phase 1 (F1–F5):** merged and integrated (per Tech Lead). Execution reports not yet indexed.

## 1. Session Start Kit

Every AI session starts with, in this order:
1. `AGENTS.md`
2. `docs/PROJECT_OVERVIEW.md`
3. `STATE.md`
4. `.ai/skills/ElwakeelManage.md` (planning) **or** `.ai/skills/ElwakeelBuild.md` (implementing)
5. The Cycle file `docs/tasks/<Feature>/<CycleId>.md` and only the code it touches

Commands: `plan → build → review → done`. A Cycle can be built only when its status is `Approved` (the Tech Lead changes `Draft` → `Approved` in the Cycle file **and** in §5 below).

## 2. Phase 1 Baseline (merged)

| ID | Feature | Status |
|----|---------|--------|
| F1 | Appointment & Booking Management | Merged |
| F2 | Payment Management (screens) | Merged — backend completion in F7 |
| F3 | Patient Medical Status | Merged — timeline completion in F10 |
| F4 | Medical Updates & Prescriptions | Merged — delete in F4-v2, vitals in F9 |
| F5 | Doctor Clinic Dashboard | Merged — real payment data in F7 |

## 3. Phase 2 — Owners and Branches

| ID | Feature | Owner | Branch | Cycles |
|----|---------|-------|--------|--------|
| F6 | Full Authentication & Identity System | Shalaby | `feature/shalaby-auth` | F6-C1, F6-C2 |
| F4-v2 | Diagnosis Delete | Shalaby | `feature/shalaby-auth` | F4v2-C1, F4v2-C2 |
| F7 | Payments Backend & Integration | Habiba | `feature/habiba-payments` | F7-C1, F7-C2 |
| F8 | Patient Management & Search | Menna | `feature/menna-patients` | F8-C1, F8-C2 |
| F9 | Vital Signs & Visit Enhancements | Anton | `feature/anton-vitals` | F9-C1, F9-C2 |
| F10 | Patient Medical Profile & Timeline Integration | Merihan | `feature/mrehan-medical-profile` | F10-C1, F10-C2 |
| F11 | Admin Dashboard & Full E2E Integration | Abdullah | `feature/abdullah-admin-integration` | F11-C1, F11-C2 |

Cycle files: `docs/tasks/<Feature>/<CycleId>.md`. Rule: **C1 = Backend + DB + tests; C2 = Frontend + integration.**

## 4. Proposed Schedule (needs Tech Lead confirmation)

| Milestone | Target | Content |
|-----------|--------|---------|
| M1 — Checkpoint A | Today (Sat 11-14) | F6-C1 tasks T1–T3 + seed users merged: login + JWT claims + `Admin/Doctor/Secretary` seed. Unblocks role-protected testing for everyone |
| M2 — All C1 merged | Sun 11-15, midday | F6-C1 rest, F4v2-C1, F7-C1, F8-C1, F9-C1, F10-C1, F11-C1 |
| M3 — All C2 merged, feature freeze | Sun 11-15, ~18:00 | All frontend + integration cycles; unfinished work is cut at Cycle boundary |
| M4 — E2E + seed + demo | Sun 11-15, before night | F11-C2 integration pass, full build/lint/test, demo accounts, delivery |

## 5. Feature / Cycle Board

Status: `Draft` · `Approved` · `In progress` · `In review` · `Done` · `Blocked`

| Cycle | Owner | Depends on | Status | Blocking open items |
|-------|-------|-----------|--------|---------------------|
| F6-C1 Auth backend | Shalaby | — | In review | Q-11, Q-12, Q-13, Q-14, Q-15 — answered (D-32…D-43); started 2026-11-14 (⚠ oversized, see §7) |
| F6-C2 Auth frontend | Shalaby | F6-C1 | In review | Q-13 |
| F4v2-C1 Diagnosis delete backend | Shalaby | Phase 1 | In review | — |
| F4v2-C2 Diagnosis delete frontend | Shalaby | F4v2-C1 | In review | — |
| F7-C1 Payments backend | Habiba | F6-C1 (A) | In review | — |
| F7-C2 Payments frontend + dashboard | Habiba | F7-C1 | Approved | Q-21 |
| F8-C1 Patients backend | Menna | F6-C1 (A) | In progress | — (Q-17, Q-18 answered 2026-11-17) |
| F8-C2 Patients frontend + picker | Menna | F8-C1 | Approved | — |
| F9-C1 Vital signs backend | Anton | F6-C1 (A) | In review | Q-19 answered; R-02 T4 deferred; R-01 Q-04 paging implemented and verified under approved plan (`docs/tasks/F9/F9-C1-R01.md`); propose `Done`, awaiting owner sign-off |
| F9-C2 Vital signs frontend | Anton | F9-C1 | Approved | — |
| F10-C1 Timeline backend | Merihan | F6-C1 (A), F9-C1 (vitals events) | In review | Q-20 (proposed default in §8; VitalSigns events deferred to F10-C1-T4) |
| F10-C2 Timeline frontend | Merihan | F10-C1 | In review | Manual Doctor/Secretary/cross-doctor verification; live-data and visual RTL checks |
| F11-C1 Admin backend | Abdullah | F6-C1 | In review | None — Q-16/Q-22 defaults implemented 2026-11-18; report `docs/reports/F11-C1.md` |
| F11-C2 Admin frontend + E2E integration | Abdullah | F11-C1, all C2 | Approved | — |

## 6. Active Tasks

| Member | Active Cycle | Branch | Status | Last update |
|--------|--------------|--------|--------|-------------|
| Shalaby | F4v2-C2 (Diagnosis delete frontend) | `feature/shalaby-auth` | In review | 2026-11-16 |
| Habiba | F7-C1 | `feature/habiba-payments` | In review | 2026-11-15 |
| Menna | F8-C1 (Patients backend) | `feature/menna-patients` | In progress | 2026-11-17 |
| Anton | — | `feature/anton-vitals` | — | — |
| Merihan | F10-C2 | `feature/mrehan-medical-profile` | In review | 2026-11-15 |
| Abdullah | F11-C1 (Admin backend) | `feature/abdullah-admin-integration` | In review | 2026-11-18 |

## 7. Risks

| Risk | Impact | Mitigation |
|------|--------|-----------|
| **F6-C1 is oversized** for one Cycle (login, register, email verification, reset, Google, SMTP, seed, tests). The 2-Cycle limit was set by the team; this exceeds the ElwakeelManage sizing rule | Delay blocks every other member's role testing | Checkpoint A (T1–T3 + seed) merged first; the rest of C1 follows in small commits; Tech Lead may move F4-v2 to another member |
| Many Cycles touch the same shared files (Program.cs, DbContext, migrations, messages `ar/en`, API client) | Merge conflicts, broken migrations | Short-lived branches, rebase often on the integration branch, **one migration at a time** merged in the order of §4; the owner of the file is notified (AGENTS.md §9) |
| Phase 1 decisions (payment model, doctor–patient access, patient status) exist only in code | Agents guess wrong rules | Record them in §8 first (F7-C1-T1 does this for payments) |
| Firebase / SMTP need external accounts and secrets | Live Google sign-in and real email unverified until the accounts exist | F6-C1 is not blocked: the tests use a fake Firebase validator and the `.eml` dev sink; create the Firebase project and SMTP account before the demo; secrets in env/user-secrets only |
| New packages (JWT bearer, SMTP client, Firebase JS SDK) | Unapproved dependencies | Each one approved in the `plan` of F6 and logged in §8 |

## 8. Decisions Log

### Approved
| Date | Decision | Source |
|------|----------|--------|
| 2026-11-08 | Phase 1 scope F1–F5 and technical requirements (filtering, pagination, FluentValidation, AutoMapper, entity configurations, workflow) | Instructor / AGENTS.md |
| 2026-11-14 | **Q-05:** .NET 10, MVC Controllers, plain Application services, no MediatR, no extra repository above `IApplicationDbContext`, FluentValidation, AutoMapper, EF Core Code First | Team |
| 2026-11-14 | **Q-06:** Next.js 16, React 19, TypeScript, next-intl, TanStack Query, native fetch, no Axios | Team |
| 2026-11-14 | **Q-07:** full authentication system in scope (login, register with role, email verification via SMTP, forgot/reset password, Google via Firebase ID token, seed users) | Team |
| 2026-11-14 | **Q-10:** Code First approved; Phase 2 branch names per §3; DB engine = **MySQL** and integration branch = **`main`** (recorded in the header) | Team |
| 2026-11-14 | **D-23:** hard delete for entry correction by the owning doctor (diagnosis delete, F4-v2) | Team |
| 2026-11-14 | Phase 2 scope F6–F11, owners, 2-Cycle rule (C1 backend, C2 frontend + integration), delivery 2026-11-15 night | Team |
| 2026-11-14 | **Q-11:** email verification activates the account; unverified or inactive accounts cannot log in; seed users are pre-verified; Admin may deactivate (F11) | F6-C1 plan — Tech Lead confirms at PR |
| 2026-11-26 | **Q-12 (updated):** Google sign-in (`POST /api/auth/google`) uses an existing matching account and its stored role. Google registration (`POST /api/auth/google/register`) validates the Firebase ID token and may create only a new Doctor/Secretary account using the selected allow-listed role; the verified token supplies the email, a new account is marked active/verified and receives a session immediately, and a matching existing account is reused without changing its role. Existing inactive/unverified accounts remain blocked per Q-11; Admin is never created through Google. Firebase ID tokens are validated against `securetoken.google.com/{projectId}` with the framework JWT handler (no FirebaseAdmin package) | Tech Lead approval in chat, 2026-11-26 |
| 2026-11-14 | **Q-13:** access token only, **no refresh token**; 24 h demo lifetime from configuration (`Jwt:AccessTokenMinutes`, default `1440`); frontend token storage is decided in F6-C2 | F6-C1 plan — Tech Lead confirms at PR |
| 2026-11-14 | **Q-14:** **no ASP.NET Core Identity** — custom credentials already exist on `doctors`/`secretaries` (`PasswordHash`, `AccountStatus`, unique email); an `admins` table is added; claims are `sub` = user id, `role` = `Doctor`/`Secretary`/`Admin`, `doctorId` for doctors (equal to `sub`), HS256 | F6-C1 T1 inspection — Tech Lead confirms at PR |
| 2026-11-14 | **Q-15:** BCL `System.Net.Mail` SMTP behind `IEmailService` (secrets in user-secrets/env, dev file sink when unconfigured); verification/reset tokens are 32-byte CSPRNG values stored as SHA-256 hashes, single-use, previous invalidated; verification 24 h, reset 60 min; link style | F6-C1 plan — Tech Lead confirms at PR |
| 2026-11-15 | **Q-01 / Q-21:** one Payment per Appointment (unique `appointment_id`); fields `patient_id`, `doctor_id`, `amount decimal(18,2)` (0 < amount <= 1,000,000), `method` (`Cash`\|`Card`; Stripe Test Mode hosted checkout added 2026-12-08), `status` (`Pending`\|`Partial`\|`Paid`), `paid_at_utc`, `notes` <= 500, `created_by` (no FK), `created_at_utc`. Transitions `Pending->Partial`, `Pending->Paid`, `Partial->Paid`; `Paid` is final; `POST` always creates `Pending`; `Paid` is immutable (`409 payment.paid_final`). Revenue = `SUM(amount) WHERE status = 'Paid' AND doctor_id = @doctorId`. Payable picker excludes `Cancelled`/`No-Show` and already-billed appointments. Doctor: own payments; secretary: assigned doctors; out-of-scope -> 404. Stripe amount comes only from the saved payment; only a verified, idempotently processed Test Mode webhook can mark it paid. | Habiba (F7-C1), confirmed by Tech Lead 2026-11-15; Stripe extension explicitly approved by user 2026-12-08 |
| 2026-11-17 | **Q-17:** `DELETE /api/patients/{id}` is a hard delete allowed only for a patient with **no related records**; if the patient has any appointment, medical visit, payment (or any other clinical record) the request is rejected with `409 Conflict` (`patient.has_related_records`); nothing is cascaded. **Q-18:** a secretary views and edits administrative fields only (`fullName`, `dateOfBirth`, `gender`, `phone`, `address`, `emergencyContact`) for patients of assigned doctors (`doctor_secretaries`); `bloodType` and any medical data are never returned to nor accepted from a secretary | Tech Lead, confirmed to Menna for F8-C1 |
| 2026-11-17 | **Q-19:** all seven Class Spec vital-sign fields (`bloodPressure`, `heartRate`, `temperature`, `respiratoryRate`, `weight`, `height`, `spO2`) are optional individually but **at least one must be supplied**. Approved ranges: BP `sys/dia` string ≤ 20 chars, systolic 50–250, diastolic 30–150, systolic > diastolic; heart rate 30–220; temperature 30.0–45.0; respiratory rate 5–60; weight 1.0–500.0; height 30.0–250.0; SpO2 0–100. Multiple records per visit are appended (1:M), edited only by the owning doctor, never deleted in F9-C1 | F9-C1 plan — owner/Tech Lead approval 2026-11-17 |
| 2026-11-18 | **Q-16:** an Admin assigns doctors to a secretary through `GET`/`PUT /api/admin/secretaries/{secretaryId}/doctors`; `doctor_secretaries` enforces unique pairs and the assignments scope the secretary's patient/appointment access. **Q-22:** Admin cannot change their own role/status or deactivate the last active Admin; role edits are Doctor↔Secretary only and are refused when current-role data would be orphaned or would grant unintended access. The table move preserves id, credentials, status, verification, `CreatedAtUtc` and unconsumed one-time tokens; already-issued JWTs are not revoked but every admin use case rechecks that the Admin account is active | F11-C1 plan defaults — owner/Tech Lead approval recorded 2026-11-18 |
| 2026-12-09 | **D-45: Admin account deletion.** `DELETE /api/admin/users/{id}` may delete only Doctor/Secretary accounts. A Doctor is physically deleted only when it has no patient, appointment, visit, note, document or payment records; otherwise return `409` without changes or cascade. For eligible Doctors and Secretaries, only doctor-assignment join rows and auth tokens are also removed. Secretary deletion retains appointment/payment history and its historical `created_by` GUID. Email may be registered again as a new account. Existing JWTs remain valid until normal expiry (24 hours by default); enabled Development seeding may recreate demo accounts. No migration or record rewrite. | Explicit Tech Lead approval in chat, 2026-12-09 |
| 2026-12-09 | **Q-12 addendum:** new Google registrations still validate Firebase identity/email, but the new Medilog account is created inactive/unverified, receives the normal Medilog email verification link, and receives no session until verified. Existing matching accounts retain their stored role and can receive a session only if already active and verified. This supersedes Q-12's immediate activation/session only for new Google accounts. | Explicit Tech Lead approval in chat, 2026-12-09 |

### F6-C1 plan decisions (2026-11-14, recorded before `build`)
| ID | Decision | Approved value |
|----|----------|----------------|
| **D-32** | Identity storage (Q-14) | No ASP.NET Core Identity and no user table refactor: `doctors`/`secretaries` keep their credentials. A new `admins` table is added, plus `email_verified_at_utc` on all three account types. `Admin` becomes a legitimate `UserRole`/`Roles` value |
| **D-33** | Auth token storage | One `auth_tokens` table (id, user id, user type, purpose, `token_hash`, `expires_at_utc`, `consumed_at_utc`, `created_at_utc`), unique index on `token_hash`; issuing a new token consumes the previous unconsumed one for the same user + purpose |
| **D-34** | Password hashing | BCL PBKDF2-HMAC-SHA256 (`Rfc2898DeriveBytes.Pbkdf2`), 600 000 iterations, 16-byte salt, 32-byte key, stored as `v1$iterations$salt$hash`, verified with `CryptographicOperations.FixedTimeEquals` — **no new package** |
| **D-35** | Claims contract | `sub` (user id), `role` (`Doctor`/`Secretary`/`Admin`), `doctorId` (doctors only), `iss`, `aud`, `iat`, `nbf`, `exp`, `jti`; HS256 with a ≥32-byte key from user-secrets/env. `sub == doctorId` for doctors, so Phase 1 authorization is unchanged |
| **D-36** | Lifetimes | Access token `Jwt:AccessTokenMinutes` (default 1440 = 24 h), verification token 24 h, reset token 60 min — all from configuration, values approved for the demo |
| **D-37** | Auth error shape | New stable codes on the existing `ProblemDetails` envelope: `auth.invalid_credentials`, `auth.email_unverified`, `auth.account_inactive`, `auth.email_already_registered`, `auth.token_invalid`, `auth.invalid_google_token`, `auth.google_not_configured`, `auth.not_configured` (401/403/409/503) |
| **D-38** | Register response | `201` with the created account summary and **no `Location`** (the frozen contract has no account read route) — documented deviation from `CONVENTIONS.md` §4 |
| **D-39** | Email delivery | `IEmailService` + BCL SMTP; when SMTP is disabled/unconfigured in Development the message is written as `.eml` under `backend/logs/dev-mail/` (gitignored); tokens and passwords are never logged |
| **D-40** | Seed users | Development-only, idempotent seeder (`Seed:Enabled`), pre-verified `admin@medilog.local` / `doctor@medilog.local` / `secretary@medilog.local`; passwords documented in `backend/docs/dev/SEED_ACCOUNTS.md`; never seeded in production |
| **D-41** | Packages | No new runtime package: JWT issuing uses `Microsoft.IdentityModel.*` 8.19.2 already resolved by the approved `JwtBearer` package; SMTP, PBKDF2 and secure random are BCL |
| **D-42** | Header identity | The temporary `X-User-Id` / `X-User-Role` fallback and `Auth:AllowHeaderIdentity` setting were removed on 2026-11-18 in the bounded security/config remediation (originally scheduled for F11-C2). Identity comes only from validated JWT claims; test hosts use their own in-test auth handlers |
| **D-43** | Email normalization | Emails are trimmed and lower-cased before compare/store; one account per email across doctor/secretary/admin (application check + per-table unique index) |
| **D-44** | MySQL provider | Keep the EF-10-aligned `MySql.EntityFrameworkCore` 10.0.12 provider used by `UseMySQL()`; the uncommitted `Pomelo.EntityFrameworkCore.MySql` 9.0.0 reference was removed (approved with the security/config remediation plan 2026-11-18) |

### Phase 1 decisions implemented in code but not written down (Tech Lead must record the actual rule — agents must not guess)
| ID | Topic | Record by |
|----|-------|-----------|
| Q-02 | Doctor–patient access relationship | Tech Lead |
| Q-03 | Meaning of "patient status" (F3) and "patients' statuses today" (F5) | Tech Lead |
| Q-08 | Medical entities in scope for F3/F4 | Tech Lead |
| Q-09 | Whether cancelled appointments free their slot; secretary-to-doctor scoping | Tech Lead |

### Open questions for Phase 2 (a Cycle with a blocking question cannot be `Approved` without an answer or an explicit Tech Lead default)
| ID | Question | Proposed default (needs approval) | Blocks |
|----|----------|-----------------------------------|--------|
| Q-16 | ~~How are secretaries assigned to doctors after self-registration (FR-42)?~~ — **Approved 2026-11-18** (see Approved table) | — | — |
| Q-17 | ~~Patient `DELETE` rule~~ — **Approved 2026-11-17** (see Approved table) | — | — |
| Q-18 | ~~Fields a secretary may see/edit on a patient~~ — **Approved 2026-11-17** (see Approved table) | — | — |
| Q-19 | ~~Vital-sign fields and valid ranges~~ — **Approved 2026-11-17** (see Approved table) | — | — |
| Q-20 | Timeline event types and order (SRS lists visits, diagnoses, medications, labs, documents, notes; request mentions visits, medications, vitals) | Visit, Diagnosis, Medication, VitalSigns, MedicalNote; newest first with stable tie-breaker; labs/documents excluded | F10 |
| Q-22 | ~~Admin role editing: allowed transitions, protection for self/last Admin, effect on existing data~~ — **Approved 2026-11-18** (see Approved table) | — | — |

## 9. Blockers

| Date | Blocker | Blocking | Owner |
|------|---------|----------|-------|
| 2026-11-14 | Firebase project + SMTP account/secrets not confirmed | F6 live demo only (no longer F6-C1: the automated checks use a fake Firebase validator and the `.eml` sink) | Shalaby / Tech Lead |
| 2026-11-14 | Phase 1 decisions not written down (§8) | F10, F11 | Tech Lead |
| 2026-11-15 | No reachable MySQL instance while building F6-C1 | Applies/verifies the auth migration against a real database | Shalaby / Tech Lead |
| 2026-11-18 | Full frontend Vitest result not conclusively observed in this execution environment: default worker startup stalled, while bounded one- and four-worker runs executed tests but ended before a final summary. The changed API-client file passed 27/27. | Final frontend test-gate confirmation only; lint, typecheck, production build, and backend gate are verified | Tech Lead / environment owner |

## 10. Execution Reports

| Cycle | Contributor | Date | Result | Report |
|-------|-------------|------|--------|--------|
| F6-C1 — Auth backend | Shalaby | 2026-11-15 | In review | `docs/reports/F6-C1.md` |
| F6-C2 — Auth frontend | Shalaby | 2026-11-15 | In review | `docs/reports/F6-C2.md` |
| F4v2-C1 — Diagnosis delete backend | Shalaby | 2026-11-16 | In review | `docs/reports/F4v2-C1.md` |
| F4v2-C2 — Diagnosis delete frontend | Shalaby | 2026-11-16 | In review | `docs/reports/F4v2-C2.md` |
| F7-C1 | Habiba | 2026-11-15 | Done for approved scope (AC-4 dashboard deferred); build clean; 421/421 tests | `docs/reports/F7-C1.md` |
| Stripe Test Checkout (F7 extension) | AI execution | 2026-12-08 | Implemented; MySQL migration and Stripe Test Mode smoke test pending | `docs/reports/STRIPE_TEST_CHECKOUT.md` |
| D-45 account deletion + Q-12 Google verification addenda | AI execution | 2026-12-09 | Implemented; backend 840/840, targeted frontend 43/43, lint/typecheck/build passed; manual database and email-flow checks pending | `docs/reports/ACCOUNT_LIFECYCLE_ADDENDA.md` |
| F10-C1 | Merihan | 2026-11-15 | Build 0/0; Application 243/243, WebAPI 118/118; no model changes; MySQL not verified | `docs/reports/F10-C1.md` |
| F10-C2 | Merihan | 2026-11-15 | Frontend implementation pushed in `a2e60e7`; typecheck/lint/build passed; 316 tests across 20 files; manual role, live-data, and visual RTL verification pending | `docs/reports/F10-C2.md` |
| F11-C1 — Admin backend | Abdullah | 2026-11-18 | In review — five Admin-only endpoints, Q-16/Q-22, build 0 errors, 770/770 tests, no pending EF changes | `docs/reports/F11-C1.md` |

## 11. Next Steps

1. All 14 Phase 2 Cycle files are `Approved` (2026-11-14) here and in each file. The Tech Lead still records answers/defaults for Q-16 … Q-22 in §8 as each Cycle's `plan` starts; a blocking question without an answer or explicit default stops that Cycle before `build`. Q-11 … Q-15 are answered in §8.
2. **Tech Lead review + merge of `feature/shalaby-auth`** (F6-C1, F6-C2, F4v2-C1, F4v2-C2). Auth contract: `backend/docs/api/AUTH_API.md`; diagnosis contract: `backend/docs/api/MEDICAL_RECORDS_API.md`; frontend execution reports: `docs/reports/F6-C2.md`, `docs/reports/F4v2-C2.md`.
3. Everyone else continues C1/C2 `plan` in parallel. F6-C1, F6-C2, F4v2-C1 and F4v2-C2 are `In review`; no further Shalaby Cycle is planned until the Tech Lead reviews the branch.
4. Follow §4 milestones; update §5 and §6 after each `done`.
5. Final week-end task list (F11-C2): review/merge F11-C1 (`docs/reports/F11-C1.md`, `backend/docs/api/ADMIN_API.md`) first, then full build/test, E2E role matrix, seed data, demo script.

## 12. Changelog

| Date | Change | By |
|------|--------|----|
| 2026-11-08 | Initial STATE.md (Phase 1 features, questions) | AI draft |
| 2026-11-14 | Phase 1 marked merged; Phase 2 (F6–F11) added with owners, branches, 14 Draft Cycles, schedule, risks, decisions (Q-05, Q-06, Q-07, Q-10 partial, D-23) and open questions Q-11…Q-22 | AI draft — pending Tech Lead review |
| 2026-11-14 | Basic data filled (Tech Lead: Abdullah, integration branch: `main`, DB: MySQL); all 14 Phase 2 Cycles set to `Approved` here and in their Cycle files; the "Draft cycles" blocker closed | Tech Lead |
| 2026-11-14 | Q-11 … Q-15 recorded as approved F6 defaults; F6-C1 plan decisions D-32 … D-43 added to §8 (identity storage, auth-token table, PBKDF2, claims, lifetimes, error codes, seed, packages) | Shalaby (F6 owner) — Tech Lead confirms at PR |
| 2026-11-15 | F6-C1 implemented on `feature/shalaby-auth` (checkpoint A → slice E) and moved to `In review`; execution report `docs/reports/F6-C1.md` added; Firebase/SMTP blocker narrowed to the live demo; MySQL blocker added | Shalaby (F6 owner) — Tech Lead review pending |
| 2026-11-15 | F6-C2 implemented on `feature/shalaby-auth` (E1–E6 complete, all 4 quality gates green): session store + token handling, auth data layer + tests, 5 auth screens + route guards, Google Sign-In (Firebase JS SDK), DevTokenPanel removal; F6-C2 moved to `In review`; execution report `docs/reports/F6-C2.md` added | Shalaby (F6 owner) — Tech Lead review pending |
| 2026-11-16 | F4v2-C1 implemented on `feature/shalaby-auth`: diagnosis `DELETE` (owner-scoped, route-consistent, hard delete per D-23), route added to the authorization matrix, 490 backend tests green, no model change; moved to `In review`; execution report `docs/reports/F4v2-C1.md` added | Shalaby (F4v2 owner) — Tech Lead review pending |
| 2026-11-16 | F4v2-C2 implemented on `feature/shalaby-auth`: delete action + accessible confirm dialog on each diagnosis, visit-query invalidation, ar/en messages, first `features/medical-records/api.test.ts` (2 cases); all 4 frontend gates green (431 tests); moved to `In review`; execution report `docs/reports/F4v2-C2.md` added | Shalaby (F4v2 owner) — Tech Lead review pending |
| 2026-11-15 | F7-C1 payments backend implemented and in review; Q-01/Q-21 payment model recorded; payable picker excludes Cancelled/No-Show | Habiba |
| 2026-11-15 | F10-C1 timeline backend implemented (Visit/Diagnosis/Medication/MedicalNote per Q-20; type + instant-window filters, deterministic ordering, data-source pagination; API + 27 tests; contract doc §3.3) — `In review`, uncommitted, VitalSigns events deferred to F10-C1-T4 until F9-C1 merges | AI draft — pending Merihan/Tech Lead review |
| 2026-11-15 | F10-C1 review fixes applied (uncommitted): pagination-overflow guard (`long` skip, two-pass count→bounded fetch, clamped window; `pageNumber=int.MaxValue` → 200/empty/metadata), ordering contract corrected to the true ordinal type order (`Diagnosis` < `MedicalNote` < `Medication` < `Visit`) in the API doc/report/service remarks, GUID tie-break aligned to canonical string order (`Id.ToString()`, matching the SQL `char(36)` column) — 4 regression tests added | AI draft — pending Merihan/Tech Lead review |
| 2026-11-15 | F10-C2 frontend implementation pushed as `a2e60e7`; documentation/report added with typecheck, lint, production build and 316/316 tests recorded as passed; manual Doctor/Secretary/cross-doctor, live-data, and visual RTL acceptance checks remain pending | Contributor report — pending review |
| 2026-11-17 | Q-17 and Q-18 recorded as approved (hard delete only without related records, otherwise 409; secretary sees/edits administrative fields only, never `bloodType`); F8-C1 moved to `In progress` on `feature/menna-patients` | Menna (F8 owner) — Tech Lead decision |
| 2026-11-26 | Q-12 updated: add Google registration for Doctor/Secretary using the Firebase-verified email, activate/verify new accounts and sign in immediately; existing matching accounts are reused, and Admin creation remains forbidden | Tech Lead — explicit approval |
| 2026-12-09 | D-45 approved: Admin may delete Doctor/Secretary accounts under the no-related-record guard for Doctors; secretary historical work records are retained; re-registration creates a new verification flow, JWTs expire normally, and development seed accounts may return. Q-12 addendum approved: new Google registrations require Medilog email verification before activation/session. | Tech Lead — explicit approval |
| 2026-11-17 | Q-19 recorded as approved with the seven Class Spec fields, at-least-one rule and exact ranges; F9-C1 vital-signs backend implemented locally (POST/GET/PUT under `/api/medical-visits/{visitId}/vital-signs`, owner-scoped, append semantics, no delete); API contract updated in `backend/docs/api/MEDICAL_RECORDS_API.md`; execution report `docs/reports/F9-C1.md` added; review completed with full raw test suite green (741/741), status `In review`; R-02 (T4) deferred to the dedicated GET route; R-01 Q-04 pagination remediation approved, implemented and verified (747/747) at `docs/tasks/F9/F9-C1-R01.md`; propose `Done`, pending owner sign-off | AI draft — pending Anton/Tech Lead decision |
| 2026-11-18 | F11-C1 admin backend implemented locally on `main` (no branch, commit or push): five Admin-only endpoints, Q-16 assignment replacement with unique pairs and patient/appointment scope effect, Q-22 Doctor↔Secretary table move with self/last-Admin protection, no-conflict checks and identity/timestamp/token continuity; API contract `backend/docs/api/ADMIN_API.md`, execution report `docs/reports/F11-C1.md`; build 0 errors, 770/770 tests, no pending EF changes; status `In review` | AI draft — pending Abdullah/Tech Lead review |
| 2026-11-18 | Bounded security/config remediation implemented on `main` after explicit plan approval (`docs/reports/SECURITY_CONFIG_REMEDIATION_PLAN.md`): tracked configs reduced to empty credential placeholders, dev seed password moved to user-secrets guidance, header-identity fallback removed (D-42), appointment controller role-protected at HTTP layer, single MySQL provider kept (D-44), `AddPayments.Designer.cs` target model synced with the snapshot; docs updated; build 0 errors/0 warnings, 772/772 tests, no pending EF changes; credential rotation still requires owner confirmation. Report `docs/reports/SECURITY_CONFIG_REMEDIATION.md` | AI draft — pending Tech Lead review |
| 2026-11-18 | Bounded closure execution: added `docs/PROJECT_OVERVIEW.md`, configuration guidance and `backend/.env.example`, and `backend/docs/api/API_CATALOG.md`; removed all frontend `X-User-*`/development-identity references and retained central bearer-token attachment. Backend restore/build passed with 0 warnings/0 errors and 788/788 tests. Frontend lint, typecheck, production build and changed API-client tests (27/27) passed. Do **not** mark the full frontend suite green yet: its final result was not observed in this environment (see §9 blocker). | AI execution — closure documentation/status only, not a feature-cycle status change |
| 2026-12-08 | Added the approved Stripe Test Mode Hosted Checkout extension to payments; backend/frontend implementation and API/configuration docs added, backend tests 829/829 and frontend lint/typecheck/build passed; MySQL migration application and a valid signed Stripe Test Mode smoke test remain pending | AI execution — `docs/reports/STRIPE_TEST_CHECKOUT.md`; no F7 cycle status change |
| 2026-12-09 | Implemented D-45 Admin Doctor/Secretary deletion safeguards and the Q-12 addendum requiring Medilog email verification for new Google registrations; targeted backend and frontend regression checks and frontend lint/typecheck/build passed. Full F6/F11 cycles remain in review/incomplete; database and live email/browser verification remain pending. | AI execution — `docs/reports/ACCOUNT_LIFECYCLE_ADDENDA.md` |
