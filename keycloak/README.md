# Keycloak realm export

`realm-export.json` defines the **`portfolio`** realm and is imported on startup
via `start-dev --import-realm` (the file is mounted into
`/opt/keycloak/data/import/`).

## What the realm contains

- Two **confidential** OIDC clients:
  - `dotnet-app` — redirect `http://localhost:5000/signin-oidc`,
    post-logout `http://localhost:5000/signout-callback-oidc`.
  - `java-app` — redirect `http://localhost:8081/login/oauth2/code/keycloak`,
    post-logout `http://localhost:8081/`.
  - Both use `client-secret` auth; secrets are **LOCAL DEMO ONLY** and must
    match the values in the repo `.env`.
- Realm roles `user` and `viewer`, assigned to the demo user, so the `/claims`
  views show `realm_access.roles`.
- Protocol mappers so access/ID tokens carry `preferred_username`, `email`, and
  `realm_access.roles`.
- Demo user **`demo` / `demo`** (enabled, email verified, non-temporary
  password).

## The localhost-vs-keycloak issuer detail

The browser reaches Keycloak at `http://localhost:8080`, while the .NET and
Java containers reach it at `http://keycloak:8080`. For SSO to work the token
`iss` and the OIDC discovery `issuer` must be consistent for the browser, while
servers must still be able to make back-channel calls.

This is solved with Keycloak 26 **hostname v2**:

```yaml
KC_HOSTNAME: http://localhost:8080
KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
```

- Front-channel URLs and the issuer become
  `http://localhost:8080/realms/portfolio` (what the browser and tokens see).
- Back-channel calls resolve dynamically, so the apps can talk to
  `http://keycloak:8080/...` for discovery / token / JWKS.

The apps therefore validate the issuer `http://localhost:8080/realms/portfolio`
but point their metadata/JWKS URLs at `http://keycloak:8080/...`. See
`docs/sso-flow.md` for the full explanation.

## Re-exporting after editing in the admin console

If you tweak the realm in the admin console (http://localhost:8080, admin/admin)
and want to persist the changes back to `realm-export.json`:

```bash
docker compose exec keycloak \
  /opt/keycloak/bin/kc.sh export \
  --dir /tmp/export --realm portfolio --users realm_file
docker compose cp keycloak:/tmp/export/portfolio-realm.json \
  ./keycloak/realm-export.json
```

Review the diff before committing — exports include generated IDs and timestamps
you may want to drop, and make sure no real secrets leak in.
