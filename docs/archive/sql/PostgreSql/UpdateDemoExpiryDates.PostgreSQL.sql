-- Demo only. Updates dates for the named sample lots and products.
-- Run in the PostgreSQL database used by the backend.
BEGIN;

-- Create the small demo set if this database has no matching products yet.
INSERT INTO "Product" ("Barcode", "ProductName", "CategoryId", "Price", "CostPrice", "Unit", "Status", "ManufacturingDate", "ExpiryDate")
SELECT v.barcode, v.name, v.category_id, v.price, v.cost, v.unit, 1, v.manufactured_at, v.expires_at
FROM (VALUES
    ('8934588012993', 'Sữa chua Vinamilk có đường 100g', 2, 7500, 5000, 'Hộp', TIMESTAMPTZ '2026-11-28 00:00:00+00', TIMESTAMPTZ '2026-12-28 00:00:00+00'),
    ('8934588012994', 'Bánh mì sandwich tươi 300g', 3, 42000, 28000, 'Ổ', TIMESTAMPTZ '2026-12-20 00:00:00+00', TIMESTAMPTZ '2026-12-30 00:00:00+00'),
    ('8934588012995', 'Sữa tươi hộp 180ml', 2, 8500, 6200, 'Hộp', TIMESTAMPTZ '2026-09-28 00:00:00+00', TIMESTAMPTZ '2026-12-28 00:00:00+00'),
    ('8934588012996', 'Rau cải xanh 500g', 4, 16000, 11000, 'Gói', TIMESTAMPTZ '2026-10-28 00:00:00+00', TIMESTAMPTZ '2026-12-28 00:00:00+00'),
    ('8934588012997', 'Bánh quy bơ 200g', 3, 28000, 19000, 'Hộp', TIMESTAMPTZ '2026-10-30 00:00:00+00', TIMESTAMPTZ '2026-12-30 00:00:00+00'),
    ('8934588012998', 'Gia vị nấu ăn 100g', 5, 12000, 8000, 'Gói', TIMESTAMPTZ '2026-12-10 00:00:00+00', TIMESTAMPTZ '2027-01-10 00:00:00+00')
) AS v(barcode, name, category_id, price, cost, unit, manufactured_at, expires_at)
WHERE EXISTS (SELECT 1 FROM "Category" c WHERE c."CategoryId" = v.category_id)
  AND NOT EXISTS (SELECT 1 FROM "Product" p WHERE p."Barcode" = v.barcode);

INSERT INTO "InventoryBatches" ("ProductId", "BatchCode", "Quantity", "ManufacturingDate", "ExpiryDate", "Status", "StorageLocation")
SELECT p."ProductId", v.code, v.qty, p."ManufacturingDate", p."ExpiryDate", v.status, v.location
FROM (VALUES
    ('8934588012993', 'LOT-SUACHUA-01', 40, 'Warning', 'Kệ sữa A1'),
    ('8934588012994', 'LOT-BANHMI-01', 25, 'Warning', 'Kệ bánh B1'),
    ('8934588012995', 'LOT-EXP-01', 6, 'Warning', 'Kệ sữa A2'),
    ('8934588012996', 'LOT-EXP-02', 14, 'Warning', 'Kệ rau C1'),
    ('8934588012997', 'LOT-EXP-03', 9, 'Warning', 'Kệ bánh B2'),
    ('8934588012998', 'LOT-EXP-04', 22, 'Good', 'Kệ gia vị D1')
) AS v(barcode, code, qty, status, location)
JOIN "Product" p ON p."Barcode" = v.barcode
WHERE p."ManufacturingDate" IS NOT NULL AND p."ExpiryDate" IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM "InventoryBatches" b WHERE b."BatchCode" = v.code);

INSERT INTO "Inventories" ("ProductId", "BranchId", "QuantityOnHand", "MinStockLevel", "LastUpdated")
SELECT b."ProductId", 1, SUM(b."Quantity"), 10, CURRENT_TIMESTAMP
FROM "InventoryBatches" b
WHERE b."BatchCode" IN ('LOT-SUACHUA-01', 'LOT-BANHMI-01', 'LOT-EXP-01', 'LOT-EXP-02', 'LOT-EXP-03', 'LOT-EXP-04')
  AND NOT EXISTS (SELECT 1 FROM "Inventories" i WHERE i."ProductId" = b."ProductId" AND i."BranchId" = 1)
GROUP BY b."ProductId";

UPDATE "InventoryBatches" AS b
SET "ManufacturingDate" = v.manufactured_at,
    "ExpiryDate" = v.expires_at,
    "Status" = CASE WHEN b."Quantity" > 0 THEN v.status ELSE b."Status" END
FROM (VALUES
    ('LOT-EXP-01', TIMESTAMPTZ '2026-09-28 00:00:00+00', TIMESTAMPTZ '2026-12-28 00:00:00+00', 'Warning'),
    ('LOT-EXP-02', TIMESTAMPTZ '2026-10-28 00:00:00+00', TIMESTAMPTZ '2026-12-28 00:00:00+00', 'Warning'),
    ('LOT-EXP-03', TIMESTAMPTZ '2026-10-30 00:00:00+00', TIMESTAMPTZ '2026-12-30 00:00:00+00', 'Warning'),
    ('LOT-EXP-04', TIMESTAMPTZ '2026-12-10 00:00:00+00', TIMESTAMPTZ '2027-01-10 00:00:00+00', 'Good'),
    ('LOT-SUACHUA-01', TIMESTAMPTZ '2026-11-28 00:00:00+00', TIMESTAMPTZ '2026-12-28 00:00:00+00', 'Warning'),
    ('LOT-BANHMI-01', TIMESTAMPTZ '2026-12-20 00:00:00+00', TIMESTAMPTZ '2026-12-30 00:00:00+00', 'Warning')
) AS v(code, manufactured_at, expires_at, status)
WHERE b."BatchCode" = v.code;

UPDATE "Product"
SET "ManufacturingDate" = TIMESTAMPTZ '2026-11-28 00:00:00+00',
    "ExpiryDate" = TIMESTAMPTZ '2026-12-28 00:00:00+00'
WHERE "Barcode" = '8934588012993';

UPDATE "Product"
SET "ManufacturingDate" = TIMESTAMPTZ '2026-12-20 00:00:00+00',
    "ExpiryDate" = TIMESTAMPTZ '2026-12-30 00:00:00+00'
WHERE "Barcode" = '8934588012994';

COMMIT;
