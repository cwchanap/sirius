# Station Outside Polish Implementation Plan

> **For agentic workers:** Execute inline task-by-task with the existing test and capture workflows; do not add a tracked test harness.

**Goal:** Correct the recorded station graybox defects and exercise the station in a live graphical session on this machine.

**Architecture:** Preserve the approved runtime-built map and its existing physics. Diagnose each artifact against real captures, make local visual-only changes with regression checks, and run the game in an isolated copy so existing user files and Godot imports are untouched.

**Tech Stack:** Godot 4.6.2 Mono, C#/.NET 8, gdUnit4Net, software Vulkan/X11.

**Spec:** `docs/superpowers/specs/2026-11-28-station-polish-design.md`

## Global Constraints

- Preserve v9 map topology, collision, wagon motion, seeded random streams and progression.
- Do not globally increase fog or camera distance just to hide the portal horizon.
- Preserve existing modified, untracked and ignored files; use disposable copies for builds and play tests.
- No tracked test harness or new art/audio assets; keep PR #46 open and draft.
- Describe injected versus physical input, software versus Metal, and any placed player state accurately.

## Review Focus

- New paving must follow sloped mesh ground, remain visual only, and keep the dock route clear.
- Warehouse paving must not block either doorway or the bank stair.
- New wagon supports must follow the separate turning axle sets without interfering with wheels, collisions or re-arm.
- A horizon remedy must not obscure reachable geometry or alter other regions' camera/fog behavior.
- Live input, frame rate and any teleport/setup must not be confused with physical-input or reference-host evidence.

### Task 1: Baseline and live play-test

**Files:** Existing Godot project and `tools/review_map.gd`; disposable copy under `/tmp/opencode`.

- [x] Record the source identity and protected-file baseline. Run or cite the existing clean baseline tests.
- [x] Run the actual game at ordinary speed with graphical output and OS input; use an explicitly recorded station-entry setup if needed.
- [x] Record route, screenshots, actual timing, input delivery and blockers; do not claim a physical or Metal session.

### Task 2: Station ground polish

**Files:** `scripts/StationOutside.cs`, `scripts/IntegrationCheck.cs`; existing station unit tests.

- [x] Diagnose the dock and warehouse patches against their actual geometry and terrain heights.
- [x] Add focused in-engine coverage for the needed visible, ground-following, non-colliding surfaces; run it and observe the expected failure.
- [x] Add only the required local surfaces; rerun the checks and capture the affected views.
- [x] Run station route and collision regressions.

### Task 3: Wagon undercarriage

**Files:** `scripts/Maze.cs`, `scripts/IntegrationCheck.cs`, `scripts/Traps.cs` (read-only unless required).

- [x] Add a failing in-engine check for axle-to-chassis supports and their position on the actual movable axle sets.
- [ ] Add minimal supports without altering wheel, axle, collision or trap behavior; rerun the check and inspect parked and moving views.
- [x] Run the existing wagon motion, rail contact and reset checks.

### Task 4: Portal horizon

**Files:** `scripts/StationOutside.cs`, `scripts/World.cs`, `scripts/Game.cs` or shaders only if diagnosis requires; existing world and in-engine checks.

- [x] Reproduce the break at the actual gameplay camera distance and identify its cause by comparison.
- [ ] If a local non-obstructive fix exists, add a failing regression check, implement it and verify the portal and surrounding views.
- [ ] Otherwise record the specific blocker rather than globally changing draw distance or obscuring the playable world.

### Task 5: Final verification and handoff

**Files:** `VERIFICATION.md`, `PLAN.md` and relevant station plan documentation.

- [ ] Run the full unit and headless in-engine suites plus relevant existing E2E coverage in an isolated copy; compare before/after captures. Unit and all three headless languages passed; standard E2E timed out on startup, while a diagnostic with only the launch timeout raised passed 4/4.
- [ ] Repeat the live graphical test where practical, inspect the whole diff, and document evidence and unverified items.
- [ ] Verify protected files and index status, then update the existing draft PR without force if the work is ready.
