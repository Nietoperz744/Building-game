# Static code audit

Audit branch: `maintenance/code-audit-cleanup`

This is a static review of the C# source and Unity project configuration. The project is still a pre-production greybox/skeleton; this is not a claim that the full game loop is implemented or that the project has been runtime-tested.

## Fixes committed

- **Interaction focus:** target stickiness now only applies while the previous interactable is still hit by the camera ray. Looking away or finding no target clears the prompt instead of leaving a stale target selected.
- **Menu resilience:** optional UI Toolkit buttons are checked before event handlers are attached, so a partially edited UXML does not throw during menu startup.
- **Input lifecycle:** queued jump/tool-slot presses are cleared when the input component is disabled, and the driver consumes one-shot input when gameplay input is locked.
- **Breaker capacity:** circuits beyond the configured number of panel slots cannot be energised, even when supply capacity remains.
- **Electrical circuit setup:** circuits created with `AddComponent` and configured afterwards are now registered with their breaker panel. Cable-run changes are observed by the circuit, and subscriptions are cleaned up when it is destroyed or reconfigured.
- **Calendar:** a season now advances after a complete seven-day cycle rather than when the day counter first reaches seven (which shortened the first season to six days).
- **Cable spline safety:** sampling count is clamped before division, preventing invalid inspector values from producing divide-by-zero/invalid route samples.
- **Overgrowth tool tiers:** clearing tools now match the level ranges documented on the patch component: axe (1–3), hand/circular saw (4–6), chainsaw (7–8), and machinery (9–10). Patch work is clamped to a positive requirement in the editor.

## Validation limits

- No Unity Editor/player execution or C# compilation was available during this remote source review.
- No automated test suite was present in the inspected project tree.
- The changes therefore need a Unity 6000.6.x compile and a short Play Mode smoke test before being treated as runtime-verified.

## Suggested smoke test

1. Open with Unity 6000.6.12f1, allow package import, and check the Console for compile errors.
2. Run **Building Game → Build Game Scenes**, then enter Play Mode from the menu.
3. Look at an interactable, look away, and confirm the prompt clears; repeat while moving between two nearby interactables.
4. Complete a cable run and confirm the circuit appears on the breaker panel and can be energised only within the configured slot count.
5. Advance the calendar through seven days and confirm the season changes on the next day rollover.
6. Verify each overgrowth range accepts only its intended tool tier.
