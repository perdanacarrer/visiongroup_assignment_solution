# Assignment Submission

Two independent parts, each in its own folder with its own README:

```
.
├── vuejs-expressjs/     # Part 1: VueJS + ExpressJS Assignment
│   ├── README.md         # <- step-by-step run instructions
│   ├── SETUP-NOTES.md     # bugs found in the upstream repos & fixes applied
│   ├── express-template/  # backend (cloned from es-labs/express-template)
│   └── vue-antd-template/ # frontend (cloned from es-labs/vue-antd-template)
│
└── csharp/               # Part 2: C# Requirements Assignment
    ├── README.md          # <- run / test / deploy instructions
    ├── RestApi/            # REST API
    ├── RestApi.Tests/       # unit tests
    ├── WebSocketServer/      # WebSocket server
    └── deploy/                # systemd unit examples
```

## Quick start

**Part 1 (Vue + Express):** see `vuejs-expressjs/README.md`. Needs Node.js
22+ (24 recommended). No database server to install — it uses an embedded,
file-based Postgres-compatible DB (pglite) that ships with the template.

**Part 2 (C#):** see `csharp/README.md`. Needs the .NET 8 SDK. Runs directly
via `dotnet run`, or via Docker — both documented.

## What's *not* included

`node_modules/`, `bin/`, `obj/`, and `.git` folders were stripped out to keep
this zip small — run the install commands in each README to regenerate them.

## Honesty notes

- The Vue/Express repos had a few real bugs in their current state on
  GitHub (out-of-date README instructions, a migration that assumes a DB
  role which doesn't exist yet, a seed-order dependency issue, and a
  type-coercion bug in the OTP login flow). All of them are documented and
  fixed — see `vuejs-expressjs/SETUP-NOTES.md` for the full story with root
  causes.
- The C# projects were written without access to a local .NET SDK to
  compile-check them, so please run `dotnet build` as your first step and
  flag anything that needs a tweak.
