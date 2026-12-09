# MDMS Phase 2 backend and security

Open MeterDataManagementSystem.sln to build the four backend projects. The Backend directory matches team commit a30bc3e. It includes Identity, JWT authorization, password recovery, SMTP delivery, EF Core migrations and management APIs.

Use the [team setup guide](https://github.com/mahima040502/Meter_Database_Management1/blob/a30bc3e/README.md) for PostgreSQL, JWT and SMTP configuration. The first five methods in Tests/test_phase2_integration.py exercise the API against seeded development data. The sixth requires the separate MVC application.
