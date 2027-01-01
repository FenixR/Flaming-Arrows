---
name: update-localcontext
description: Project-only /update-context steps for FlamingArrow (Vintage Story mod) — doc/version/changelog sync, LLM disclaimer, privacy audit, release zip & game Data\Mods sync, ModDB diff, ManualTesting.md updates, and reminders.
---

# FlamingArrow — Local Context Update Steps

Run during `/update-context` Step 20 before committing `chore/update-context`. Do not duplicate global `/update-context` steps here.

**ModDB URL:** `https://mods.vintagestory.at/flamingarrow` (if missing in a new project, ask the user for it before running the diff).

## Steps

1. **Public Doc, Version, Change Log & LLM Disclaimer Sync**
   - Verify `modinfo.json`, `README.md`, and `moddb-page.html` agree on: version, `RainExtinguishThreshold`, unit test count, and Survival Handbook section.
   - **Change Log updates on every merge to `dev`:** Ensure both `README.md` and `moddb-page.html` end with an updated, concise **Change Log** summarizing recent releases/unreleased changes (keep `moddb-page.html` strictly non-technical and player-facing).
   - **Squash unreleased versions:** When preparing a public release after one or more local-only/unpushed/untagged versions, squash all unreleased entries since the last published tag into the single release entry so public notes match actual tagged releases.
   - **Per-version `moddb/changelogs/v<version>.html` (gitignored):** Write a standalone ready-to-paste `moddb/changelogs/v<version>.html` matching the squashed release entry of `moddb-page.html` (`moddb/changelogs/` is gitignored).
   - Ensure both `README.md` and `moddb-page.html` include the **LLM disclaimer** matching current asset authorship:
     - *Code + assets created/modified by LLM:* `Built with LLM assistance (code and assets) and reviewed/tested by FNXR.`
     - *LLM assets modified by FNXR:* `Built with LLM assistance (code; assets initially LLM-generated and modified by FNXR) and reviewed/tested by FNXR.`
     - *Assets made solely by FNXR:* `Built with LLM assistance (code only; all assets created by FNXR) and reviewed/tested by FNXR.`
   - **Full `SPECS.md` Audit (on every merge to `dev`):** Check every section of `SPECS.md` (header/version, stack, requirements/`BR-*`, known pitfalls, changelog) against the full codebase — not just the latest feature — and report/apply any drift via the `specs` skill before closing out. Never silently edit `SPECS.md` without user approval.

2. **ModDB Diff (Read-Only)**
   - Fetch the live ModDB page directly via `Invoke-WebRequest -Uri 'https://mods.vintagestory.at/flamingarrow' -UseBasicParsing -TimeoutSec 15` and save to `temp/moddb-live.html` (UTF-8 no-BOM). Only fall back to `search_web` (`flamingarrow`, domain `mods.vintagestory.at`) if HTTP fails.
   - Extract the live version, description, Change Log, and supported game tags from `temp/moddb-live.html` and diff against local `moddb-page.html` and `modinfo.json`. Report any drift concisely; never auto-upload.

3. **Public Privacy, ToS & Leak Audit**
   - Search tracked/public files (`README.md`, `moddb-page.html`, `modinfo.json`, `SPECS.md`, `assets/`, `src/`) for:
     - Personal real names or emails (public metadata must use `FNXR` and noreply email).
     - Hardcoded local drive paths (e.g., `L:\`, `S:\`).
     - Internal/personal workflow tool names (`ub-mode`, `crapper`, `dryer`, `mutator`, `serena`, `obsidian`, `caveman`, `ponytail`).
     - Redistributed game binaries (`VintagestoryAPI.dll`, `Vintagestory*.exe`), vanilla assets, or raw decompiled code.
   - Confirm `docs/` and `moddb/changelogs/` are gitignored and `moddb-page.html` remains at repo root.

4. **Release Zip & Supported Game `Data\Mods` Sync**
   - Verify `Releases/flamingarrow_<version>.zip` exists and is cleanly packaged from `bin\Release` (never raw `vs_package_mod` at repo root, which sweeps `.repowise/`, `graphify-out/`, and `Releases/`). Build it cleanly if missing.
   - For each supported local VS install:
     - `L:\Vintage Story\Vintagestory1.22\Data\Mods`
     - `L:\Vintage Story\VintageStory1.23\Data\Mods`
     Ensure `Data\Mods` exists, remove older `flamingarrow_*.zip` / `flamingarrow_*.zipdisabled` files, and copy `Releases/flamingarrow_<version>.zip`.

5. **GitHub Configuration & Security Check (Read-Only)**
   - Run read-only `gh api` checks against `FenixR/Flaming-Arrows` (gracefully warn if `gh` is unavailable or unauthenticated):
     - Confirm `visibility: "public"`, `default_branch: "main"`, `topics` non-empty, `delete_branch_on_merge: true`, and `allow_merge_commit: true`.
     - Confirm `security_and_analysis` has `secret_scanning`, `secret_scanning_push_protection`, and `dependabot_security_updates` set to `enabled`.
     - Confirm `vulnerability-alerts` returns `204`, `private-vulnerability-reporting` returns `enabled: true`, and an active ruleset targets `~DEFAULT_BRANCH` (flag duplicate rulesets).
     - Confirm `SECURITY.md`, `.github/dependabot.yml`, and `.github/workflows/ci.yml` exist in the repo.
   - Report any drift concisely; never mutate GitHub settings during `/update-context`.

6. **Manual Testing In-Place Update**
   - When `modinfo.json` version changes or features are modified, update `ManualTesting.md` in place: add checks for new behavior and mark touched items for re-verification.

7. **Read-Only Reminders**
   - Flag pending ModDB upload (if local version > live ModDB version).
   - List any pending `_notes/handoff-*.md` files.
   - Flag stale remote `origin/release/*` branches for manual deletion (`git_guard.py` blocks ref deletion).
