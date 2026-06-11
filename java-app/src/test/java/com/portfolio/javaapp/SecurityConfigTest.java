package com.portfolio.javaapp;

import static org.springframework.security.test.web.servlet.request.SecurityMockMvcRequestPostProcessors.jwt;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.boot.test.context.TestConfiguration;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Primary;
import org.springframework.security.oauth2.client.registration.ClientRegistration;
import org.springframework.security.oauth2.client.registration.ClientRegistrationRepository;
import org.springframework.security.oauth2.client.registration.InMemoryClientRegistrationRepository;
import org.springframework.security.oauth2.core.AuthorizationGrantType;
import org.springframework.security.oauth2.jwt.JwtDecoder;
import org.springframework.security.oauth2.jwt.NimbusJwtDecoder;
import org.springframework.test.context.ActiveProfiles;
import org.springframework.test.web.servlet.MockMvc;

import javax.crypto.spec.SecretKeySpec;

/**
 * Boots the full Spring context against the security filter chains defined in
 * {@link com.portfolio.javaapp.config.SecurityConfig} and asserts the real
 * authorization rules:
 *
 * <ul>
 *   <li>{@code /actuator/health} is public (needed by the Docker healthcheck);</li>
 *   <li>{@code /api/profile} returns 401 without a token (resource server is
 *       enforcing);</li>
 *   <li>{@code /api/profile} returns the principal's claims when a valid JWT is
 *       presented, exercising the cross-stack contract end-to-end through the
 *       filter chain (no controller mocking).</li>
 * </ul>
 *
 * A symmetric {@link JwtDecoder} is supplied so no live Keycloak/JWKS endpoint
 * is contacted; combined with Spring Security's {@code jwt()} post-processor the
 * decoder is never actually invoked, but the bean satisfies context startup.
 */
@SpringBootTest
@AutoConfigureMockMvc
@ActiveProfiles("test")
class SecurityConfigTest {

    @Autowired
    private MockMvc mockMvc;

    @TestConfiguration
    static class TestBeans {
        @Bean
        @Primary
        JwtDecoder testJwtDecoder() {
            // 256-bit symmetric key — only used to satisfy the bean graph; the
            // jwt() request post-processor injects a pre-built Authentication so
            // this decoder is not exercised by the assertions below.
            byte[] secret = "0123456789abcdef0123456789abcdef".getBytes();
            return NimbusJwtDecoder
                    .withSecretKey(new SecretKeySpec(secret, "HmacSHA256"))
                    .build();
        }

        /**
         * Hand-built client registration so Boot's auto-config does NOT perform
         * OIDC discovery against a (non-existent in CI) Keycloak. Defining this
         * bean makes {@code OAuth2ClientRegistrationRepositoryConfiguration} back
         * off via {@code @ConditionalOnMissingBean}.
         */
        @Bean
        ClientRegistrationRepository clientRegistrationRepository() {
            ClientRegistration keycloak = ClientRegistration.withRegistrationId("keycloak")
                    .clientId("java-app")
                    .clientSecret("test-secret")
                    .authorizationGrantType(AuthorizationGrantType.AUTHORIZATION_CODE)
                    .redirectUri("{baseUrl}/login/oauth2/code/{registrationId}")
                    .scope("openid")
                    .authorizationUri("http://localhost:0/realms/portfolio/protocol/openid-connect/auth")
                    .tokenUri("http://localhost:0/realms/portfolio/protocol/openid-connect/token")
                    .jwkSetUri("http://localhost:0/realms/portfolio/protocol/openid-connect/certs")
                    .userInfoUri("http://localhost:0/realms/portfolio/protocol/openid-connect/userinfo")
                    .userNameAttributeName("preferred_username")
                    .build();
            return new InMemoryClientRegistrationRepository(keycloak);
        }
    }

    @Test
    void healthEndpointIsPublic() throws Exception {
        mockMvc.perform(get("/actuator/health"))
                .andExpect(status().isOk());
    }

    @Test
    void apiProfileRequiresAuthentication() throws Exception {
        mockMvc.perform(get("/api/profile"))
                .andExpect(status().isUnauthorized());
    }

    @Test
    void apiProfileReturnsClaimsForValidJwt() throws Exception {
        mockMvc.perform(get("/api/profile")
                        .with(jwt().jwt(builder -> builder
                                .subject("sub-123")
                                .claim("preferred_username", "demo")
                                .claim("email", "demo@example.com"))))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.subject").value("sub-123"))
                .andExpect(jsonPath("$.username").value("demo"))
                .andExpect(jsonPath("$.email").value("demo@example.com"));
    }
}
