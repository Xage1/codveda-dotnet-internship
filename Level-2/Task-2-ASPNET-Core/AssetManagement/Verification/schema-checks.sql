-- CI-only fixtures and constraint assertions. All changes are rolled back.
BEGIN;
INSERT INTO categories ("Id","Name","IsActive","CreatedAt","UpdatedAt")
VALUES ('10000000-0000-0000-0000-000000000001','CI Equipment',true,now(),now());
INSERT INTO departments ("Id","Name","Code","IsActive","CreatedAt","UpdatedAt")
VALUES ('20000000-0000-0000-0000-000000000001','CI Engineering','CI-ENG',true,now(),now());
INSERT INTO employees ("Id","EmployeeNumber","FirstName","LastName","Email","IsActive","DepartmentId","CreatedAt","UpdatedAt")
VALUES ('30000000-0000-0000-0000-000000000001','CI-001','Demo','Employee','ci@example.invalid',true,'20000000-0000-0000-0000-000000000001',now(),now());
INSERT INTO assets ("Id","AssetTag","Name","PurchaseCost","CurrentValue","Currency","Status","Condition","CategoryId","CreatedAt","UpdatedAt")
VALUES ('40000000-0000-0000-0000-000000000001','CI-ASSET','Demo equipment',1000,900,'KES',2,3,'10000000-0000-0000-0000-000000000001',now(),now());
INSERT INTO asset_allocations ("Id","AssetId","EmployeeId","AllocatedAt","ConditionAtAllocation","CreatedAt","UpdatedAt")
VALUES ('50000000-0000-0000-0000-000000000001','40000000-0000-0000-0000-000000000001','30000000-0000-0000-0000-000000000001',now(),3,now(),now());
INSERT INTO maintenance_records ("Id","AssetId","Title","Type","Status","Cost","ScheduledAt","CreatedAt","UpdatedAt")
VALUES ('60000000-0000-0000-0000-000000000001','40000000-0000-0000-0000-000000000001','Demo inspection',3,1,0,now(),now(),now());
DO $$
DECLARE actual text;
BEGIN
  BEGIN
    UPDATE assets SET "PurchaseCost"=-1 WHERE "AssetTag"='CI-ASSET';
    RAISE EXCEPTION 'Negative purchase cost accepted';
  EXCEPTION WHEN check_violation THEN
    GET STACKED DIAGNOSTICS actual = CONSTRAINT_NAME;
    IF actual <> 'ck_assets_purchase_cost' THEN RAISE; END IF;
  END;
  BEGIN
    UPDATE assets SET "Status"=99 WHERE "AssetTag"='CI-ASSET';
    RAISE EXCEPTION 'Invalid status accepted';
  EXCEPTION WHEN check_violation THEN
    GET STACKED DIAGNOSTICS actual = CONSTRAINT_NAME;
    IF actual <> 'ck_assets_status' THEN RAISE; END IF;
  END;
  BEGIN
    INSERT INTO asset_allocations ("Id","AssetId","EmployeeId","AllocatedAt","ConditionAtAllocation","CreatedAt","UpdatedAt")
    VALUES ('50000000-0000-0000-0000-000000000002','40000000-0000-0000-0000-000000000001','30000000-0000-0000-0000-000000000001',now(),3,now(),now());
    RAISE EXCEPTION 'Duplicate active allocation accepted';
  EXCEPTION WHEN unique_violation THEN
    GET STACKED DIAGNOSTICS actual = CONSTRAINT_NAME;
    IF actual <> 'ux_allocations_active_asset' THEN RAISE; END IF;
  END;
  BEGIN
    UPDATE asset_allocations SET "ReturnedAt"="AllocatedAt"-interval '1 day';
    RAISE EXCEPTION 'Invalid return date accepted';
  EXCEPTION WHEN check_violation THEN
    GET STACKED DIAGNOSTICS actual = CONSTRAINT_NAME;
    IF actual <> 'ck_allocations_return_date' THEN RAISE; END IF;
  END;
  BEGIN
    UPDATE maintenance_records SET "Cost"=-1;
    RAISE EXCEPTION 'Negative maintenance cost accepted';
  EXCEPTION WHEN check_violation THEN
    GET STACKED DIAGNOSTICS actual = CONSTRAINT_NAME;
    IF actual <> 'ck_maintenance_cost' THEN RAISE; END IF;
  END;
  BEGIN
    DELETE FROM categories WHERE "Name"='CI Equipment';
    RAISE EXCEPTION 'Referenced category deleted';
  EXCEPTION WHEN foreign_key_violation THEN
    GET STACKED DIAGNOSTICS actual = CONSTRAINT_NAME;
    IF actual <> 'FK_assets_categories_CategoryId' THEN RAISE; END IF;
  END;
  RAISE NOTICE 'Six schema constraint assertions passed';
END $$;
ROLLBACK;
