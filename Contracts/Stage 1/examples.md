# Contract & Event Examples — Stage 1 (Ready for Sign-Off — Pending Exit Gate)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-EXAMPLES` |
| **Contract Version** | `1.0.3-stage1` |
| **Working Project** | `StudioBench` |
| **Status** | Ready for Sign-Off (Pending Exit Gate) |

Concrete JSON examples aligned with [[Contracts/Stage 1/openapi|openapi.md]], `openapi.yaml`, [[Contracts/Stage 1/validation_requirements|validation_requirements.md]], and [[Contracts/Stage 1/events|events.md]]. UI rendering of these payloads (monochrome status badges, inverted revision warning chips, and A4 QuestPDF invoices) follows [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]].

## 1. Request Example — Create Invoice (`POST /invoices`)
```json
{
  "clientId": 4,
  "projectId": 12,
  "issueDate": "2026-11-30",
  "dueDate": "2026-12-14",
  "status": "Unpaid",
  "items": [
    {
      "description": "Brand Identity & Logo Package (Primary + Monochrome)",
      "quantity": 1,
      "unitPrice": 8500.00
    },
    {
      "description": "Social Media Launch Kit (10 Templates)",
      "quantity": 1,
      "unitPrice": 3500.00
    }
  ]
}
```

## 2. Response Example — Invoice Created (`201 Created`)
```json
{
  "id": 27,
  "invoiceNumber": "INV-2026-027",
  "clientId": 4,
  "projectId": 12,
  "issueDate": "2026-11-30",
  "dueDate": "2026-12-14",
  "status": "Unpaid",
  "totalAmount": 12000.00,
  "currencySymbol": "₱",
  "amountPaid": 0.00,
  "remainingBalance": 12000.00,
  "isOverdue": false,
  "items": [
    {
      "id": 61,
      "description": "Brand Identity & Logo Package (Primary + Monochrome)",
      "quantity": 1,
      "unitPrice": 8500.00,
      "lineTotal": 8500.00
    },
    {
      "id": 62,
      "description": "Social Media Launch Kit (10 Templates)",
      "quantity": 1,
      "unitPrice": 3500.00,
      "lineTotal": 3500.00
    }
  ]
}
```

## 3. Error Example — Validation Failed (`422 Unprocessable Entity`)
```json
{
  "errorCode": "ERR_VALIDATION_FAILED",
  "message": "Invoice validation failed.",
  "fieldErrors": [
    {
      "field": "dueDate",
      "rule": "DATE_ORDER",
      "message": "Due date cannot be earlier than the issue date."
    },
    {
      "field": "items",
      "rule": "MIN_ITEMS",
      "message": "Every invoice must contain at least one line item."
    }
  ]
}
```

## 4. Event Example — Revision Limit Exceeded (Post-Increment `revisionsUsed > maxRevisions`)
```json
{
  "eventId": "8f3c2b10-5c41-4a7d-9b8e-1d2e3f4a5b6c",
  "eventType": "project.revision.limit_exceeded",
  "schemaVersion": "1.0",
  "occurredAt": "2026-11-30T03:55:10Z",
  "source": "ProjectService",
  "correlationId": "a1b2c3d4-1111-4222-8333-444455556666",
  "payload": {
    "projectId": 12,
    "projectTitle": "Q4 Brand Refresh",
    "clientId": 4,
    "revisionsUsed": 4,
    "maxRevisions": 3
  }
}
```

## 5. Event Example — Separate Draft Invoice Issued (`invoiceId: 28`)
```json
{
  "eventId": "4d11ab92-71c0-4e82-9a10-223344556677",
  "eventType": "invoice.status.issued",
  "schemaVersion": "1.0",
  "occurredAt": "2026-11-30T04:05:00Z",
  "source": "InvoiceService",
  "correlationId": null,
  "payload": {
    "invoiceId": 28,
    "invoiceNumber": "INV-2026-028",
    "previousStatus": "Draft",
    "newStatus": "Unpaid",
    "totalAmount": 7500.00
  }
}
```

## 6. Event Example — Payment Recorded (`invoiceId: 27`)
```json
{
  "eventId": "c7e9a211-90ab-4def-8123-9876543210fe",
  "eventType": "invoice.payment.recorded",
  "schemaVersion": "1.0",
  "occurredAt": "2026-11-30T04:12:00Z",
  "source": "InvoiceService",
  "payload": {
    "paymentId": 19,
    "invoiceId": 27,
    "invoiceNumber": "INV-2026-027",
    "amountPaid": 6000.00,
    "remainingBalance": 6000.00,
    "newStatus": "Partial",
    "isOverdue": false,
    "paymentMethod": "EWallet",
    "referenceNo": "GC-9084122"
  }
}
```

## 7. Studio Profile Update Request & Response (`PUT /studio/profile`)
**Request (`UpdateStudioProfileRequest`):**
```json
{
  "studioName": "Kamunggay Creative",
  "ownerName": "Reenznly Cruz",
  "email": "studio@kamunggay.local",
  "phone": "+63 917 555 0198",
  "logoPath": "%LocalAppData%\\StudioBench\\assets\\studio-logo.png",
  "paymentInstructions": "GCash 0917-555-0198 (Reenznly C.)",
  "currencySymbol": "₱"
}
```

**Response (`200 StudioProfile`):**
```json
{
  "id": 1,
  "studioName": "Kamunggay Creative",
  "ownerName": "Reenznly Cruz",
  "email": "studio@kamunggay.local",
  "phone": "+63 917 555 0198",
  "logoPath": "%LocalAppData%\\StudioBench\\assets\\studio-logo.png",
  "paymentInstructions": "GCash 0917-555-0198 (Reenznly C.)",
  "currencySymbol": "₱",
  "isConfigured": true
}
```

## 8. Client Record & Export Result Examples
**Client (`200 Client` with `activeProjectsCount`):**
```json
{
  "id": 4,
  "fullName": "Mateo Santos",
  "companyName": "Luna Roasters PH",
  "email": "mateo@lunaroasters.local",
  "phone": "+63 917 555 0112",
  "notes": "Prefers monochrome brand decks.",
  "isArchived": false,
  "activeProjectsCount": 2,
  "createdAt": "2026-11-15T08:30:00Z"
}
```

**Export Result (`200 ExportResult` from `POST /studio/backup` or `POST /invoices/{invoiceId}/export-pdf`):**
```json
{
  "outputPath": "%USERPROFILE%\\Documents\\StudioBench-Backups\\studio-2026-11-30.db",
  "bytesWritten": 131072,
  "rowCount": null
}
```

## Related Documents
- **Index:** [[StudioBench Index|StudioBench Index]]
- **Peer Stage 1:** [[Contracts/Stage 1/openapi|openapi.md]], [[Contracts/Stage 1/events|events.md]], [[Contracts/Stage 1/validation_requirements|validation_requirements.md]], [[Contracts/Stage 1/contracts_stage_1|contracts_stage_1.md]]
- **Upstream Docs:** [[Docs/CodeAnastasyaMinimal|CodeAnastasyaMinimal.md]]
- **Downstream Stage 2:** [[Contracts/Stage 2/examples_stage_2|examples_stage_2.md]]
- **Original Archive:** [[Original/Contracts/Stage 1/examples|Original Pre-Reconciliation Snapshot]]
