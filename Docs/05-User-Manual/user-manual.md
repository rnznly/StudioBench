# StudioBench user manual

StudioBench keeps clients, projects, invoices, and payments in an offline Windows workspace.

## Install and open

1. On Windows x64, download `StudioBench-Setup-v1.0.0.exe` and `StudioBench-Setup-v1.0.0.exe.sha256` from the [v1.0.0 release](https://github.com/rnznly/StudioBench/releases/tag/v1.0.0) once it is published. Keep both files in the same folder with their original names.
2. In that folder, run `Get-FileHash .\StudioBench-Setup-v1.0.0.exe -Algorithm SHA256` in PowerShell. Compare the hash with the first value in the `.sha256` file. If they differ, download the pair again before running Setup.
3. Run the EXE and follow Setup. Use **Launch StudioBench** at the end or open **StudioBench** from the Start menu. The first launch creates `%LocalAppData%\StudioBench\studio.db` automatically.
4. To reinstall, first save your work and make a database backup. Run Setup under the same Windows account, then reopen StudioBench and check that your existing studio and records are present.

![StudioBench dashboard with the sidebar, quick actions, and workspace totals](dashboard.png)

## Set up your studio

Open **settings → studio profile**. Enter your studio and owner names and currency symbol. Add contact information, payment instructions, or a logo if you want them on invoices. Choose **save settings**. Under **appearance**, choose **System**, **Light**, or **Dark**.

## Clients and projects

1. In **clients**, choose **new client**, enter a full name, and choose **create client**. Use the search field to find clients and select a row to see the client's record and billing summary. Use **archive** for inactive clients. To bring one back, select **show archived**, then choose **unarchive** on the client row.
2. In **projects**, choose **new project**. Select the client, enter a project title, and set the rate, revision limit, and an optional due date. Choose **create project**.
3. Select a project to change its status, add deliverables, and check off completed work. Choose **+1 revision** when you receive a revision request. **! LIMIT EXCEEDED** appears once the count goes above the configured limit.

## Invoices and payments

1. In **invoices**, choose **new invoice**, select a client and optionally a project, set dates, and add line items with quantities and unit prices. Save as a draft when you still need to make changes.
2. Select the draft, use **edit draft** for changes, and choose **issue** when ready to bill. Use **export pdf** to save a monochrome A4 invoice.
3. Select an issued invoice and choose **log payment**. Enter the amount received, payment date, and method. An optional reference helps match the payment to a receipt. A partial payment leaves an outstanding balance. A full payment marks the invoice paid.
4. Use **void** where available to cancel an invoice while retaining its record. For a report, set the **from** and **to** dates, optionally select **include voided**, then choose **export revenue csv**.

Open **dashboard** to review active projects, pending deliverables, unpaid balances, upcoming deadlines, and overdue invoices. The **+ client**, **+ project**, and **+ invoice** links open the corresponding editors.

## Backup, recovery, and demo mode

- **Backup.** In **settings → local database**, choose **backup database** and save the `.db` file somewhere you can recover it. Keep copies of preferences and external logo files separately.
- **Restore.** Back up the current workspace first. Choose **restore database**, select the backup, and confirm. Restoring replaces the current database and reloads the views. Check your records after it completes.
- **Troubleshooting.** From **local database**, run **run first-launch check** to confirm database setup or choose **export diagnostics** to save a support bundle. Use the database path shown there to identify the active workspace.
- **Demo.** In Settings, choose **enter demo mode** and then **seed demo data**. The banner identifies the separate `demo.db` workspace. **Clear demo data** clears the sample records. Choose **exit demo mode** to return to your studio. Backup and restore are available in the live workspace.
