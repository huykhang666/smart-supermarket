-- Only for a fresh database created from DemoSchema.PostgreSQL.sql.
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" ("MigrationId" varchar(150) PRIMARY KEY, "ProductVersion" varchar(32) NOT NULL);
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES
('20260908161211_InitialCreate_UserCustomer', '10.0.0'),
('20260908163346_AddRefreshTokenToUser', '10.0.0'),
('20260909095510_InitialCreate_ProductCategorySupplier', '10.0.0'),
('20260909113251_AddCategoryModuleDatabase', '10.0.0'),
('20260909120108_UpdateCategoryModuleSchema', '10.0.0'),
('20260909134300_AddSupplierAndProductSupplierModuleSchema', '10.0.0'),
('20260911134808_AddInventoryAndImportModule', '10.0.0'),
('20261018155929_AddStockAuditReconciliationFields', '10.0.0'),
('20261220072339_AddShiftSessionsAndProductUnitConversions', '10.0.0')
ON CONFLICT DO NOTHING;
