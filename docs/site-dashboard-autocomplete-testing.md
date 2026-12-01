# Site Dashboard autocomplete smoke test

This branch builds on the assignment-reliability hotfix. No additional database schema changes are required for autocomplete. The search index reads active site, address and tower rows from the synchronized SmartGridDb cache, not the Parent DB. The client keeps only an in-memory index (15-minute refresh, 30-second cooldown after a failed fetch). No site index is written to disk.

1. Build API and Client, then start the local API and open Site Dashboard. Verify GET /api/site-dashboard/search-index returns only site ID, site type, address and optional tower ID.
2. Type a single letter, then a longer prefix (G, G32, A). Verify matches narrow, matching characters are highlighted and the list scrolls. Select by mouse and by Down/Up/Enter. Escape dismisses; Enter without selection and the Load button continue to perform the existing manual lookup.
3. Select a tower by name (including a dashed or undashed prefix). Verify its exact tower ID opens the real tower dashboard. Re-select the same tower and verify the existing tab is reused.
4. Verify numeric site IDs, AMS/MR, RX, DACS and IGSD entries where present in the cache. Verify no-match, tab switching, pop-out and ordinary manual search.
5. Test the Light, Dark and Kuipers themes and both Dispatcher and Field Technician modules. Check list readability and scrolling on the laptop display.
6. Disconnect the Parent DB while keeping the API reachable: suggestions should remain available from the synchronized cache. After the index is loaded, interrupt the client network: cached suggestions should still display, although loading a dashboard may be limited by existing connectivity behavior. Restart offline: no persistent index is available, and manual lookup remains unchanged.
7. Restore connectivity. The index refreshes when needed after 15 minutes and retries after a 30-second failure cooldown. New sites appear after parent synchronization and index refresh.

The client currently shows up to 50 matches, with a bounded scrollable viewport. It searches prefixes of site IDs/tower names, not addresses. The index may be stale until cache synchronization and client refresh. Do not deploy until both projects build and runtime tests pass.
