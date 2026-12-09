# Stage 3 app usage and RC walkthrough

Follow the [StudioBench user manual](05-User-Manual/user-manual.md) for the five desktop views and the supported maintenance actions. Use a disposable studio workspace for this checklist.

1. Open **dashboard** and confirm the workspace opens offline. Change the studio name and theme in **settings**, save the profile, and check the sidebar and all five views.
2. Create a client, a project with a due date, and a deliverable. Complete the deliverable and log revisions through the configured limit to confirm the warning appears only after the limit is exceeded.
3. Draft, edit, and issue an invoice. Export its PDF and check the studio details, line totals, and A4 layout. Record a partial payment and then the remaining balance. Confirm the **dashboard** and **invoices** reflect the balance. Use a separate eligible invoice to check **void**.
4. Export a date-filtered revenue CSV. Check date boundaries, the **include voided** option, totals, and that formula-like fixture names are written as text.
5. In **settings → local database**, run the first-launch check, export diagnostics, and inspect the bundle for redacted user paths. Save a database backup, create a second test record, restore the backup, and confirm the first record remains and the second is gone.
6. For Stage 4 GA, also rehearse **enter demo mode → seed demo data → clear demo data → exit demo mode**. Confirm the demo banner and verify your live studio records after exiting.

Record the tested commit, installer hash, Windows version, and checklist results with the [release and deployment runbook](release-and-deployment-stage-3.md).
