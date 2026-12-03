# Contract & Event Examples — Stage 1 (Finalized)

| Field | Value |
| :--- | :--- |
| **Document ID** | `STAGE1-EXAMPLES` |
| **Contract Version** | `1.0.2-stage1` |
| **Status** | Finalized |

Concrete JSON examples aligned with `openapi.md`, `validation-requirements.md`, and `events.md`.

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

## 4. Event Example — Revision Limit Exceeded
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

## 5. Event Example — Draft Invoice Issued
```json
{
  "eventId": "4d11ab92-71c0-4e82-9a10-223344556677",
  "eventType": "invoice.status.issued",
  "schemaVersion": "1.0",
  "occurredAt": "2026-11-30T04:05:00Z",
  "source": "InvoiceService",
  "payload": {
    "invoiceId": 27,
    "invoiceNumber": "INV-2026-027",
    "previousStatus": "Draft",
    "newStatus": "Unpaid",
    "totalAmount": 12000.00
  }
}
```

## 6. Event Example — Payment Recorded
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


---
> [!info] Updated StudioBench Version
> A revised StudioBench version is available at [[Contracts/Stage 1/examples|Updated Version]].