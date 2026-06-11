package com.portfolio.javaapp.config;

import static org.assertj.core.api.Assertions.assertThat;

import java.time.Instant;
import java.util.Collection;
import java.util.List;
import java.util.Map;

import org.junit.jupiter.api.Test;
import org.springframework.security.core.GrantedAuthority;
import org.springframework.security.oauth2.jwt.Jwt;

/**
 * Pure unit tests for the Keycloak -> Spring authority mapping. No mocking
 * framework: we build real {@link Jwt} values and assert the converter emits
 * the expected {@code ROLE_*} authorities from both {@code realm_access} and
 * {@code resource_access.<client>}.
 */
class KeycloakRealmRoleConverterTest {

    private final KeycloakRealmRoleConverter converter =
            new KeycloakRealmRoleConverter("java-app");

    private static Jwt jwtWithClaims(Map<String, Object> claims) {
        Jwt.Builder builder = Jwt.withTokenValue("token")
                .header("alg", "RS256")
                .issuedAt(Instant.now())
                .expiresAt(Instant.now().plusSeconds(300))
                .subject("user-1");
        claims.forEach(builder::claim);
        return builder.build();
    }

    @Test
    void mapsRealmRolesToPrefixedAuthorities() {
        Jwt jwt = jwtWithClaims(Map.of(
                "realm_access", Map.of("roles", List.of("user", "admin"))));

        Collection<GrantedAuthority> authorities = converter.convert(jwt);

        assertThat(authorities)
                .extracting(GrantedAuthority::getAuthority)
                .containsExactlyInAnyOrder("ROLE_user", "ROLE_admin");
    }

    @Test
    void mapsClientRolesForConfiguredResourceId() {
        Jwt jwt = jwtWithClaims(Map.of(
                "resource_access",
                Map.of("java-app", Map.of("roles", List.of("api-caller")))));

        Collection<GrantedAuthority> authorities = converter.convert(jwt);

        assertThat(authorities)
                .extracting(GrantedAuthority::getAuthority)
                .containsExactly("ROLE_api-caller");
    }

    @Test
    void ignoresClientRolesForOtherClients() {
        Jwt jwt = jwtWithClaims(Map.of(
                "resource_access",
                Map.of("some-other-client", Map.of("roles", List.of("nope")))));

        Collection<GrantedAuthority> authorities = converter.convert(jwt);

        assertThat(authorities).isEmpty();
    }

    @Test
    void combinesRealmAndClientRoles() {
        Jwt jwt = jwtWithClaims(Map.of(
                "realm_access", Map.of("roles", List.of("user")),
                "resource_access", Map.of("java-app", Map.of("roles", List.of("api-caller")))));

        Collection<GrantedAuthority> authorities = converter.convert(jwt);

        assertThat(authorities)
                .extracting(GrantedAuthority::getAuthority)
                .containsExactlyInAnyOrder("ROLE_user", "ROLE_api-caller");
    }

    @Test
    void returnsEmptyWhenNoRoleClaimsPresent() {
        Jwt jwt = jwtWithClaims(Map.of("preferred_username", "demo"));

        assertThat(converter.convert(jwt)).isEmpty();
    }
}
