# Contributing to The Valley

This repository is in pre-production. Contributions should keep the project easy to open, review, and extend without implying that unfinished systems are already playable.

## Before changing anything

1. Read the relevant section of the root [README](../README.md).
2. Check the matching design or technical note in this folder before changing a system.
3. Open the project with the Unity version recorded in `ProjectSettings/ProjectVersion.txt`.
4. Keep a change focused: one feature, fix, or documentation improvement per pull request.

## Unity project conventions

- Keep runtime C# under `Assets/_Project/Scripts` and editor-only tooling under `Assets/_Project/Editor`.
- Use the existing `BuildingGame.<Module>` namespace convention.
- Put tunable gameplay values in `GameConstants.cs` rather than scattering literals through scripts.
- Keep layer, tool, recipe, and contract definitions data-driven with ScriptableObjects.
- Preserve Unity `.meta` files. They contain asset identity information and belong in version control.
- Put large binary assets such as FBX files, textures, and audio through the repository's Git LFS policy.

## Keep module boundaries clear

The project separates building, tools, field interaction, economy, contracts, cooking, progression, electrical systems, and UI. Prefer small interfaces and data contracts over direct dependencies between unrelated systems.

For example, the electrical workflow should communicate its result to a build section through the established wiring/build boundary; construction code should not need to own the internal simulation of every electrical component.

Before introducing a new manager or cross-system reference, check whether an existing module already owns that responsibility.

## Generated scenes and assets

Some editor menu commands regenerate scenes. In particular, the greybox yard builder replaces the generated yard scene. Before running a scene builder:

- Commit or back up any hand-edited scene work.
- Keep custom geometry in a separate scene or prefab when practical.
- Review the resulting scene and asset changes before committing them.

Do not commit temporary build output, local editor caches, or machine-specific settings.

## Verification checklist

For a code change, record what was actually checked:

- [ ] Project opens in the pinned Unity editor version.
- [ ] Relevant scripts compile without new errors.
- [ ] The affected scene or workflow was tested in Play Mode.
- [ ] Existing save data and serialized scene references remain compatible, where applicable.
- [ ] New or changed assets include their Unity `.meta` files.

If a check could not be run, say so in the pull request instead of implying it passed.

For documentation-only changes, check links, paths, command names, and Unity menu labels against the current repository.

## Pull request description

Include:

- **Purpose:** the problem or missing information being addressed.
- **Changes:** the main files or systems affected.
- **Verification:** the editor version and checks actually performed.
- **Limitations:** anything that still needs a Unity Editor or runtime check.

Keep the pull request focused and avoid bundling unrelated cleanup with a feature.
