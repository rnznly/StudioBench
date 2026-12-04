-- Apply once to an empty, initialized benchmark workspace.
BEGIN IMMEDIATE;
CREATE TEMP TABLE fixture_ids (n INTEGER PRIMARY KEY);
WITH RECURSIVE ids(n) AS (
    VALUES(1) UNION ALL SELECT n + 1 FROM ids WHERE n < 300
)
INSERT INTO fixture_ids SELECT n FROM ids;

INSERT INTO Clients (Id, FullName, CreatedAt)
SELECT n, printf('Client %03d', n), '2026-01-01T00:00:00Z'
FROM fixture_ids WHERE n <= 100 ORDER BY n;

INSERT INTO Projects (Id, ClientId, Title, Status, AgreedRate, DueDate, CreatedAt)
SELECT n, 1 + ((n - 1) % 100), printf('Project %03d', n),
       CASE n % 4 WHEN 0 THEN 'Lead' WHEN 1 THEN 'InProgress' WHEN 2 THEN 'ForReview' ELSE 'Completed' END,
       10000 + n, date('2026-01-15', printf('+%d days', n % 14)), '2026-01-01T00:00:00Z'
FROM fixture_ids WHERE n <= 200 ORDER BY n;

INSERT INTO Deliverables (Id, ProjectId, Title, IsCompleted)
SELECT n, 1 + ((n - 1) % 200), printf('Deliverable %03d', n), n % 2
FROM fixture_ids ORDER BY n;

INSERT INTO Invoices (Id, ClientId, ProjectId, InvoiceNumber, IssueDate, DueDate, Status,
                      TotalAmount, CurrencySymbol, IssuedPresentationJson)
SELECT p.Id, p.ClientId, p.Id, printf('INV-2026-%03d', p.Id), '2026-01-01', '2026-01-31',
       CASE WHEN p.Id <= 50 THEN 'Paid' WHEN p.Id <= 100 THEN 'Partial' ELSE 'Unpaid' END,
       10000, profile.CurrencySymbol,
       json_object('version', 1, 'studioName', profile.StudioName, 'studioEmail', '', 'studioPhone', '',
                   'clientName', c.FullName, 'clientEmail', '', 'clientPhone', '', 'projectLabel', p.Title,
                   'paymentInstructions', '', 'logoBase64', NULL, 'textFallback', profile.StudioName)
FROM Projects AS p JOIN Clients AS c ON c.Id = p.ClientId CROSS JOIN StudioProfile AS profile
WHERE p.Id <= 150 AND profile.Id = 1 ORDER BY p.Id;

INSERT INTO InvoiceItems (Id, InvoiceId, Description, Quantity, UnitPrice)
SELECT n, n, 'Studio services', 1, 10000 FROM fixture_ids WHERE n <= 150 ORDER BY n;

INSERT INTO Payments (Id, InvoiceId, AmountPaid, PaymentDate, PaymentMethod)
SELECT n, n, CASE WHEN n <= 50 THEN 10000 ELSE 5000 END, '2026-01-10', 'Cash'
FROM fixture_ids WHERE n <= 100 ORDER BY n;

DROP TABLE temp.fixture_ids;
COMMIT;
