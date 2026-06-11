package com.portfolio.javaapp.web;

import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.security.oauth2.core.oidc.user.OidcUser;
import org.springframework.stereotype.Controller;
import org.springframework.ui.Model;
import org.springframework.web.bind.annotation.GetMapping;

/**
 * Public landing page with login link and navigation.
 */
@Controller
public class HomeController {

    @GetMapping("/")
    public String home(@AuthenticationPrincipal OidcUser user, Model model) {
        boolean authenticated = user != null;
        model.addAttribute("authenticated", authenticated);
        model.addAttribute("username", authenticated ? user.getPreferredUsername() : null);
        return "index";
    }
}
