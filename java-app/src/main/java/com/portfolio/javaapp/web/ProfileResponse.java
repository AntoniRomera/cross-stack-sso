package com.portfolio.javaapp.web;

import java.util.List;

/**
 * JSON shape returned by {@code GET /api/profile}. This is the contract the
 * .NET app deserializes when it forwards its Keycloak access token here.
 */
public record ProfileResponse(
        String subject,
        String username,
        String email,
        String issuer,
        List<String> roles,
        List<String> scopes) {
}
