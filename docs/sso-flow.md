# SSO flow & the localhost/keycloak issuer split

This document explains exactly how single sign-on and single logout work across
the .NET and Java apps, and the one piece of configuration that makes it all
hang together: the **dual-URL (front-channel vs back-channel) issuer handling**.

## The components

| Component | Browser URL | In-network URL |
|-----------|-------------|----------------|
| Keycloak  | `http://localhost:8080` | `http://keycloak:8080` |
| .NET app  | `http://localhost:5000` | `http://dotnet-app:8080` |
| Java app  | `http://localhost:8081` | `http://java-app:8080` |

## The core problem

OIDC has two kinds of traffic:

- **Front-channel** — redirects that happen *in the browser* (login redirect to
  Keycloak, the callback back to the app, the logout redirect). These URLs must
  be reachable by the browser, i.e. `localhost`.
- **Back-channel** — server-to-server HTTP the apps make directly to Keycloak
  (OIDC discovery, the token exchange, fetching JWKS signing keys, userinfo).
  Inside Docker these must use `keycloak:8080`, because `localhost` from inside
  a container is the container itself, not Keycloak.

On top of that, the JWT `iss` claim and the OIDC discovery `issuer` must be a
single, consistent value, or token validation fails. If Keycloak advertised
`keycloak:8080` as the issuer, the browser-issued tokens would carry an issuer
the browser can't reach; if it advertised `localhost:8080`, servers couldn't do
back-channel calls to that host.

## The resolution (Keycloak 26 hostname v2)

```yaml
KC_HOSTNAME: http://localhost:8080
KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
```

- `KC_HOSTNAME` pins the **front-channel** URLs and the **issuer** to
  `http://localhost:8080/realms/portfolio`. This is the `iss` every token
  carries, and it's what both apps validate against.
- `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true` lets Keycloak serve back-channel
  endpoints (token, JWKS, userinfo) relative to whatever host the *requesting
  server* used. So when an app fetches the discovery document from
  `http://keycloak:8080/...`, the token/JWKS endpoints in that document come
  back as `http://keycloak:8080/...`, while the `issuer` field stays
  `http://localhost:8080/...`.

### How each app uses it

**.NET (`Program.cs`)**
- `Authority = http://localhost:8080/realms/portfolio` (the validated issuer).
- `MetadataAddress = http://keycloak:8080/realms/portfolio/.well-known/openid-configuration`
  (back-channel discovery).
- `TokenValidationParameters.ValidIssuer = http://localhost:8080/realms/portfolio`.
- `RequireHttpsMetadata = false` (local demo, plain HTTP).
- Token exchange and JWKS calls follow the endpoints from the discovery doc,
  which resolve to `keycloak:8080` thanks to backchannel-dynamic.

**Java (`application.yml`)**
- `resourceserver.jwt.issuer-uri = http://localhost:8080/realms/portfolio`
  (validated issuer).
- `resourceserver.jwt.jwk-set-uri = http://keycloak:8080/realms/portfolio/protocol/openid-connect/certs`
  (back-channel JWKS — the split that keeps key fetching in-network).
- For the browser login (`oauth2Login`), `authorization-uri` points at
  `localhost:8080` (front-channel redirect) while `token-uri`, `jwk-set-uri`,
  and `user-info-uri` point at `keycloak:8080` (back-channel).

## True SSO walk-through

1. Open the .NET app at `http://localhost:5000` and click **Login**.
2. You are redirected (front-channel) to Keycloak at `http://localhost:8080`.
   Sign in once as `demo` / `demo`.
3. Keycloak sets its **SSO session cookie** for `localhost:8080` and redirects
   you back to the .NET app, now authenticated.
4. In the **same browser**, open the Java app at `http://localhost:8081` and
   click **Login**. The redirect to Keycloak finds the existing SSO session and
   **immediately returns you authenticated — no second password prompt**. That
   is single sign-on.
5. Visit `/claims` on either app to see the claims from the shared identity.

## Cross-stack token propagation (.NET → Java)

1. In the .NET app, open **Call Java API** and click the button.
2. The .NET app reads the **access token** it received from Keycloak
   (`SaveTokens = true`) and sends it as `Authorization: Bearer <token>` to the
   Java app's `GET /api/profile`.
3. The Java resource server validates that same JWT (same issuer, same signing
   keys) and returns the principal's claims. A successful response proves both
   stacks trust the one Keycloak-issued token.

## Single logout walk-through

1. Click **Logout** on **either** app.
2. That app performs **RP-initiated logout**: it clears its own session and
   redirects the browser to Keycloak's `end-session` endpoint (with
   `id_token_hint` and `post_logout_redirect_uri`).
3. Keycloak destroys the **shared SSO session**.
4. Go back to the **other** app and click anything protected — because the
   shared Keycloak session is gone, you are forced to log in again. One logout
   ended both. That is single logout.
