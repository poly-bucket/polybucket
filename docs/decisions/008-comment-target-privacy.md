# ADR-008: Comment target privacy

## Status

Accepted

## Date

2026-12-23

## Context

Comments could be created and read against any target GUID as long as the target row existed. Site-level comment toggles and moderation did not check whether the caller could view the underlying model, collection, or profile. That exposed comment bodies and participation metadata on private content.

## Decision

1. **Shared evaluator** — `ICommentTargetAccessEvaluator` in the Comments feature applies the same view rules as Models, Collections, and Users before any comment read or write that names a target (or loads a comment by id).
2. **Model targets** — Match `GetModelById`: public and published for everyone signed in; unlisted for any signed-in caller with the link; private for author, admin, or moderator; deny soft-deleted models.
3. **Collection targets** — Match `GetCollectionById`: public for any signed-in caller; private for owner only; unlisted without a password for any signed-in caller; password-protected unlisted for owner only (comment routes do not accept a collection password).
4. **Profile targets** — Match `GetUserProfile`: public profiles open to any signed-in caller; private profiles for owner or admin only.
5. **HTTP policy** — Missing targets and targets the caller cannot view return **404** on create, list, statistics, get-by-id, update, delete, report, and reactions so existence is not confirmed.
6. **Moderation** — Staff moderation endpoints (global moderated list, moderate, unmoderate, moderate-all, delete-all for target) are unchanged; those callers already hold moderation roles.

## Alternatives considered

- **Reuse `IModelFileAccessEvaluator`** — Rejected because download policy (anonymous downloads, downloads disabled) must not gate viewing comments.
- **403 on private targets** — Rejected for comment APIs to avoid confirming that a private GUID exists; model GET-by-id keeps its existing 403 behavior separately.

## Consequences

- MCP `add_comment` returns a generic “Target not found” when access is denied.
- Integration and E2E tests cover private models, collections, and profiles.
- Report-target comments remain unsupported (parser accepts `report`; validation still fails at create).