# Supplemental equipment foundation

This branch builds on the autocomplete feature branch. Apply the additive `database/2026-12-01-supplemental-site-equipment.sql` only to a controlled test database before exercising the new endpoints. No Parent DB schema or synchronization changes are needed.

## Implemented
- Separate device-type catalog under Administration → General Settings. Existing communication device types remain independent.
- Stable numeric type/device IDs. Renames update current display names; install/remove history preserves the name at the event.
- Case-insensitive unique type names; installed counts and ever-used state.
- Deactivate/reactivate; API and restrictive FK block deleting a type with any current or historical site device.
- List active supplemental devices per site, including devices with inactive types.
- Add device with admin-configured active type and serial only; installation request GUID prevents duplicate retries. Multiple devices of the same type are supported.
- Soft removal with an expected version, retaining history. FK prohibits hard removal of historical devices.
- Typed API and client contracts; admin UI with rename confirmation, disable delete for previously used types.

## Remaining
- Connect the existing Serialized Devices section to supplemental device data in each dashboard tab. Remove Add Blank and add Add Device with inline type selector and serial input. Only supplemental devices have a trash/delete button.
- Persist supplemental IDs/version in replacement entries and tab state. Reuse the existing Swap button; don't add a replacement reason.
- Carry a structured supplemental replacement request into write-up submission. Validate site/device/version and update installed serial plus audit history in the same transaction as successful write-up persistence. Ensure retry safety and preserve old write-ups. Include changes in the existing Site History presentation.
- Verify authorization for admin-only mutations and authorized site operations. The foundation currently follows the existing General Settings controller convention; it does not introduce new authentication.
- Build and test before deployment. Test active/deactivated types, duplicate names, rename, delete unused/used types, repeated add with same GUID, multiple same-type devices, stale-version deletion, and history preservation. Test both themes/modules and poor connectivity once dashboard UI is wired.

Device history rows include the old/new serial, historical device name, actor, timestamp and optional ticket/write-up references. The schema does not seed device names; administrators configure them.
