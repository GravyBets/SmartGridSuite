# Serialized device end-to-end testing

Use an isolated test database and test ticket. Apply the existing supplemental equipment schema if not already installed; this change needs no new migration. Rebuild both API and Client.

1. In Administration → General Settings → Serialized Device Types, create active types; verify inactive types are unavailable in Add Device. Check that all six buttons are 84×34 and Delete uses danger style. Do not delete a used type.
2. Open a test site and click Add Device. Verify a New Device card appears in Replacement Entries, not in installed devices. Select a type and enter a serial; missing fields must block submission. Submit the test write-up and verify the Installed line, persisted serial, ticket/write-up-linked audit record and removal of the pending card. Reopen the site and verify isolation from other sites.
2a. Test Save w/o Submitting: No must leave the card unchanged; Yes must save only the equipment and audit history, remove the pending card and omit it from the next write-up. Test the same request after an interrupted response; it must not create a second device.
3. Add two devices of the same type. Check each has a separate Swap and delete action; existing Parent DB devices never get a delete action. Resize the window and add enough devices to exercise automatic vertical scrolling.
4. Rename/deactivate a type in Administration; reopen Equipment. Existing cards remain visible and swappable, with the new display name; inactive types cannot be selected for new devices.
5. Swap a supplemental device, record Found/Left serials, and submit the write-up. Verify the installed serial is unchanged until successful submission and changes afterward. Check Site History and supplemental_equipment_history for one Swapped record with the old/new serial, ticket and write-up IDs. Verify no automatic Parent DB correction flag is added for an SGS-only swap.
6. Click Bad From Stock from a swap (choose communication type first where applicable). Enter one or more defective stock serials; verify the actual replacement remains separate. On submission, only its working Left Serial becomes the installed serial. Stock-only entries must never update the installed serial.
7. Switch between two sites with replacement entries; verify each retains its own entries and device IDs/versions. Delete a supplemental device without a pending swap and confirm its audit history remains. A used type remains protected even after all its devices are removed.
8. On an isolated test environment, interrupt a write-up response after commit; retry the saved pending submission with the same ClientSubmissionId. Verify no duplicate history or serial update. If another user changes a device version before the first submission, expect a conflict and rollback of both the write-up and the swap.
9. Verify Lineman cannot add/remove/swap supplemental devices. Server-side authorization beyond the existing controller convention still needs review. Test Dispatcher and Field Technician, all themes and poor connectivity.

Read-only verification:
```sql
SELECT id, site_id, device_type_id, serial_number, is_active, version
FROM supplemental_site_equipment WHERE site_id = 'TEST_SITE' ORDER BY id;

SELECT h.id, h.device_id, h.event_type, h.device_name_snapshot,
       h.old_serial_number, h.new_serial_number, h.ticket_id, h.writeup_id,
       h.changed_at_utc
FROM supplemental_equipment_history h
JOIN supplemental_site_equipment d ON d.id = h.device_id
WHERE d.site_id = 'TEST_SITE' ORDER BY h.id DESC;
```

Add Blank is intentionally retained until Bad From Stock and Add Device are runtime-verified. Pending installation cards preserve type, serial and request ID across ordinary dashboard tab switches. Standalone saves with uncertain outcomes retain their request IDs within the dashboard instance and block write-up submission until resolved. Confirmed write-up retry payloads include installations. Closing the app before an unconfirmed standalone save is reconciled is not covered by persistent standalone request recovery. Existing confirmed write-up retries persist the structured swap payload in the local draft. No production deployment or SQL execution has been performed.
