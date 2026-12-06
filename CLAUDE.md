# Policy Rating API

## Purpose
A small ASP.NET Core Web API that calculates auto insurance premiums from a rate table.
Project showing C#/.NET, Web API design, SQL, testing and CI.

## Stack
- C# with the installed LTS .NET SDK, ASP.NET Core Web API (controllers, not minimal APIs)
- Entity Framework Core with SQLite (file: rating.db)
- xUnit for unit and integration tests (WebApplicationFactory)
- GitHub Actions for CI

## Rules
- Keep the project small: one Web API project and one test project in a solution.
- Money is always decimal, never double. Round premiums to 2 decimal places using banker's rounding only if stated; otherwise MidpointRounding.AwayFromZero.
- Validate all input and return RFC 7807 problem details for errors (400 for bad input, 404 for missing, 409 for idempotency conflicts).
- Never log full request bodies.
- Write the test first for every rule in the rating logic, then the code.
- Make small changes one at a time and run `dotnet test` after each. Do not move on while any test fails.
- Explain any design decision in a short comment only where it is not obvious.