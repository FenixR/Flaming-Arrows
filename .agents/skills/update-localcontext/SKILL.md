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
   - Ensure both `README.md` and `moddb-page.html` end with a concise **Change Log** summarizing recent releases.
   - Ensure both `README.md` and `moddb-page.html` include the **LLM disclaimer** matching current asset authorship:
     - *Code + assets created/modified by LLM:* `Built with LLM assistance (code and assets) and reviewed/tested by FNXR.`
     - *LLM assets modified by FNXR:* `Built with LLM assistance (code; assets initially LLM-generated and modified by FNXR) and reviewed/tested by FNXR.`
     - *Assets made solely by FNXR:* `Built with LLM assistance (code only; all assets created by FNXR) and reviewed/tested by FNXR.`

2. **ModDB Diff (Read-Only)**
   - Fetch `https://mods.vintagestory.at/flamingarrow` (or ask the user if the link changes/is unavailable) and diff the live version, description, Change Log, and supported game tags against local `moddb-page.html` and `modinfo.json`. Report any drift concisely; never auto-upload.

3. **Public Privacy Audit**
   - Search tracked/public files (`README.md`, `moddb-page.html`, `modinfo.json`, `SPECS.md`, `assets/`, `src/`) for personal real names or emails — public metadata must use `FNXR`.
   - Confirm `docs/` is gitignored and `moddb-page.html` remains at repo root.

4. **Release Zip & Supported Game `Data\Mods` Sync**
   - Verify `Releases/flamingarrow_<version>.zip` exists and is cleanly packaged from `bin\Release` (never raw `vs_package_mod` at repo root, which sweeps `.repowise/`, `graphify-out/`, and `Releases/`). Build it cleanly if missing.
   - For each supported local VS install:
     - `L:\Vintage Story\Vintagestory1.22\Data\Mods`
     - `L:\Vintage Story\VintagestoryPre1.23.0\Data\Mods`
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
