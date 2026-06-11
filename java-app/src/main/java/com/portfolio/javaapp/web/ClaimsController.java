package com.portfolio.javaapp.web;

import java.util.Map;
import java.util.TreeMap;

import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.security.oauth2.core.oidc.user.OidcUser;
import org.springframework.stereotype.Controller;
import org.springframework.ui.Model;
import org.springframework.web.bind.annotation.GetMapping;

/**
 * Protected web view (the Java app's own SSO login view) that renders the
 * logged-in user's OIDC claims as a Thymeleaf page.
 */
@Controller
public class ClaimsController {

    @GetMapping("/claims")
    public String claims(@AuthenticationPrincipal OidcUser user, Model model) {
        // Sort claims for stable, readable display.
        Map<String, Object> claims = new TreeMap<>(user.getClaims());
        model.addAttribute("username", user.getPreferredUsername());
        model.addAttribute("claims", claims);
        return "claims";
    }
}
