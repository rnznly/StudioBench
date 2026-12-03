# Domain Events Catalog — Stage 1 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-EVENTS` |
| **Contract Version** | `1.0.3-stage1` |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

All internal application events published through the local in-process C# `IEventBus` (`InMemoryEventBus`) conform to the `DomainEventEnvelope` JSON Schema in [[Contracts/Stage 1/events_schema|events_schema.md]] (`schemaVersion: "1.0"`, nullable `correlationId`). UI updates follow [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

## Naming Convention
`<domain>.<entity>.<action>` in lowercase `snake_case` (for example, `project.revision.limit_exceeded`).

## Canonical Event Catalog (21 Events)

| Event Type | Producer | Trigger Condition | Primary Subscribers / UI Effects |
| :--- | :--- | :--- | :--- |
| `system.database.initialized` | `DatabaseInitializer` | App startup completes SQLite `Data/schema.sql` check/seed (`Microsoft.Data.Sqlite`) | MainShell enables navigation & loads Dashboard |
| `studio.profile.updated` | `StudioService` | Freelancer saves Studio Settings | Updates sidebar studio title/logo and [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] QuestPDF header defaults |
| `studio.backup.created` | `StudioService` | Local `.db` backup finishes | Shows confirmation toast with destination path |
| `client.record.created` | `ClientService` | New client saved | Refreshes Client grid & Project/Invoice client dropdowns |
| `client.record.updated` | `ClientService` | Existing client edited | Refreshes Client detail view & grids |
| `client.record.archived` | `ClientService` | Client soft-archived | Removes from active client selectors; retains historical views |
| `client.record.unarchived` | `ClientService` | Archived client restored via `POST /clients/{clientId}/unarchive` | Restores client to active client selectors & grids |
| `project.record.created` | `ProjectService` | New project created | Updates Dashboard Active Projects KPI & Project grid |
| `project.record.updated` | `ProjectService` | Project metadata updated via `PUT /projects/{projectId}` | Updates Project grid, detail panel & Dashboard KPIs |
| `project.status.changed` | `ProjectService` | Project status transitions | Updates Dashboard KPIs & filters |
| `project.revision.logged` | `ProjectService` | `revisionsUsed` incremented | Updates project card counter (`Used / Max`) |
| `project.revision.limit_exceeded` | `ProjectService` | Post-increment `revisionsUsed > maxRevisions` | Triggers monochrome inverted warning badge/dialog on Project detail view per [[Docs/CodeAnastasyaMinimal\|CodeAnastasyaMinimal.md]] |
| `project.deliverable.created` | `ProjectService` | New deliverable item added via `POST /projects/{projectId}/deliverables` | Updates Project checklist & Dashboard Pending Deliverables KPI |
| `project.deliverable.toggled` | `ProjectService` | Deliverable checkbox toggled | Recalculates project completion percentage & Dashboard Pending Deliverables KPI |
| `invoice.record.created` | `InvoiceService` | New invoice saved (`Draft` or `Unpaid`/`Overdue`) | Refreshes Invoice grid & Dashboard Unpaid Balance KPI |
| `invoice.record.updated` | `InvoiceService` | `Draft` invoice edited via `PUT /invoices/{invoiceId}` | Refreshes Invoice grid & Dashboard Unpaid Balance KPI (emitted before `invoice.status.issued` if submitted as `Unpaid`) |
| `invoice.status.issued` | `InvoiceService` | `Draft` invoice transitioned to `Unpaid` (or `Overdue` if `today > dueDate`) | Refreshes Invoice status badge & Dashboard Unpaid Balance KPI |
| `invoice.status.overdue_detected` | `InvoiceService` | Startup/refresh (`RefreshOverdueStatuses()`) detects `today > dueDate` on unpaid/partial invoice with `LastOverdueAlertDate != today` | Highlights overdue rows & updates Overdue KPI card |
| `invoice.payment.recorded` | `InvoiceService` | Partial or full payment logged | Recalculates invoice balance, status, and Dashboard Unpaid Total |
| `invoice.status.paid_in_full` | `InvoiceService` | `remainingBalance == 0.00` | Marks invoice `Paid`, clears overdue badge, notifies Dashboard |
| `invoice.pdf.exported` | `PdfExportService` | QuestPDF finishes writing A4 `.pdf` | Shows "Open PDF" / "Open Folder" action prompt |

## `InMemoryEventBus` Delivery, Ordering & Thread-Safety Semantics
- **Post-Commit Synchronous FIFO Dispatch:** Services publish `DomainEventEnvelope` notifications via `IEventBus.Publish(DomainEventEnvelope)` only after the local SQLite transaction commits. Cascading events emitted within a single operation are dispatched synchronously in strict FIFO order (e.g., `project.revision.logged` always precedes `project.revision.limit_exceeded`; `invoice.record.updated` precedes `invoice.status.issued` when issuing during `PUT /invoices/{invoiceId}`; `invoice.payment.recorded` always precedes `invoice.status.paid_in_full`).
- **Subscriber Exception Isolation:** `InMemoryEventBus` wraps each subscriber callback in an isolated `try/catch` and logs failures via `IAppLogger` (`AppLogger`) so an individual UI listener failure never rolls back SQLite persistence or prevents remaining subscribers from receiving the event.
- **Persistent Calendar-Day Deduplication & Correlation:** `invoice.status.overdue_detected` is deduplicated **persistently** per `(invoiceId, localDate)` using `Invoices.LastOverdueAlertDate` across `IInvoiceService.RefreshOverdueStatuses()` calls on startup and in-session refreshes. Restarting the app on the same calendar day (`LastOverdueAlertDate == today`) does not re-emit, while crossing local midnight (`LastOverdueAlertDate < today`) updates `LastOverdueAlertDate = today` and emits once for the new calendar day. Subscribers can also use `eventId` (UUID) for idempotent handling and `correlationId` (`UUID \| null`) to link cascading events from one user action.
- **WinForms Thread-Safety Rule:** Any WinForms control subscribed to `IEventBus` must marshal UI updates via `InvokeRequired` / `BeginInvoke` when an event is raised from an async background task (such as QuestPDF export or `.db` backup), and dispose (`Unsubscribe`) its subscription on form close.

## Canonical Event Payload Schemas (21 Events)

All `payload` objects contain only the fields specified below (`additionalProperties: false` unless extended in later stages); monetary values use C# `decimal` rounded to 2 decimal places (`MidpointRounding.AwayFromZero`).

### 1. `system.database.initialized` (`DatabaseInitializer`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `databasePath` | `string` | Yes | Local path to SQLite DB (e.g., `%LocalAppData%\StudioBench\studio.db`) |
| `schemaVersion` | `integer` | Yes | SQLite `PRAGMA user_version` integer (`>= 1`, distinct from envelope `schemaVersion: "1.0"`) |
| `tableCount` | `integer` | Yes | Number of SQLite tables verified/created (`>= 0`) |
| `isFirstLaunch` | `boolean` | Yes | `true` when `studio.db` was newly created and seeded on startup |
| `foreignKeysEnabled` | `boolean` | Yes | `true` when `PRAGMA foreign_keys = ON;` is active |

### 2. `studio.profile.updated` (`StudioService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `studioName` | `string` | Yes | Updated studio display name |
| `ownerName` | `string` | Yes | Updated studio owner name |
| `currencySymbol` | `string` | Yes | Active currency symbol (default `"₱"`) |
| `logoPath` | `string \| null` | Optional | Local `.png`/`.jpg`/`.jpeg` logo path or `null` |

### 3. `studio.backup.created` (`StudioService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `destinationPath` | `string` | Yes | Local filesystem path of exported `.db`/`.sqlite` backup |
| `bytesWritten` | `integer` | Yes | Backup file size in bytes (`>= 0`) |
| `tableCount` | `integer` | Optional | Number of backed-up SQLite tables (`>= 0`) |

### 4. `client.record.created` (`ClientService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `clientId` | `integer` | Yes | Newly created `Client.id` |
| `fullName` | `string` | Yes | Client full name |
| `companyName` | `string \| null` | Optional | Client company name or `null` |

### 5. `client.record.updated` (`ClientService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `clientId` | `integer` | Yes | Updated `Client.id` |
| `fullName` | `string` | Yes | Updated client full name |
| `companyName` | `string \| null` | Optional | Updated company name or `null` |

### 6. `client.record.archived` (`ClientService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `clientId` | `integer` | Yes | Archived `Client.id` |
| `fullName` | `string` | Yes | Client full name |
| `isArchived` | `boolean` | Yes | Always `true` |

### 7. `client.record.unarchived` (`ClientService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `clientId` | `integer` | Yes | Unarchived `Client.id` |
| `fullName` | `string` | Yes | Client full name |
| `isArchived` | `boolean` | Yes | Always `false` |

### 8. `project.record.created` (`ProjectService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `projectId` | `integer` | Yes | Newly created `Project.id` |
| `clientId` | `integer` | Yes | Owning `Client.id` |
| `title` | `string` | Yes | Project title |
| `status` | `string` | Yes | `Lead \| InProgress \| ForReview \| Completed \| Archived` |
| `maxRevisions` | `integer` | Yes | Configured revision limit (`0..99`) |
| `category` | `string \| null` | Optional | Project category or `null` |
| `dueDate` | `string \| null` | Optional | `YYYY-MM-DD` or `null` |

### 9. `project.record.updated` (`ProjectService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `projectId` | `integer` | Yes | Updated `Project.id` |
| `clientId` | `integer` | Yes | Owning `Client.id` |
| `title` | `string` | Yes | Updated project title |
| `status` | `string` | Yes | `Lead \| InProgress \| ForReview \| Completed \| Archived` |
| `maxRevisions` | `integer` | Yes | Configured revision limit (`0..99`) |
| `category` | `string \| null` | Optional | Project category or `null` |
| `dueDate` | `string \| null` | Optional | `YYYY-MM-DD` or `null` |

### 10. `project.status.changed` (`ProjectService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `projectId` | `integer` | Yes | Target `Project.id` |
| `previousStatus` | `string` | Yes | Prior `Project.status` |
| `newStatus` | `string` | Yes | New `Project.status` |
| `projectTitle` | `string` | Optional | Project title |

### 11. `project.revision.logged` (`ProjectService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `projectId` | `integer` | Yes | Target `Project.id` |
| `revisionsUsed` | `integer` | Yes | Post-increment revision count (`>= 1`) |
| `maxRevisions` | `integer` | Yes | Configured revision limit (`0..99`) |
| `isOverLimit` | `boolean` | Yes | `true` when post-increment `revisionsUsed > maxRevisions` |
| `projectTitle` | `string` | Optional | Project title |

### 12. `project.revision.limit_exceeded` (`ProjectService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `projectId` | `integer` | Yes | Target `Project.id` |
| `projectTitle` | `string` | Yes | Project title |
| `clientId` | `integer` | Yes | Owning `Client.id` |
| `revisionsUsed` | `integer` | Yes | Post-increment revision count (`> maxRevisions`) |
| `maxRevisions` | `integer` | Yes | Configured revision limit (`0..99`) |

### 13. `project.deliverable.created` (`ProjectService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `deliverableId` | `integer` | Yes | Newly created `Deliverable.id` |
| `projectId` | `integer` | Yes | Owning `Project.id` |
| `title` | `string` | Yes | Deliverable checklist item title |
| `isCompleted` | `boolean` | Yes | Always `false` on creation |

### 14. `project.deliverable.toggled` (`ProjectService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `deliverableId` | `integer` | Yes | Target `Deliverable.id` |
| `projectId` | `integer` | Yes | Owning `Project.id` |
| `isCompleted` | `boolean` | Yes | Updated completion state |
| `title` | `string` | Optional | Deliverable title |

### 15. `invoice.record.created` (`InvoiceService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `invoiceId` | `integer` | Yes | Newly created `Invoice.id` |
| `invoiceNumber` | `string` | Yes | Unique `INV-YYYY-NNN` identifier |
| `clientId` | `integer` | Yes | Owning `Client.id` |
| `status` | `string` | Yes | `Draft \| Unpaid \| Overdue` |
| `totalAmount` | `number` | Yes | Computed invoice total (`>= 0`, C# `decimal`) |
| `dueDate` | `string` | Yes | `YYYY-MM-DD` due date |
| `projectId` | `integer \| null` | Optional | Linked `Project.id` or `null` |

### 16. `invoice.record.updated` (`InvoiceService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `invoiceId` | `integer` | Yes | Updated `Draft` `Invoice.id` |
| `invoiceNumber` | `string` | Yes | Unique `INV-YYYY-NNN` identifier |
| `clientId` | `integer` | Yes | Owning `Client.id` |
| `status` | `string` | Yes | `Draft \| Unpaid \| Overdue` |
| `totalAmount` | `number` | Yes | Recomputed invoice total (`>= 0`, C# `decimal`) |
| `dueDate` | `string` | Yes | `YYYY-MM-DD` due date |
| `projectId` | `integer \| null` | Optional | Linked `Project.id` or `null` |

### 17. `invoice.status.issued` (`InvoiceService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `invoiceId` | `integer` | Yes | Issued `Invoice.id` |
| `invoiceNumber` | `string` | Yes | Unique `INV-YYYY-NNN` identifier |
| `previousStatus` | `string` | Yes | Always `"Draft"` |
| `newStatus` | `string` | Yes | `"Unpaid"` (or `"Overdue"` if `today > dueDate`) |
| `totalAmount` | `number` | Yes | Issued invoice total (`> 0`) |
| `dueDate` | `string` | Optional | `YYYY-MM-DD` due date |

### 18. `invoice.status.overdue_detected` (`InvoiceService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `invoiceId` | `integer` | Yes | Overdue `Invoice.id` |
| `invoiceNumber` | `string` | Yes | Unique `INV-YYYY-NNN` identifier |
| `clientId` | `integer` | Yes | Owning `Client.id` |
| `dueDate` | `string` | Yes | `YYYY-MM-DD` due date |
| `remainingBalance` | `number` | Yes | Outstanding balance (`> 0`) |
| `status` | `string` | Optional | `"Overdue" \| "Partial"` |
| `detectedOnDate` | `string` | Optional | `YYYY-MM-DD` local detection date (`Invoices.LastOverdueAlertDate` dedup key) |

### 19. `invoice.payment.recorded` (`InvoiceService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `paymentId` | `integer` | Yes | Newly created `Payment.id` |
| `invoiceId` | `integer` | Yes | Target `Invoice.id` |
| `invoiceNumber` | `string` | Yes | Unique `INV-YYYY-NNN` identifier |
| `amountPaid` | `number` | Yes | Payment amount (`> 0`) |
| `remainingBalance` | `number` | Yes | Post-payment balance (`>= 0`) |
| `newStatus` | `string` | Yes | `"Partial" \| "Paid"` |
| `isOverdue` | `boolean` | Yes | `true` when `"Partial"` and `today > dueDate` |
| `paymentMethod` | `string` | Yes | `Cash \| BankTransfer \| EWallet \| Check \| Other` |
| `referenceNo` | `string \| null` | Optional | Payment reference number or `null` |
| `paymentDate` | `string` | Optional | `YYYY-MM-DD` payment date |
| `totalAmountPaid` | `number` | Optional | Cumulative `amountPaid` on the invoice |

### 20. `invoice.status.paid_in_full` (`InvoiceService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `invoiceId` | `integer` | Yes | Settled `Invoice.id` |
| `invoiceNumber` | `string` | Yes | Unique `INV-YYYY-NNN` identifier |
| `totalAmount` | `number` | Yes | Cumulative settled invoice total (`> 0`) |
| `paidAtDate` | `string` | Yes | `YYYY-MM-DD` date of final payment |
| `clientId` | `integer` | Optional | Owning `Client.id` |

### 21. `invoice.pdf.exported` (`PdfExportService`)
| Field | Type | Required | Constraints / Notes |
| :--- | :--- | :--- | :--- |
| `invoiceId` | `integer` | Yes | Exported `Invoice.id` |
| `invoiceNumber` | `string` | Yes | Unique `INV-YYYY-NNN` identifier |
| `outputPath` | `string` | Yes | Local filesystem path of exported `.pdf` |
| `bytesWritten` | `integer` | Yes | Generated PDF file size in bytes (`>= 0`) |

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/events_schema|events_schema.md]], [[Contracts/Stage 1/examples|examples.md]], [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]]
- **Upstream Docs:** [[Docs/app_flow|app_flow.md]], [[Docs/backend_architecture|backend_architecture.md]], [[Docs/trd|trd.md]], [[Docs/delivery_integration_contracts|delivery_integration_contracts.md]], [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/events_stage_2|events_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/events|Original Pre-Reconciliation Snapshot]]
