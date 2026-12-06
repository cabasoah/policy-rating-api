# Policy Rating API

**A back-end web service that calculates car insurance prices, built in C# and .NET with automated tests and continuous integration.**

![CI](../../actions/workflows/ci.yml/badge.svg)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Tests](https://img.shields.io/badge/tests-38%20passing-brightgreen)

## At a glance

| | |
|---|---|
| **What it does** | Works out the yearly price of a car insurance policy from the vehicle, the driver's age and their claims history, and saves each quote so it can be looked up later. |
| **Skills shown** | C# and .NET 10, ASP.NET Core Web API, REST API design, SQL databases (SQLite with Entity Framework Core), test-driven development, xUnit, continuous integration with GitHub Actions |
| **Quality** | 38 automated tests (17 unit tests, 21 end-to-end tests), run automatically on every code change |

## The problem it solves

Insurers price a policy by starting from a base price and adjusting it for risk. A young driver or someone with past claims pays more. This service puts those pricing rules behind a web API, an interface that other software, such as a quote form on a website, can call over the internet.

The caller sends three facts: vehicle type, driver age and the number of claims in the last five years. The service returns the price and a breakdown showing how it was reached, so the result can be explained to a customer or checked by an auditor.

## Engineering highlights

- **No duplicate quotes on retries.** Networks fail, and apps retry. Each request carries a unique key. If the same request arrives twice, the service returns the original quote instead of creating a second one. If the key is reused with different details, the service rejects it. (The technical term is *idempotency*.)
- **Exact money arithmetic.** Prices are calculated with exact decimal numbers, not floating-point numbers, which can introduce small rounding errors. Rounding follows one explicit, documented rule.
- **Clear errors for bad input.** Requests with an unknown vehicle, an out-of-range age or a negative claim count are rejected with a message saying exactly which field is wrong. Errors use the industry-standard RFC 7807 format.
- **Tests written first.** Every pricing rule had a failing test before the code was written, including every age and claims boundary (24, 25, 64, 65; 0, 1, 2 claims). The end-to-end tests call the real service against a real database.
- **Automated checks on every change.** GitHub Actions builds the project and runs all tests on every push, so a broken change is caught straight away.

## Rating rules

**Premium = base price × age factor × claims factor**, rounded to 2 decimal places (half-cents round up).

| Vehicle type | Base annual premium |
|--------------|--------------------:|
| Sedan        | 900.00 |
| SUV          | 1100.00 |
| Truck        | 1300.00 |

| Driver age | Age factor |
|------------|-----------:|
| 16–24      | 1.40 |
| 25–64      | 1.00 |
| 65–100     | 1.15 |

| Claims in last 5 years | Claims factor |
|------------------------|--------------:|
| 0                      | 1.00 |
| 1                      | 1.25 |
| 2 or more              | 1.60 |

For example, a 24-year-old with one claim driving a Sedan pays 900.00 × 1.40 × 1.25 = **1575.00**.

## Try it yourself

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet test                                  # run all 38 tests
dotnet run --project src/PolicyRating.Api    # start the API on http://localhost:5211
```

**Get a quote.** This returns `201 Created`:

```bash
curl -i -X POST http://localhost:5211/api/quotes \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: 7c9e6679-7425-40de-944b-e07fc1f90ae7" \
  -d '{"vehicleType":"Sedan","driverAge":24,"claimsLastFiveYears":1}'
```

```json
{
  "quoteId": "3f2b8c1e-5d4a-4f6b-9c0d-1a2b3c4d5e6f",
  "premium": 1575.00,
  "breakdown": { "base": 900.00, "ageFactor": 1.40, "claimsFactor": 1.25 },
  "createdAt": "2026-12-06T10:15:30.1234567+00:00"
}
```

What happens next depends on what you send:
- **The same request again with the same key** returns the original quote with `200 OK`. No duplicate is created.
- **The same key with different details** (for example `"claimsLastFiveYears":2`) returns `409 Conflict`.
- **Invalid input** (for example `"driverAge":15`) returns `400 Bad Request` with the reason.

**Look up a saved quote.** This returns `200 OK`, or `404 Not Found` if the id doesn't exist:

```bash
curl -i http://localhost:5211/api/quotes/3f2b8c1e-5d4a-4f6b-9c0d-1a2b3c4d5e6f
```

## Technical design

| Endpoint | Purpose | Responses |
|----------|---------|-----------|
| `POST /api/quotes` | Calculate and save a quote. Requires an `Idempotency-Key` header. | `201` created, `200` replay, `400` invalid, `409` key conflict |
| `GET /api/quotes/{id}` | Fetch a saved quote | `200`, `404` |

How it works:
- **Idempotency.** Each quote stores its `Idempotency-Key`, which has a unique index, and a SHA-256 hash of the *normalised* request. Whitespace, property order or vehicle-type casing don't make two bodies "different". If two requests with the same key race, the unique index rejects the second insert, and that request is answered as a replay.
- **Pure calculator.** `PremiumCalculator` has no dependencies, so every boundary and the rounding rule are covered by fast unit tests. The controller looks up the base price from the database rate table.
- **Validation.** Field checks use data annotations. The vehicle type is checked against the rate table, case-insensitively, and only after the field checks pass. All errors are `application/problem+json`.
- **Database.** On startup the API creates `rating.db` and seeds the rate table. There are no migrations, so after changing the schema, delete `rating.db` and the API recreates it.
- **Tests.** Integration tests use `WebApplicationFactory` to run the full HTTP pipeline against a throwaway SQLite file, not an in-memory fake.

```
src/PolicyRating.Api/        Web API (controllers, EF Core, rating calculator)
tests/PolicyRating.Tests/    Unit/ (calculator) and Integration/ (HTTP endpoints)
.github/workflows/ci.yml     Restore, build and test on every push and pull request
```

## How I built this

I built this project with [Claude Code](https://claude.com/claude-code), an AI coding assistant, and directed the work myself:

- **I set the rules.** I wrote the engineering standards in [CLAUDE.md](CLAUDE.md) (exact decimal money, explicit rounding, standard error responses, no logging of request bodies, tests first) and the specification for the pricing rules and endpoints.
- **I approved the design before any code.** The solution structure and the full list of tests were proposed and agreed first.
- **The work was test-first, in small steps.** Each rule got a failing test, then the code to make it pass. `dotnet test` ran after every step, and no step started while a test was failing.
- **Testing caught what unit tests missed.** Running the API by hand showed that prices read back from the database had lost their trailing zeros (`1575.0` instead of `1575.00`). A test reproducing the problem was added first, then the fix.
