# Friend editor tools

The editor settings page configures the iOS friend access reason and validates the generated plist entry. Review changes before applying them. Invalid or conflicting values remain visible and prevent the build until corrected.


The named actions are **Preview reason changes**, **Apply access reason**, and **Discard unapplied reason**.

The simulation page holds developer controls in Play mode: reset the session, complete pending callbacks, or recheck permission on resume. Debug already supplies friend loading, paging, refresh, access, and add-friend actions. Player-facing permission and friend screens use Platform stand-ins. Permission answers change the same persisted scenario as the settings page.

CLI action `friend.simulation.set` accepts optional `scenario` with `operation: "Set"` by default; `Reset`, `Complete`, and `Resume` require Play mode and no scenario field. An empty input reports the scenario. Create a preview and apply through Core's mutation transaction; stale revisions fail before changing the fixture. See the [main README](../README.md).

Friends access uses Platform's typed Friends permission form. Android keeps the captured white Play Games card in either theme, with the current simulated player, scrolling explanation, Allow and Deny. iOS uses the captured Game Center title with the applied usage reason. Answers, Android Back and lifetime cancellation retain their existing results.

System prompts use the shared iOS 26 card; the older Game Center capture supplies wording only. The Android player finder uses the captured search field and empty state. Profile and iOS invitation contents are minimal stand-ins; they do not contact real players.
