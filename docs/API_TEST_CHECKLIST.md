# PolyBucket API test checklist

This document coordinates **multi-agent** work to expand and maintain `backend/PolyBucket.Api.Tests`. It defines what “done” means per endpoint, which system behaviors must be asserted, and how to record progress.

**Companion files**

| File | Purpose |
|------|---------|
| [`API_TEST_CHECKLIST_INVENTORY.md`](API_TEST_CHECKLIST_INVENTORY.md) | Per-controller status (Beh / Int / Gap). Regenerate with `python3 docs/scripts/generate_api_test_inventory.py` after large API changes. |
| [`ENDPOINT_TEST_COVERAGE.md`](ENDPOINT_TEST_COVERAGE.md) | Legacy high-level rollup (may lag the inventory; prefer the inventory for work tracking). |

**Related skills** (for implementers)

- `.cursor/skills/api-feature-structure` — vertical slices under `Features/{Group}/{Action}/`.
- `.cursor/skills/csharp-api-endpoints` — handlers, OpenAPI, DI.

---

## 1. Goals

1. Every HTTP controller under `PolyBucket.Api/Features/**/Http/` has **behavioral** coverage (not only route smoke).
2. Endpoints that depend on **middleware, filters, permissions, or site policy** have **integration** coverage via `BaseIntegrationTest`.
3. Tests document **expected status codes and privacy rules** (401 vs 403 vs 404, DTO sanitization).
4. Multiple agents can work in parallel on **different feature folders** without duplicating effort.

---

## 2. Multi-agent workflow

### 2.1 Claim work

1. Regenerate inventory if the branch touched API routes: `python3 docs/scripts/generate_api_test_inventory.py`.
2. Open [`API_TEST_CHECKLIST_INVENTORY.md`](API_TEST_CHECKLIST_INVENTORY.md) → **Suggested work queue** or a feature section (e.g. `## ACL`).
3. In **Gap notes** for each row you take, add a claim tag: `CLAIM:<agent-or-initials>:<YYYY-MM-DD>` (example: `CLAIM:agent-2:2026-03-25`).
4. Prefer **one feature folder** per agent per PR (`PolyBucket.Api.Tests/Features/Federation/`, etc.).

### 2.2 Implement

1. Mirror API layout: `PolyBucket.Api.Tests/Features/{Feature}/{Action}/`.
2. Follow **Arrange, Act, Assert** in every test.
3. Match existing naming: `{Action}ControllerTests.cs`, `{Action}IntegrationTests.cs`, `{Action}ServiceTests.cs`.
4. Controllers must have a dedicated test class (project rule). One action per controller class in the API.

### 2.3 Complete

1. Update inventory columns **Beh**, **Int**, and **Gap notes** (remove claim tag; list scenarios added).
2. Run API tests locally (see §7).
3. Do **not** commit secrets or real credentials.

### 2.4 Definition of done (per controller row)

| Level | Required |
|-------|----------|
| **Smoke** | Not sufficient alone unless explicitly marked as aggregate-only in Gap notes. |
| **Behavioral unit** | Moq’d dependencies; asserts status + meaningful result payload or service invocation. Use `ControllerTestExtensions.WithUser` / `WithPermissionClaims`. |
| **Service / handler** | Add when branching lives in Domain (complex ACL, federation, sanitization). |
| **Integration** | Required if any of §4.2 “host-only” gates apply. Uses `[Collection("TestCollection")]` and `BaseIntegrationTest`. |
| **Gap notes** | List which §5 scenario IDs are covered; reference test method names if helpful. |

---

## 3. Test types and what they prove

| Type | Location / base class | Proves |
|------|------------------------|--------|
| **Smoke** | `*ControllerTests` with `GetCustomAttribute<ApiControllerAttribute>` only | Type is wired with route metadata. |
| **Behavioral unit** | `*ControllerTests` with Moq | Controller action mapping, validation branches, claim-dependent controller code. |
| **Service / handler** | `*ServiceTests`, `*HandlerTests`, `*RepositoryTests` | Domain rules without HTTP pipeline. |
| **Integration** | `*IntegrationTests` : `BaseIntegrationTest` | Real pipeline: auth, filters, middleware, EF, storage test doubles, policy caches. |

**Shared helpers**

| Helper | Use |
|--------|-----|
| `PolyBucket.Api.Tests.Testing.ControllerTestExtensions` | `.WithUser()`, `.WithPermissionClaims()` |
| `ControllerTestExtensions` / `MediatorTestExtensions` | See existing feature tests |
| `NotificationControllerTestContext`, `PluginManagerTestHelper` | Plugins / notifications |
| `TestCollectionFixture` + `ResetStateAsync()` | Integration isolation |

---

## 4. System behaviors every checklist must consider

When filling **Gap notes** for a controller, tick applicable **scenario categories** from §5. Also note which **gates** from §4.2 apply.

### 4.1 Caller dimensions

| ID | Dimension | Examples |
|----|-----------|----------|
| C1 | Anonymous | No `Authorization` header |
| C2 | Authenticated user | Bearer JWT via `GetAuthToken` / `TestJwtTokens` |
| C3 | Admin / moderator | Role + **permission constants** (see `PermissionConstants`) |
| C4 | Extra-granted permission | User with non-default permission on role (`UpdateUserAsAdminIntegrationTests` pattern) |
| C5 | Resource owner vs other user | Model/collection/comment author |
| C6 | Banned / unverified email | Login and write paths |
| C7 | Impersonation active | `ImpersonationClaims` on token; `/api/auth/me` shows impersonator |
| C8 | Federation peer token | Bearer peer JWT on catalog / handshake / catalog-file |

### 4.2 Host-only gates (integration required)

These do **not** run in plain Moq controller tests:

| Gate | Source | Typical failure |
|------|--------|-----------------|
| G1 | `RequirePermissionAttribute` | 401 no user id; 403 `ForbidResult` |
| G2 | `RequireFederationEnabledFilter` | 403 disabled; **503** peer identity incomplete (`FederationGateMode.Peer`) |
| G3 | `RequireCommentsRead/WriteAccessFilter` | 403 ProblemDetails “Comments disabled” |
| G4 | `RequireCollectionsRead/WriteAccessFilter` | 403 “Collections unavailable” |
| G5 | `RequireModelVersioningEnabledFilter` | 403 “Versioning disabled” |
| G6 | `RequireModelDownloadAuthorizationFilter` | 403 downloads off; 401 anon when disallowed; `MODEL_DOWNLOAD` permission |
| G7 | `RequireModelUploadAuthorizationFilter` | Upload / create model when policy requires login |
| G8 | `PrivateSiteAccessMiddleware` | 401 + `PrivateSiteAccessMiddleware.MarkerHeader` on protected GET |
| G9 | `PrivateSiteFilesAccessMiddleware` | 401 for anonymous `/files/...` when site is private |
| G10 | `ImpersonationGuardMiddleware` + `ImpersonationRestrictedPaths` | Block export, delete account, 2FA, password, session revoke, OAuth while impersonating |

**Federation gate modes** (read controller attribute):

| Mode | Behavior when federation disabled |
|------|-------------------------------------|
| `Peer` / `Mutation` | Blocked (403) unless identity incomplete (503 on Peer) |
| `AdminRead` | Admin UI read may still run (`GetStagedFederatedModels`) |

**Private site allowlist** (`PrivateSiteAccessEvaluator.AllowlistedPrefixes`): includes `/api/auth`, `/api/systemsetup`, theme endpoints, select federation peer paths, `/health`, OpenAPI. Anonymous must reach these when the site is private.

### 4.3 Site settings and policy caches

Integration tests must **mutate data** then call **`Invalidate()`** on the relevant policy service (see existing tests).

| Setting / policy | Interface (examples) | Affects |
|------------------|----------------------|---------|
| `AllowPublicBrowsing` | `ISitePrivacyState` | Anonymous API + files access |
| `AllowUserRegistration` | `SystemSetup` | Register → 403 |
| Model downloads | `ISiteModelDownloadPolicy` | Download routes |
| Comments / collections | `ISiteModelFeaturePolicy` | Comment and collection controllers |
| Versioning | `ISiteModelVersioningPolicy` | Version CRUD |
| Federation | `ISiteFederationPolicy` | Federation controllers |

### 4.4 Authorization semantics

| Situation | Expected |
|-----------|----------|
| No or invalid JWT on `[Authorize]` | 401 |
| JWT present, missing permission (`RequirePermission`) | 403 |
| `RequirePermission(Any, OWN, ANY)` | Owner with OWN on own resource; stranger with ANY; negative: stranger with only OWN on others’ resource |
| `RequirePermission(All, …)` | Must hold all listed permissions |
| Service-layer privacy | Often **404** or empty payload for hidden resources (not 403 with leak) — confirm per feature |

### 4.5 Resource state matrix (models, collections, moderation)

| State | Who sees what (verify per endpoint) |
|-------|-------------------------------------|
| Public + approved | World / anon (if site public) |
| Private | Owner, moderators, `MODEL_VIEW_PRIVATE` |
| Unlisted | Link holders; collection password flows |
| Pending moderation | Owner & moderators; others → hidden / 404 |
| Rejected | Moderation queues; author visibility per spec |

**Collections:** password hash never in JSON; owner bypasses password; wrong password fails (`CollectionPasswordProtectionTests`, `GetCollectionByIdSanitizationTests`).

### 4.6 Input validation

| Pattern | Assert |
|---------|--------|
| Pagination `page` / `pageSize` invalid | 400; service not called |
| Report/analytics date range `from > to` | 400 |
| Top-N limits (0, 101, etc.) | 400 |
| Missing body / invalid enum query | 400 |
| Malformed route id | 400 vs 404 per binder |

### 4.7 Side effects and security

| Behavior | Assert |
|----------|--------|
| Register / login responses | No verification or reset **secrets** in body (`RequestSecurityIntegrationTests`) |
| Notifications + email | Outbox row + idempotency key (`notification:{id}`) |
| Mark notification read | Cannot mark another user’s (404) |
| Like / follow spam | Idempotent or single notification (`NotificationsIntegrationTests`) |
| DTO sanitization | No password hashes, internal-only fields on public DTOs |

### 4.8 Files and downloads

| Route class | Notes |
|-------------|-------|
| `/api/models/.../download` | G6 + model access + site policy |
| `/api/files/...` stream | G8/G9; storage integration often required for bytes |
| Federation catalog file | Peer token; private/federated models → 404 |

---

## 5. Scenario checklist template (copy into Gap notes)

For each controller, mark scenarios covered in tests. Use IDs from §4.1–§4.8.

**Minimal template**

```text
CLAIM:… 
Auth: C1,C2,C3 | Gates: G1,G6 | States: pending,owner | Errors: 401,403,404 | Side: none
Tests: GetFoo_Unauthorized_Returns401; GetFoo_PendingModel_ReturnsNotFound (integration)
```

**High-risk endpoints** (ACL mutate, federation peer, reports resolve, grant/revoke permission) should include **both** unit and integration rows before marking complete.

---

## 6. Feature priorities (aligned with inventory queue)

Work in this order unless a PR is already scoped narrower:

1. **ACL** — Nine controllers lack behavioral tests; **no** integration tests. Grant/revoke permissions, role delete/update, assign permissions to role.
2. **Federation** — Strong unit coverage; **no** `BaseIntegrationTest` peer/admin flows.
3. **Reports** — No integration; analytics controllers `GetTopReportedComments`, `GetTopReportedUsers`, `GetModeratorReportActivity` lack unit tests.
4. **Files** — Streaming/download integration with storage test host.
5. **Users / Models** — Extend host tests for list/profile/admin and download/preview/delete-all.
6. **Email / Filaments / ThemeManagement / Printers / Admin** — Add integration where policies apply.

**Already strong (maintain on change):** Comments (per-slice integration), Plugins, SystemSettings, Search, Authentication (2FA host tests), Notifications (`NotificationsIntegrationTests`).

---

## 7. Running tests

```bash
dotnet restore PolyBucket.sln

# Full API suite (CI parity)
dotnet test backend/PolyBucket.Api.Tests/PolyBucket.Api.Tests.csproj \
  -c Release \
  --settings backend/PolyBucket.Api.Tests/polybucket.tests.runsettings

# Single feature
dotnet test backend/PolyBucket.Api.Tests/PolyBucket.Api.Tests.csproj \
  --filter "FullyQualifiedName~PolyBucket.Api.Tests.Features.ACL"

# Coverage (optional)
dotnet test backend/PolyBucket.Api.Tests/PolyBucket.Api.Tests.csproj \
  --collect:"XPlat Code Coverage" \
  --results-directory ./TestResults
```

CI: `.github/workflows/docker-build.yml` (`test-api` job).

---

## 8. Implementation patterns

### 8.1 Behavioral controller test

```csharp
[Fact(DisplayName = "When the caller has no user id, GetFoo returns Unauthorized.")]
public async Task GetFoo_NoUser_ReturnsUnauthorized()
{
    // Arrange
    var service = new Mock<IFooService>();
    var controller = new FooController(service.Object).WithUser(null);

    // Act
    var result = await controller.GetFoo(CancellationToken.None);

    // Assert
    result.Result.ShouldBeOfType<UnauthorizedResult>();
}
```

### 8.2 Integration test skeleton

```csharp
[Collection("TestCollection")]
public class FooIntegrationTests : BaseIntegrationTest
{
    public FooIntegrationTests(TestCollectionFixture testFixture) : base(testFixture) { }

    [Fact(DisplayName = "When …, GET /api/foo returns …")]
    public async Task Foo_Scenario_ExpectedStatus()
    {
        // Arrange
        await ResetStateAsync();
        var client = Factory.CreateClient();
        // … auth, seed data, policy Invalidate()

        // Act
        var response = await client.GetAsync("/api/foo");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
}
```

### 8.3 When to add service tests

Add when logic exceeds controller passthrough: federation handshake state, sanitization handlers, permission checks with DB shapes, search scoring. Prefer testing the **service** used by the controller if the controller is thin.

### 8.4 OpenAPI / documentation

Project rule: endpoints should be documented. When adding controllers, ensure OpenAPI attributes match behavior tests assert.

---

## 9. Inventory columns (for agents updating the markdown)

| Column | Update when |
|--------|-------------|
| **Beh** | Y after behavioral unit/service tests merged |
| **Smoke** | S only if aggregate smoke remains the sole coverage (discourage) |
| **Int** | Y after slice-specific integration; P if only covered by feature-wide test — then add Gap note naming which test |
| **Gap notes** | Scenario IDs; claim tag; follow-up |

After API renames, run `python3 docs/scripts/generate_api_test_inventory.py` and re-apply manual Gap notes from git history if needed.

The inventory scanner matches test files that reference a controller via `typeof(...)`, `new ...Controller`, or a matching `*ControllerTests.cs` filename (including **cross-action** files such as `Reports/GetReportAnalytics/Http/GetReportAnalyticsControllerTests.cs`). Always confirm **Gap notes** against actual test methods before claiming a row is complete.

---

## 10. Aggregate smoke tests (do not mistake for coverage)

These list many controllers but only check attributes/routes. Inventory may show **Smoke = S**; behavioral work still required:

| File | Feature |
|------|---------|
| `ModelsControllerTests` | Models |
| `CommentsControllerTests` | Comments |
| `CollectionsControllerTests` | Collections (also has integration) |
| `PluginsControllerTests` | Plugins |
| `SystemSettingsControllerTests` | SystemSettings |
| `AuthenticationControllerTests` | Authentication |
| `UsersControllerTests` | Users (only `GetUserById` in MemberData — expand or add per-slice tests) |
| `Reports/*ControllerTests` (root) | Reports smoke duplicates |

---

## 11. Reference map (code locations)

| Concern | Location |
|---------|----------|
| Permissions | `PolyBucket.Api/Features/ACL/Authorization/RequirePermissionAttribute.cs`, `PermissionConstants` |
| Federation filter | `PolyBucket.Api/Features/Federation/Http/RequireFederationEnabledFilter.cs` |
| Private site | `PolyBucket.Api/Middleware/PrivateSiteAccessMiddleware.cs`, `PrivateSiteAccessEvaluator.cs` |
| Impersonation | `ImpersonationRestrictedPaths.cs`, `ImpersonationGuardMiddleware.cs` |
| Feature filters | `PolyBucket.Api/Features/*/Http/Require*Filter.cs` |
| Integration base | `PolyBucket.Api.Tests/BaseIntegrationTest.cs` |

---

## 12. Per-controller inventory

All controllers: **[`API_TEST_CHECKLIST_INVENTORY.md`](API_TEST_CHECKLIST_INVENTORY.md)**.

Update that file’s **Gap notes** and status columns as work completes so the next agent can continue without re-auditing the repo.