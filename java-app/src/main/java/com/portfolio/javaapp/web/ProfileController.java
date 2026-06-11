package com.portfolio.javaapp.web;

import java.util.Collection;
import java.util.List;
import java.util.Map;

import org.springframework.http.MediaType;
import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.security.oauth2.jwt.Jwt;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;

/**
 * The cross-stack endpoint. The .NET app calls this with the user's Keycloak
 * access token as a Bearer credential; Spring Security validates the JWT and
 * this controller returns the authenticated principal's claims.
 */
@RestController
public class ProfileController {

    @GetMapping(value = "/api/profile", produces = MediaType.APPLICATION_JSON_VALUE)
    public ProfileResponse profile(@AuthenticationPrincipal Jwt jwt) {
        return new ProfileResponse(
                jwt.getSubject(),
                jwt.getClaimAsString("preferred_username"),
                jwt.getClaimAsString("email"),
                jwt.getIssuer() != null ? jwt.getIssuer().toString() : null,
                roles(jwt),
                scopes(jwt));
    }

    @SuppressWarnings("unchecked")
    private static List<String> roles(Jwt jwt) {
        Map<String, Object> realmAccess = jwt.getClaim("realm_access");
        if (realmAccess == null) {
            return List.of();
        }
        Object roles = realmAccess.get("roles");
        if (roles instanceof Collection<?> c) {
            return c.stream().filter(java.util.Objects::nonNull).map(Object::toString).toList();
        }
        return List.of();
    }

    private static List<String> scopes(Jwt jwt) {
        String scope = jwt.getClaimAsString("scope");
        if (scope == null || scope.isBlank()) {
            return List.of();
        }
        return List.of(scope.trim().split("\\s+"));
    }
}
