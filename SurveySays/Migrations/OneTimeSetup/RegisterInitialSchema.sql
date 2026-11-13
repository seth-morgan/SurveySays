DO $$
BEGIN
    IF to_regclass('public."AspNetUsers"') IS NULL
       OR to_regclass('public."Questions"') IS NULL
       OR to_regclass('public."Responses"') IS NULL THEN
        RAISE EXCEPTION
            'This database does not appear to be the original SurveySays schema.';
    END IF;
END $$;

CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
SELECT '20261112235011_InitialSchema', '10.0.12'
WHERE NOT EXISTS (
    SELECT 1
    FROM "__EFMigrationsHistory"
    WHERE "MigrationId" = '20261112235011_InitialSchema'
);

SELECT *
FROM "__EFMigrationsHistory"
WHERE "MigrationId" = '20261112235011_InitialSchema';