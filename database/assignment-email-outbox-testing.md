# Assignment email outbox rollout

1. Apply `2026-12-01-daily-assignment-email-outbox.sql` to the intended SmartGridDb (receipt migrations must already be installed).
2. The queue is disabled by default. Existing synchronous assignment email behavior remains in effect until enabled. Enable via environment variable `AssignmentEmailQueue__Enabled=true` or API configuration `AssignmentEmailQueue:Enabled`. Restart API after changing it. Enable on exactly one API instance per database. Do not enable a local development worker on a database used by an enabled production worker. Prefer a separate test DB and test email recipient.
3. Rebuild API and client. Publish a controlled test route. The publish response should say Queued and the technician list should update without waiting for SMTP. Query:

```sql
SELECT id, request_id, work_date, status, created_at_utc,
       claimed_at_utc, completed_at_utc, email_log_id, result_message
FROM daily_assignment_email_outbox ORDER BY id DESC LIMIT 10;
```

4. Verify Sent (or DryRun/Skipped according to existing settings) and matching email log. Publish again with a changed route; verify Modified(n) subject and route contents. Replay the exact request ID and verify the original version and no additional outbox row.
5. On an isolated test environment, simulate SMTP failure. Publication should succeed and outbox should show NeedsReview; the worker does not automatically resend uncertain SMTP deliveries. Verify a later queued message is still processed.
6. Verify pending Queued rows survive restart. Sending rows abandoned for ten minutes are marked NeedsReview, not resent. Review the corresponding email logs before any manual resend.
7. Empty route publication remains email-free. Rollover email and write-up email continue using their existing paths.

No production deployment or database migration is performed by committing this script. Full email payloads are retained for audit/reconciliation; restrict access like other ticket/email tables and establish an appropriate retention policy. The queue is designed for one enabled worker per database; distinct concurrent publication requests and Clear List are not covered by same-request idempotency.
