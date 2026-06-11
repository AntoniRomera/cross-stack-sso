package com.portfolio.javaapp;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;

/**
 * Entry point for the Spring Boot 3 app: an OAuth2 resource server
 * ({@code /api/**}) plus an OIDC login web view ({@code /}, {@code /claims}),
 * both backed by the same Keycloak realm as the .NET app.
 */
@SpringBootApplication
public class JavaAppApplication {

    public static void main(String[] args) {
        SpringApplication.run(JavaAppApplication.class, args);
    }
}
