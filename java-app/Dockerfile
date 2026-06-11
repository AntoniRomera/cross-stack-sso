# syntax=docker/dockerfile:1

# ---- build stage ----
FROM eclipse-temurin:21-jdk AS build
WORKDIR /workspace

# Copy the wrapper first and prime the dependency cache so source-only changes
# don't re-download the world. The host needs no Maven — the wrapper fetches it.
COPY .mvn/ .mvn/
COPY mvnw pom.xml ./
RUN chmod +x mvnw && ./mvnw -B -q dependency:go-offline

# Build the app (tests run in CI, skipped here to keep image builds fast).
COPY src/ src/
RUN ./mvnw -B -q clean package -DskipTests

# ---- runtime stage ----
FROM eclipse-temurin:21-jre AS runtime
WORKDIR /app

# Run as a non-root user.
RUN useradd --system --uid 10001 --create-home appuser
USER appuser

COPY --from=build /workspace/target/java-app-1.0.0.jar app.jar

EXPOSE 8080
ENTRYPOINT ["java", "-jar", "/app/app.jar"]
