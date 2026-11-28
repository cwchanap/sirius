# Station Outside polish

## Intent

Polish the four visual defects recorded in `VERIFICATION.md` and play-test the station on the current machine. Keep PR #46 open and draft.

## Scope and approach

Use the existing graybox materials and runtime-built world: investigate the portal's flat horizon, grass beside the parcels dock and on the warehouse floor, and exposed wagon axles. Correct each locally where feasible rather than changing the whole world's fog or camera range. Preserve the approved v9 layout, terrain and collision contracts, routes, encounters, wagon movement and seeded scatter. No new art, audio, interior, boss, save system or tracked play-test harness.

Use the existing Godot checks and captures plus a disposable isolated copy for a live graphical run with ordinary time and OS-level input. Record the actual input method, frame rate, starting state, route and any setup or teleportation. Software-Vulkan captures show what this machine renders; they are not evidence of Metal shading, physical input or human comfort.

## Acceptance

Before and after images and targeted regression checks cover the changed locations; the existing unit and in-engine suites protect routes and physics. Document any defect that cannot be corrected without breaking the scope or verified on this machine. Preserve the existing modified, untracked and ignored files.
