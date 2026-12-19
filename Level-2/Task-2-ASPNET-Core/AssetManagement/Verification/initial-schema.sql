CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;
CREATE TABLE categories (
    "Id" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "Description" character varying(1000),
    "IsActive" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_categories" PRIMARY KEY ("Id")
);

CREATE TABLE departments (
    "Id" uuid NOT NULL,
    "Name" character varying(150) NOT NULL,
    "Code" character varying(30) NOT NULL,
    "Description" character varying(1000),
    "Location" character varying(200),
    "IsActive" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_departments" PRIMARY KEY ("Id")
);

CREATE TABLE assets (
    "Id" uuid NOT NULL,
    "AssetTag" character varying(50) NOT NULL,
    "Name" character varying(200) NOT NULL,
    "Description" character varying(2000),
    "SerialNumber" character varying(100),
    "Manufacturer" character varying(150),
    "ModelNumber" character varying(100),
    "Supplier" character varying(200),
    "Location" character varying(200),
    "PurchaseCost" numeric(18,2) NOT NULL,
    "CurrentValue" numeric(18,2) NOT NULL,
    "Currency" character varying(3) NOT NULL,
    "PurchaseDate" date,
    "WarrantyExpiryDate" date,
    "Status" integer NOT NULL,
    "Condition" integer NOT NULL,
    "CategoryId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_assets" PRIMARY KEY ("Id"),
    CONSTRAINT ck_assets_condition CHECK ("Condition" BETWEEN 1 AND 6),
    CONSTRAINT ck_assets_current_value CHECK ("CurrentValue" >= 0),
    CONSTRAINT ck_assets_purchase_cost CHECK ("PurchaseCost" >= 0),
    CONSTRAINT ck_assets_status CHECK ("Status" BETWEEN 1 AND 5),
    CONSTRAINT "FK_assets_categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES categories ("Id") ON DELETE RESTRICT
);

CREATE TABLE employees (
    "Id" uuid NOT NULL,
    "EmployeeNumber" character varying(30) NOT NULL,
    "FirstName" character varying(100) NOT NULL,
    "LastName" character varying(100) NOT NULL,
    "Email" character varying(254) NOT NULL,
    "PhoneNumber" character varying(30),
    "JobTitle" character varying(150),
    "IsActive" boolean NOT NULL,
    "DepartmentId" uuid NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_employees" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_employees_departments_DepartmentId" FOREIGN KEY ("DepartmentId") REFERENCES departments ("Id") ON DELETE RESTRICT
);

CREATE TABLE maintenance_records (
    "Id" uuid NOT NULL,
    "AssetId" uuid NOT NULL,
    "Title" character varying(200) NOT NULL,
    "Description" character varying(2000),
    "Type" integer NOT NULL,
    "Status" integer NOT NULL,
    "ServiceProvider" character varying(200),
    "Cost" numeric(18,2) NOT NULL,
    "ScheduledAt" timestamp with time zone NOT NULL,
    "StartedAt" timestamp with time zone,
    "CompletedAt" timestamp with time zone,
    "Notes" character varying(2000),
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_maintenance_records" PRIMARY KEY ("Id"),
    CONSTRAINT ck_maintenance_cost CHECK ("Cost" >= 0),
    CONSTRAINT ck_maintenance_dates CHECK ("CompletedAt" IS NULL OR ("StartedAt" IS NOT NULL AND "CompletedAt" >= "StartedAt")),
    CONSTRAINT ck_maintenance_status CHECK ("Status" BETWEEN 1 AND 4),
    CONSTRAINT ck_maintenance_type CHECK ("Type" BETWEEN 1 AND 5),
    CONSTRAINT "FK_maintenance_records_assets_AssetId" FOREIGN KEY ("AssetId") REFERENCES assets ("Id") ON DELETE RESTRICT
);

CREATE TABLE asset_allocations (
    "Id" uuid NOT NULL,
    "AssetId" uuid NOT NULL,
    "EmployeeId" uuid NOT NULL,
    "AllocatedAt" timestamp with time zone NOT NULL,
    "ExpectedReturnAt" timestamp with time zone,
    "ReturnedAt" timestamp with time zone,
    "ConditionAtAllocation" integer NOT NULL,
    "ConditionAtReturn" integer,
    "AllocationNotes" character varying(2000),
    "ReturnNotes" character varying(2000),
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_asset_allocations" PRIMARY KEY ("Id"),
    CONSTRAINT ck_allocations_expected_return CHECK ("ExpectedReturnAt" IS NULL OR "ExpectedReturnAt" >= "AllocatedAt"),
    CONSTRAINT ck_allocations_initial_condition CHECK ("ConditionAtAllocation" BETWEEN 1 AND 6),
    CONSTRAINT ck_allocations_return_condition CHECK ("ConditionAtReturn" IS NULL OR "ConditionAtReturn" BETWEEN 1 AND 6),
    CONSTRAINT ck_allocations_return_date CHECK ("ReturnedAt" IS NULL OR "ReturnedAt" >= "AllocatedAt"),
    CONSTRAINT "FK_asset_allocations_assets_AssetId" FOREIGN KEY ("AssetId") REFERENCES assets ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_asset_allocations_employees_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES employees ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_asset_allocations_AllocatedAt" ON asset_allocations ("AllocatedAt");

CREATE INDEX "IX_asset_allocations_AssetId_AllocatedAt" ON asset_allocations ("AssetId", "AllocatedAt");

CREATE INDEX "IX_asset_allocations_EmployeeId" ON asset_allocations ("EmployeeId");

CREATE UNIQUE INDEX ux_allocations_active_asset ON asset_allocations ("AssetId") WHERE "ReturnedAt" IS NULL;

CREATE UNIQUE INDEX "IX_assets_AssetTag" ON assets ("AssetTag");

CREATE INDEX "IX_assets_CategoryId" ON assets ("CategoryId");

CREATE INDEX "IX_assets_Condition" ON assets ("Condition");

CREATE INDEX "IX_assets_SerialNumber" ON assets ("SerialNumber");

CREATE INDEX "IX_assets_Status" ON assets ("Status");

CREATE INDEX "IX_categories_IsActive" ON categories ("IsActive");

CREATE UNIQUE INDEX "IX_categories_Name" ON categories ("Name");

CREATE UNIQUE INDEX "IX_departments_Code" ON departments ("Code");

CREATE INDEX "IX_departments_IsActive" ON departments ("IsActive");

CREATE UNIQUE INDEX "IX_departments_Name" ON departments ("Name");

CREATE INDEX "IX_employees_DepartmentId" ON employees ("DepartmentId");

CREATE UNIQUE INDEX "IX_employees_Email" ON employees ("Email");

CREATE UNIQUE INDEX "IX_employees_EmployeeNumber" ON employees ("EmployeeNumber");

CREATE INDEX "IX_employees_IsActive" ON employees ("IsActive");

CREATE INDEX "IX_maintenance_records_AssetId" ON maintenance_records ("AssetId");

CREATE INDEX "IX_maintenance_records_AssetId_ScheduledAt" ON maintenance_records ("AssetId", "ScheduledAt");

CREATE INDEX "IX_maintenance_records_ScheduledAt" ON maintenance_records ("ScheduledAt");

CREATE INDEX "IX_maintenance_records_Status" ON maintenance_records ("Status");

CREATE INDEX "IX_maintenance_records_Type" ON maintenance_records ("Type");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261208093228_InitialSchema', '10.0.0');

COMMIT;

