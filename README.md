# MDMS Phase 2 backend and security

Open MeterDataManagementSystem.sln to build the four backend projects. The Backend directory matches team commit a30bc3e. It includes Identity, JWT authorization, password recovery, SMTP delivery, EF Core migrations and management APIs.

Use the [team setup guide](https://github.com/mahima040502/Meter_Database_Management1/blob/a30bc3e/README.md) for PostgreSQL, JWT and SMTP configuration. The first five methods in Tests/test_phase2_integration.py exercise the API against seeded development data. The sixth requires the separate MVC application.

## Phase 3 bulk meter commands

Start the backend stack with Docker Compose. Set MDMS_DB_PASSWORD and MDMS_RABBIT_PASSWORD to random alphanumeric passwords and MDMS_JWT_KEY to a random signing key of at least 32 characters in your shell. Run `docker compose -f compose.backend.yml up --build -d`. PostgreSQL and RabbitMQ use named volumes. The API applies EF migrations on startup and listens at http://localhost:5081. For a new demo database, follow the Phase 2 development account seeding instructions with the same database configuration. Stop with `docker compose -f compose.backend.yml down`.

With a Phase 2 Enterprise Admin or Zone Admin bearer token, POST `/api/meter-commands/bulk` with `{"commandType":"Ping","meterIds":[1,2]}`, substituting real meter IDs. The other supported command is `RequestLatestReading`. The API checks every meter against the authenticated zone before saving. HTTP 202 includes a Location header for the summary. Append `/commands` to the summary URL for individual results. A batch accepts up to 500 distinct meters.

The API polls persisted Pending commands and publishes durable messages with broker confirmation. The worker uses the command ID to write a single terminal result, including after redelivery. Offline pings and missing readings finish as Failed. New commands remain Pending while the broker is unavailable.

Run `dotnet run --project Tests/MeterCommandChecks` for input and simulator checks. For a running seeded system, submit both command types, poll until all meters reach a terminal state, and try a mixed-zone batch with a Zone Admin token. It should return 403 and create no request.
