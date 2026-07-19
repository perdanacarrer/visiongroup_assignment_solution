# VueJS + ExpressJS Assignment — Run Instructions

Tested on macOS and WSL Ubuntu. Requires **Node.js 22+** (24.x recommended)
and **npm 10+**. Check with:
```bash
node -v
npm -v
```
If you need to install/switch versions, [nvm](https://github.com/nvm-sh/nvm)
is the easiest way:
```bash
nvm install 24
nvm use 24
```

> See **SETUP-NOTES.md** in this folder for the bugs found in the upstream
> repos and exactly what was fixed and why — this file only has the commands
> to run.

You will need **3 terminal tabs** running at the same time: the database,
the backend API, and the frontend.

---

## 1. Backend — `express-template`

### 1.1 Install dependencies
```bash
cd vuejs-expressjs/express-template
npm i
cd scripts/dbdeploy
npm i
```

### 1.2 Start the local database (Terminal 1 — leave running)
This spins up a file-backed Postgres-compatible database (pglite) on
`127.0.0.1:5432`.
```bash
cd vuejs-expressjs/express-template/scripts/dbdeploy
npm run serve
```
Leave this running. Open a new terminal for the next steps.

### 1.3 Migrate the database (Terminal 2, one-time)
```bash
cd vuejs-expressjs/express-template/scripts/dbdeploy

# Create the role the newer migrations expect (see SETUP-NOTES.md #3)
node fix-role.mjs

# Apply all pending migrations
npx knex --knexfile db-sample/knexfile.js migrate:latest
```

### 1.4 Seed the database (one-time)
Seeds must run in this exact order (see SETUP-NOTES.md #4):
```bash
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_users.js
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_rbac.js
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_testdata.js
npx knex --knexfile db-sample/knexfile.js seed:run --specific=initial_openfga.js
```
(The last one prints an OpenFGA warning and skips itself — that's expected.)

### 1.5 Run the backend (Terminal 2 — leave running)
```bash
cd vuejs-expressjs/express-template/apps/sample-api
npm run start
```
Verify it's up:
```bash
curl http://127.0.0.1:3000/api/healthcheck
# {"status":"sample-api/healthcheck OK"}
```

---

## 2. Frontend — `vue-antd-template` (Terminal 3)

### 2.1 Install dependencies
```bash
cd vuejs-expressjs/vue-antd-template
npm i
cd apps
npm i
```

### 2.2 Run the frontend
```bash
cd vuejs-expressjs/vue-antd-template/apps
npm run sample
```
Visit **http://127.0.0.1:8080** in your browser.

No `.env` changes are required — `apps/web-sample/envs/.env.development`
already points `VITE_API_URL` at `http://127.0.0.1:3000`, matching the
backend above.

---

## 3. Log in

The login form on `http://127.0.0.1:8080/signin` comes prefilled. Just:

1. Click **Login** (username/password `test` / `test` is prefilled)
2. Click **OTP** (PIN `111111` is prefilled)
3. You should land on **/dashboard**

You can also test the API directly:
```bash
curl -s -X POST http://127.0.0.1:3000/api/auth/login \
  -H "content-type: application/json" -d '{"email":"test","password":"test"}'
# => {"otp":1}

curl -s -i -X POST http://127.0.0.1:3000/api/auth/otp \
  -H "content-type: application/json" -d '{"id":1,"pin":"111111"}'
# => 200 OK with Authorization: Bearer <jwt> header
```

---

## Troubleshooting

| Symptom | Fix |
|---|---|
| `EBADENGINE` warning during `npm i` | Harmless — the app runs fine on Node 22+. Ignore or install Node 24 via nvm. |
| Migration fails with `role "api_role" does not exist` | Run `node fix-role.mjs` in `scripts/dbdeploy` before migrating (step 1.3). |
| Seed fails with a foreign-key error on `user_tenant_roles` | You ran seeds out of order — run them individually as listed in step 1.4, `initial_users.js` first. |
| OTP step returns `{"message":"Error token revoked"}` | You're using an unpatched copy of `express-template` — see SETUP-NOTES.md #5 for the one-line fix (already applied in this zip's copy). |
| Frontend loads but API calls fail / CORS errors | Make sure the backend (step 1.5) is running on port 3000 before loading the frontend. |
| `EADDRINUSE` on port 3000, 5432, or 8080 | Something else is already using that port — stop it, or change the port in the relevant `.env` file and restart. |
