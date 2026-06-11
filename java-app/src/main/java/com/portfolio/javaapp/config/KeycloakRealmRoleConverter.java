package com.portfolio.javaapp.config;

import java.util.ArrayList;
import java.util.Collection;
import java.util.Collections;
import java.util.List;
import java.util.Map;

import org.springframework.core.convert.converter.Converter;
import org.springframework.security.core.GrantedAuthority;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.oauth2.jwt.Jwt;

/**
 * Converts Keycloak's {@code realm_access.roles} and
 * {@code resource_access.java-app.roles} claims into Spring Security
 * {@code ROLE_*} authorities. Keycloak does not emit {@code scope}/role claims
 * in the Spring-default shape, so this bridges the two.
 */
public class KeycloakRealmRoleConverter implements Converter<Jwt, Collection<GrantedAuthority>> {

    private static final String ROLE_PREFIX = "ROLE_";

    private final String resourceClientId;

    public KeycloakRealmRoleConverter(String resourceClientId) {
        this.resourceClientId = resourceClientId;
    }

    @Override
    public Collection<GrantedAuthority> convert(Jwt jwt) {
        List<GrantedAuthority> authorities = new ArrayList<>();

        for (String role : realmRoles(jwt)) {
            authorities.add(new SimpleGrantedAuthority(ROLE_PREFIX + role));
        }
        for (String role : clientRoles(jwt)) {
            authorities.add(new SimpleGrantedAuthority(ROLE_PREFIX + role));
        }
        return authorities;
    }

    @SuppressWarnings("unchecked")
    private Collection<String> realmRoles(Jwt jwt) {
        Map<String, Object> realmAccess = jwt.getClaim("realm_access");
        if (realmAccess == null) {
            return Collections.emptyList();
        }
        Object roles = realmAccess.get("roles");
        return roles instanceof Collection<?> c ? toStringList(c) : Collections.emptyList();
    }

    @SuppressWarnings("unchecked")
    private Collection<String> clientRoles(Jwt jwt) {
        Map<String, Object> resourceAccess = jwt.getClaim("resource_access");
        if (resourceAccess == null) {
            return Collections.emptyList();
        }
        Object client = resourceAccess.get(resourceClientId);
        if (!(client instanceof Map<?, ?> clientMap)) {
            return Collections.emptyList();
        }
        Object roles = clientMap.get("roles");
        return roles instanceof Collection<?> c ? toStringList(c) : Collections.emptyList();
    }

    private static List<String> toStringList(Collection<?> values) {
        List<String> result = new ArrayList<>(values.size());
        for (Object value : values) {
            if (value != null) {
                result.add(value.toString());
            }
        }
        return result;
    }
}
