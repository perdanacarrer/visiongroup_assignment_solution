# Setup Notes — VueJS + ExpressJS Assignment

This documents exactly what was done to get `express-template` and
`vue-antd-template` running locally, including a few real bugs/gaps found
in the upstream repos (as cloned on 2026-07-19) and how they were fixed.
Follow **README.md** in this folder for the step-by-step run instructions —
this file is background/reference only.

## Backend (`express-template`)

### 1. Node version
The root `package.json` pins `"node": "24.13.0"`. It was tested and runs fine
on Node 22.x too (npm just prints an `EBADENGINE` warning, not a hard
failure). If you have Node 24 installed, even better — no changes needed
either way.

### 2. Database migrations — README is out of date
`scripts/dbdeploy/READMD.md` says to run:
```bash
npx knex --knexfile db-sample/knexfile.js migrate:up   # x2, "since there are 2 files"
```
The repo has since grown to **9** migration files. Running `migrate:up` twice
leaves 7 migrations un-applied. Use `migrate:latest` instead, which applies
everything pending in one go (see README.md in this folder).

### 3. Migration bug — missing `api_role`
One of the newer migrations (`20260415120000_audit_log.js`) runs
`REVOKE UPDATE, DELETE ON audit_log FROM api_role`, assuming a Postgres role
called `api_role` already exists. On a fresh pglite database it doesn't, and
the migration fails with:
```
error: REVOKE UPDATE, DELETE ON audit_log FROM api_role - role "api_role" does not exist
```
**Fix applied:** before running migrations, we create the missing role
directly against the pglite file:
```js
// scripts/dbdeploy/fix-role.mjs (included in this folder)
import { PGlite } from '@electric-sql/pglite';
const db = new PGlite('./db-sample/dev.db');
await db.query(`DO $$ BEGIN
  IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'api_role') THEN
    CREATE ROLE api_role;
  END IF;
END $$;`);
await db.close();
```
This is a one-time step per fresh database (see README.md).

### 4. Seed order bug
`knex seed:run` runs every file in `seeds/` **alphabetically**. The seed
files are:
```
initial_openfga.js
initial_rbac.js       <-- needs users to already exist (comment says so!)
initial_testdata.js
initial_users.js      <-- creates the users
```
Alphabetically, `initial_rbac.js` runs *before* `initial_users.js`, so it
fails with a foreign-key violation (`user_tenant_roles_user_id_foreign`).

**Fix applied:** run the seeds individually, in dependency order:
```bash
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_users.js
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_rbac.js
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_testdata.js
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_openfga.js
```
The `initial_openfga.js` seed will print a warning that it can't reach an
OpenFGA server and skip itself — that's expected and harmless; OpenFGA is
an optional authorization backend not required for basic login (RBAC via
the SQL tables is what's actually used).

### 5. Login bug — OTP step 500s with "Error token revoked"
After fixing the DB, `POST /api/auth/login` (step 1) works fine. But
`POST /api/auth/otp` (step 2, the one that actually issues the JWT) failed
every time with:
```json
{"message":"Error token revoked"}
```
The real underlying error, visible in the server logs, was:
```
TypeError: key.startsWith is not a function
```
Root cause: `common/compiled/node/auth/keyv.js` calls
`keyv.set(id, refresh_token)` where `id` is the **numeric** database user
id. The `keyv` package's internal namespacing logic calls `key.startsWith(...)`
on whatever key you give it, which throws when `key` is a number instead of
a string.

**Fix applied** in `common/compiled/node/auth/keyv.js` — coerce the id to a
string before handing it to Keyv:
```js
const setRefreshToken   = async (id, refresh_token) => keyv.set(String(id), refresh_token);
const getRefreshToken   = async id => keyv.get(String(id));
const revokeRefreshToken = async id => keyv.delete(String(id));
```
This fix is already applied in the copy of `express-template` in this zip.
With it, login + OTP works end-to-end and returns a valid JWT:
```bash
curl -s -X POST http://127.0.0.1:3000/api/auth/login \
  -H "content-type: application/json" -d '{"email":"test","password":"test"}'
# => {"otp":1}

curl -s -i -X POST http://127.0.0.1:3000/api/auth/otp \
  -H "content-type: application/json" -d '{"id":1,"pin":"111111"}'
# => 200 OK, Authorization: Bearer <jwt>, refresh_token: <token>
```

## Frontend (`vue-antd-template`)

No code changes were needed. `apps/web-sample/envs/.env.development` already
points `VITE_API_URL` at `http://127.0.0.1:3000`, which matches the backend's
default port, so once the backend above is running and seeded correctly, the
frontend's built-in login form (prefilled with `test` / `test` / OTP
`111111`) logs in and lands on the Dashboard.

## Credentials

| Field    | Value    |
|----------|----------|
| Username | `test`   |
| Password | `test`   |
| OTP PIN  | `111111` |
