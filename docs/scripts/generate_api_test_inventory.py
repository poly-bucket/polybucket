#!/usr/bin/env python3
"""Generate docs/API_TEST_CHECKLIST_INVENTORY.md from PolyBucket.Api HTTP controllers."""

from __future__ import annotations

import re
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
API = ROOT / "backend/PolyBucket.Api/Features"
TESTS = ROOT / "backend/PolyBucket.Api.Tests/Features"
OUT = ROOT / "docs/API_TEST_CHECKLIST_INVENTORY.md"


def read(path: Path) -> str:
    return path.read_text(errors="ignore")


def main() -> None:
    controller_test_files: dict[str, list[str]] = defaultdict(list)
    integration_files = list(TESTS.rglob("*IntegrationTests.cs"))
    host_test_files: list[Path] = []
    for path in TESTS.rglob("*.cs"):
        if "BaseIntegrationTest" in read(path) and path.name.endswith("Tests.cs"):
            host_test_files.append(path)

    for path in TESTS.rglob("*.cs"):
        rel = str(path.relative_to(TESTS))
        text = read(path)
        for match in re.finditer(r"typeof\((\w+Controller)\)", text):
            if rel not in controller_test_files[match.group(1)]:
                controller_test_files[match.group(1)].append(rel)
        for match in re.finditer(r"new (\w+Controller)\b", text):
            if rel not in controller_test_files[match.group(1)]:
                controller_test_files[match.group(1)].append(rel)
        if path.name.endswith("ControllerTests.cs"):
            stem = path.stem
            ctrl = stem.replace("ControllerTests", "Controller")
            if rel not in controller_test_files[ctrl]:
                controller_test_files[ctrl].append(rel)

    def integration_for(feat: str, action: str, ctrl: str) -> tuple[str, str]:
        action_l = action.lower()
        ctrl_l = ctrl.replace("Controller", "").lower()
        for candidate in integration_files + host_test_files:
            if feat not in candidate.parts:
                continue
            path_l = str(candidate).lower()
            if action_l and action_l in path_l:
                return "Y", str(candidate.relative_to(TESTS))
            if ctrl_l and ctrl_l in path_l:
                return "Y", str(candidate.relative_to(TESTS))
        for candidate in integration_files + host_test_files:
            if feat in candidate.parts and candidate.parent.name == feat:
                return "P", str(candidate.relative_to(TESTS))
        return "—", "—"

    def classify_behavior(paths: list[str]) -> tuple[str, str]:
        if not paths:
            return "—", "—"
        behavioral = False
        smoke = False
        for rel in paths:
            file_path = TESTS / rel
            if not file_path.exists():
                continue
            text = read(file_path)
            if "GetCustomAttribute<ApiControllerAttribute>" in text:
                smoke = True
            if "Mock<" in text or ".WithUser(" in text or "Setup(s =>" in text:
                if "GetCustomAttribute" not in text or "public async Task" in text:
                    behavioral = True
        if behavioral:
            return "Y", "S" if smoke else "—"
        if smoke:
            return "S", "S"
        return "?", "?"

    rows: list[tuple] = []
    for path in sorted(API.rglob("*.cs")):
        if "/Http/" not in str(path).replace("\\", "/"):
            continue
        text = read(path)
        match = re.search(r"public\s+(?:sealed\s+|abstract\s+)?class\s+(\w+Controller)\b", text)
        if not match:
            continue
        ctrl = match.group(1)
        rel_path = path.relative_to(API)
        feat = rel_path.parts[0]
        action = rel_path.parts[1] if len(rel_path.parts) > 1 else ""

        route = ""
        route_match = re.search(r'\[Route\("([^"]+)"\)', text)
        if route_match:
            route = route_match.group(1)

        methods = re.findall(r"\[Http(Get|Post|Put|Patch|Delete)\b", text, re.I)
        methods = list(dict.fromkeys(methods)) or ["?"]

        auth_parts: list[str] = []
        if re.search(r'\[Authorize\(Roles\s*=\s*"Admin"\)\]', text):
            auth_parts.append("Admin role")
        elif "[Authorize]" in text:
            auth_parts.append("JWT")
        fed = re.search(r"RequireFederationEnabled\(FederationGateMode\.(\w+)\)", text)
        if fed:
            auth_parts.append(f"Fed:{fed.group(1)}")
        perm_match = re.search(r"RequirePermission\(([^\]]+)\)", text)
        if perm_match:
            ptxt = re.sub(r"\s+", " ", perm_match.group(1).replace("\n", " "))
            if len(ptxt) > 55:
                ptxt = ptxt[:52] + "..."
            auth_parts.append(f"Perm({ptxt})")
        if not auth_parts:
            auth_parts.append("public*")

        filters: list[str] = []
        filter_map = [
            ("RequireCommentsReadAccessFilter", "comments-read"),
            ("RequireCommentsWriteAccessFilter", "comments-write"),
            ("RequireCollectionsReadAccessFilter", "collections-read"),
            ("RequireCollectionsWriteAccessFilter", "collections-write"),
            ("RequireModelVersioningEnabledFilter", "versioning"),
            ("RequireModelDownloadAuthorizationFilter", "download-policy"),
            ("RequireModelUploadAuthorizationFilter", "upload-policy"),
        ]
        for token, label in filter_map:
            if token in text:
                filters.append(label)

        test_files = controller_test_files.get(ctrl, [])
        beh, smoke = classify_behavior(test_files)
        integ, integ_file = integration_for(feat, action, ctrl)

        rows.append(
            (
                feat,
                action,
                ctrl,
                route,
                "/".join(methods),
                "; ".join(auth_parts),
                ", ".join(filters) or "—",
                beh,
                smoke,
                integ,
                integ_file,
                "; ".join(test_files[:2]) or "—",
            )
        )

    priority: list[tuple[int, tuple]] = []
    for row in rows:
        feat, _action, _ctrl, *_rest = row
        beh, _smoke, integ = row[7], row[8], row[9]
        score = 0
        if integ == "—":
            score += 2
        if beh in ("—", "S", "?"):
            score += 2 if beh == "—" else 1
        if feat in ("ACL", "Federation", "Reports", "Files"):
            score += 3
        if "Perm(" in row[5]:
            score += 1
        if feat == "ACL" and beh == "—":
            score += 5
        priority.append((score, row))
    priority.sort(key=lambda item: (-item[0], item[1][0], item[1][1]))

    lines: list[str] = []
    lines.append("# API test checklist — controller inventory\n\n")
    lines.append(
        "Companion to [`API_TEST_CHECKLIST.md`](API_TEST_CHECKLIST.md). "
        "Regenerate after large API refactors:\n\n"
        "```bash\npython3 docs/scripts/generate_api_test_inventory.py\n```\n\n"
    )
    lines.append("## Legend\n\n")
    lines.append("| Col | Meaning |\n|-----|----------|\n")
    lines.append(
        "| **Beh** | Y = behavioral unit (Moq/service assertions); S = smoke-only; — = none; ? = inconclusive |\n"
    )
    lines.append("| **Smoke** | S = listed in aggregate/route smoke test |\n")
    lines.append(
        "| **Int** | Y = slice-level host test; P = feature-wide only; — = none |\n"
    )
    lines.append("| **Gap** | Agent fills: missing scenarios from gotcha matrix |\n\n")
    lines.append("---\n")

    current_feat: str | None = None
    for row in rows:
        feat = row[0]
        if feat != current_feat:
            current_feat = feat
            lines.append(f"\n## {feat}\n\n")
            lines.append(
                "| Action | Controller | HTTP | Route | Auth / gates | Filters | "
                "Beh | Smoke | Int | Integration test | Unit tests | Gap notes |\n"
            )
            lines.append(
                "|--------|------------|------|-------|--------------|---------|"
                "-----|-------|-----|------------------|------------|----------|\n"
            )
        (
            _feat,
            action,
            ctrl,
            route,
            methods,
            auth,
            filters,
            beh,
            smoke,
            integ,
            integ_file,
            test_paths,
        ) = row
        lines.append(
            f"| {action} | `{ctrl}` | {methods} | `{route}` | {auth} | {filters} | "
            f"{beh} | {smoke} | {integ} | `{integ_file}` | `{test_paths}` | |\n"
        )

    lines.append("\n---\n\n## Suggested work queue (highest gap score)\n\n")
    lines.append("| Rank | Feature | Action | Controller | Beh | Int | Why |\n")
    lines.append("|------|---------|--------|------------|-----|-----|-----|\n")
    rank = 0
    for score, row in priority:
        if score < 3:
            break
        rank += 1
        if rank > 40:
            break
        feat, action, ctrl, *_ = row
        beh, integ = row[7], row[9]
        why: list[str] = []
        if integ == "—":
            why.append("no host test")
        if beh in ("—", "S"):
            why.append("weak unit")
        if feat in ("ACL", "Federation", "Reports", "Files"):
            why.append("high-risk area")
        lines.append(
            f"| {rank} | {feat} | {action} | `{ctrl}` | {beh} | {integ} | {', '.join(why)} |\n"
        )

    OUT.write_text("".join(lines))
    print(f"Wrote {len(rows)} controllers to {OUT.relative_to(ROOT)}")


if __name__ == "__main__":
    main()