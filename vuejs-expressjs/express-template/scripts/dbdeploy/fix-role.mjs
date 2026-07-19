import { PGlite } from '@electric-sql/pglite';
const db = new PGlite('./db-sample/dev.db');
await db.query(`DO $$ BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'api_role') THEN
    CREATE ROLE api_role;
  END IF;
END $$;`);
console.log('done');
await db.close();
