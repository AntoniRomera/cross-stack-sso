# Convenience targets. Everything runs in Docker — nothing touches the bare
# host (no local dotnet / java / node required).

COMPOSE ?= docker compose

.PHONY: help up down logs build ps restart clean test-dotnet test-java test

help: ## Show this help
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | \
		awk 'BEGIN {FS = ":.*?## "}; {printf "  \033[36m%-14s\033[0m %s\n", $$1, $$2}'

up: ## Build and start the whole stack
	$(COMPOSE) up -d --build

down: ## Stop and remove containers
	$(COMPOSE) down

logs: ## Tail logs from all services
	$(COMPOSE) logs -f

build: ## Build all images
	$(COMPOSE) build

ps: ## Show service status
	$(COMPOSE) ps

restart: ## Restart all services
	$(COMPOSE) restart

clean: ## Stop and remove containers, volumes, and built images
	$(COMPOSE) down -v --rmi local

test-dotnet: ## Run .NET tests inside the SDK container
	docker run --rm -v $(CURDIR)/dotnet-app:/src -w /src \
		mcr.microsoft.com/dotnet/sdk:8.0 dotnet test

test-java: ## Run Java tests inside the JDK container
	docker run --rm -v $(CURDIR)/java-app:/src -w /src \
		eclipse-temurin:21-jdk ./mvnw -B verify

test: test-dotnet test-java ## Run both test suites
