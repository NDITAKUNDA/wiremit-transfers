# Wiremit transfers

A small service for sending USD from a customer to one of their saved recipients. A transfer must be
between **10 and 1,000 USD** (inclusive, at most 2 decimal places). The fee is **3% of the amount,
rounded to the cent (half a cent rounds up), with a minimum of 2.00 USD**, and the total is amount +
fee. A transfer is `PENDING`, `PAID`, `FAILED` or `CANCELLED`; only `PENDING` transfers can be
cancelled.

**Stack:** C# ASP.NET Core (.NET 10) API with controllers · PostgreSQL 16 · Npgsql + Dapper · xUnit ·
Docker Compose · GitHub Actions · Angular 22 + Tailwind CSS 4 page.

## Start the service

```bash
cp .env.example .env          # then set DB_PASSWORD in .env
docker compose up --build
```

The API is on **http://localhost:8080** (`API_PORT` in `.env`). On the first start Postgres runs
`db/schema.sql` and `db/seed.sql`. To reset to the seed data (this deletes all data):

```bash
docker compose down -v && docker compose up -d
```

### Try it

The seed gives customer 1 recipients 1 and 2. Transfer 1 is `PAID` and transfer 8 is `PENDING`.

```bash
# Health: 200 {"status":"ok"}
curl -i http://localhost:8080/health

# Create a transfer: 201, Location: /transfers/12, fee 3.00, total 103.00
curl -i -X POST http://localhost:8080/transfers \
  -H "Content-Type: application/json" \
  -d '{"customerId": 1, "recipientId": 2, "amount": 100.00}'

# Invalid amount: 400 {"error":"amount must be between 10 and 1000 USD."}
curl -i -X POST http://localhost:8080/transfers \
  -H "Content-Type: application/json" \
  -d '{"customerId": 1, "recipientId": 2, "amount": 5}'

# Get one transfer: 200 (404 if it doesn't exist)
curl -i http://localhost:8080/transfers/8

# Cancel a PENDING transfer: 200 with status CANCELLED
curl -i -X PATCH http://localhost:8080/transfers/8/cancel

# Cancel a PAID transfer: 409 {"error":"Transfer 1 is PAID. Only PENDING transfers can be cancelled."}
curl -i -X PATCH http://localhost:8080/transfers/1/cancel

# A customer's transfers, newest first, optionally filtered by status (case-insensitive)
curl -i "http://localhost:8080/customers/1/transfers"
curl -i "http://localhost:8080/customers/1/transfers?status=pending"
```

## Web page

```bash
cd webapp
npm install
npx ng serve
```

Open **http://localhost:4200**. The page lists a customer's transfers, filters by status, cancels
`PENDING` transfers, and sends money from a side drawer. It calls the API at `http://localhost:8080`
(set in `webapp/src/app/environments/local.ts`).

The API only accepts browser calls from origins in `CORS_ORIGINS` (comma-separated, default
`http://localhost:4200`). To allow another origin, add `CORS_ORIGINS` to the `api` service's
`environment` in `docker-compose.yml`.

The colours come from wiremit.com. No Wiremit logo is used.

### Gallery

Screenshots of the page against the seed data, in [`docs/screenshots/`](docs/screenshots/).

|                                                                                                               |                                                                                                                     |
| ------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| ![Transfers list](docs/screenshots/01-transfers-list.png) **Transfers list** for customer 1, newest first     | ![Send money drawer](docs/screenshots/02-send-money-drawer.png) **Send money drawer** with fee and total preview    |
| ![Transfer created](docs/screenshots/03-transfer-created.png) **Transfer created:** new row and success toast | ![Validation error](docs/screenshots/04-validation-error.png) **API error** as a toast; the drawer keeps its values |
| ![Transfer cancelled](docs/screenshots/05-transfer-cancelled.png) **Transfer cancelled**                      | ![Filtered by status](docs/screenshots/06-filter-pending.png) **Filtered** to PENDING                               |
| ![Mobile list](docs/screenshots/07-mobile-list.png) **Phone (390px):** list instead of table                  | ![Mobile drawer](docs/screenshots/08-mobile-send-money.png) **Phone:** full-width drawer                            |

## SQL queries

`db/queries.sql` holds the three reporting queries:

- (a) PENDING transfers older than 1 hour.
- (b) Amount and fee totals per customer for the current month.
- (c) Customers who have never sent a transfer.

Run them against the running database:

```bash
docker compose exec db psql -U wiremit -d wiremit -f /queries.sql
```

Use the `DB_USER` and `DB_NAME` values from `.env` if you changed them. In Git Bash on Windows,
prefix the command with `MSYS_NO_PATHCONV=1` so `/queries.sql` isn't rewritten into a Windows path.

## Endpoints

All errors are JSON: `{"error": "..."}`.

| Endpoint                                | Success                                     | Errors                                                                                                                                                                           |
| --------------------------------------- | ------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `GET /health`                           | 200 `{"status":"ok"}`                       | 503 `{"status":"error",...}` when the database is unreachable                                                                                                                    |
| `POST /transfers`                       | 201 + transfer, `Location: /transfers/{id}` | 400: missing fields, non-positive ids, amount out of range or more than 2 decimals, unknown customer, recipient not belonging to the customer, invalid JSON or wrong field types |
| `GET /transfers/{id}`                   | 200 + transfer                              | 404 not found                                                                                                                                                                    |
| `PATCH /transfers/{id}/cancel`          | 200 + cancelled transfer                    | 404 not found, 409 not `PENDING`                                                                                                                                                 |
| `GET /customers/{id}/transfers?status=` | 200 + list, newest first (`[]` if none)     | 400 unknown status, 404 unknown customer                                                                                                                                         |

A request without `Content-Type: application/json` gets ASP.NET's own 415 response. Unexpected
failures return 500 with an `error` message; details go to the log.

## Run the tests

The tests need a running Postgres. They create and use their own **`wiremit_test`** database,
which they wipe and reload from `db/schema.sql` and `db/seed.sql` before each endpoint test. Your
`wiremit` data is never touched. Connection settings come from `DB_HOST`, `DB_PORT`, `DB_USER` and
`DB_PASSWORD`, defaulting to `localhost:5432` and `postgres`/`postgres`.

With the Compose database running (Git Bash):

```bash
set -a && . ./.env && set +a && DB_HOST=localhost dotnet test api/api.slnx
```

| Test class              | Covers                                                                                                                                                                                                                                                                                                                                                     |
| ----------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `FeeCalculatorTests`    | The five fee examples, rounding to cents (not whole dollars), and rounding to the nearest cent at half a cent                                                                                                                                                                                                                                              |
| `TransferEndpointTests` | The real API (`WebApplicationFactory`) against real Postgres, no mocks: `/health` (200, and 503 with an unreachable host); create (201 with fee, total, Location, fetchable); 8 invalid requests; get 404; cancel (200, 409 for PAID, 409 when cancelled twice, 404); list (ordering, status filter, 400 unknown status, empty list, 404 unknown customer) |

The endpoint tests share one database, so they run one at a time (`[Collection("Database")]`).

**CI** (`.github/workflows/ci.yml`, on every push and pull request) runs two jobs:

- **test:** builds and runs all tests against a Postgres 16 service container.
- **docker:** runs `docker compose up --build --wait`, checks `/health`, runs `queries.sql`, then
  tears the stack down.

## Project layout

```
api/
  api/                    ASP.NET Core API
    Controllers/          TransfersController, CustomersController, BaseController
    Classes/              FeeCalculator, Transfer, TransferStatus, DatabaseHealthCheck
    Contracts/            CreateTransferRequest, ErrorResponse
    Data/                 TransferRepository (Dapper SQL), DatabaseSettings
    Program.cs            DI, CORS, health check, JSON error responses
  api.Tests/              xUnit tests, TestDatabase, ApiFactory
db/
  schema.sql              tables, constraints, indexes
  seed.sql                sample data with dates relative to now()
  queries.sql             the three reporting queries
webapp/                   Angular page (pages/transfers, shared/drawer, shared/toast)
docs/screenshots/         UI screenshots used in the gallery above
Dockerfile                multi-stage build of the API, runs as non-root
docker-compose.yml        API + Postgres
.github/workflows/ci.yml  CI
```

## Task 2: `calculate_fee`

The original Python function had four bugs:

1. **Wrong rate:** it used `0.3` (30%) instead of `0.03` (3%).
2. **`fee == 2` instead of `fee = 2`:** a comparison whose result was discarded, so the 2.00 minimum
   was never applied.
3. **`round(fee)` rounded to whole dollars, not cents:** 7.50 became 8. Python 3's `round` also
   rounds halves to the nearest even number.
4. **Binary floating point can't hold cents exactly:** for example `66.67 * 0.03` is
   `2.0001000000000002`, so rounding can land on the wrong cent.

The fix is [`api/api/Classes/FeeCalculator.cs`](api/api/Classes/FeeCalculator.cs). It uses
`decimal` and `Math.Round(amount * 0.03m, 2, MidpointRounding.AwayFromZero)`, then applies the
2.00 minimum. The tests are in `api/api.Tests/FeeCalculatorTests.cs`.

## Decisions

- **Database constraints are the last line of defence.** The API validates first so it can return
  clear messages. Postgres also enforces:
  - the amount range;
  - the minimum fee;
  - `total = amount + fee`;
  - the allowed statuses;
  - a composite foreign key that stops a transfer from using another customer's recipient.

  Money is `NUMERIC(12,2)`, and `decimal` in C#.

- **Cancelling is atomic.** It's a single `UPDATE ... SET status = 'CANCELLED' WHERE id = @id AND
status = 'PENDING' RETURNING ...`, so two simultaneous cancels can't both succeed. If no row was
  updated, a follow-up read decides between 404 and 409.
- **Dapper with hand-written SQL.** The queries are short and easy to read in
  `TransferRepository`, and every value is a parameter. An ORM would add more than it saves here.
- **Seed dates are relative to `now()`.** That way query (a) and query (b) return results whenever
  the seed is loaded. "This month" dates are kept on or after the 1st of the month.

## Assumptions

- **Amounts with more than 2 decimal places are rejected,** not rounded: `10.005` returns 400.
- **10 and 1,000 are both allowed.**
- **Half a cent rounds up:** `100.50` gives a fee of `3.015`, which rounds to `3.02`. This matches
  Postgres `round()`.
- **Query (b) counts only `PENDING` and `PAID` transfers.** No money moved for `FAILED` or
  `CANCELLED`.
- **"This month" follows the database session's time zone,** which is UTC in the Compose container.
- **An unknown customer is 400 when creating a transfer, but 404 when listing.** In
  `POST /transfers` the customer is a field in an invalid request. In
  `GET /customers/{id}/transfers` the customer is the resource in the URL.
- **There is no authentication.** Any caller can act for any customer.

## What I would do next

- **Authentication.** Identify the customer from a token instead of trusting `customerId` in the
  body.
- **Idempotency keys on `POST /transfers`,** so a retried request can't send money twice.
- **Endpoints for customers and recipients,** and pagination for transfer lists.
- **Schema migrations** (for example with a migration tool) instead of init scripts that only run
  on a new volume.
- **Structured logging, request IDs and metrics.**
- **A background job** that settles `PENDING` transfers to `PAID` or `FAILED`.

## Where I focused and why

1. **Getting money right.**
   - `decimal` in C# and `NUMERIC(12,2)` in Postgres.
   - One rounding rule (half a cent rounds up) used by both C# and SQL.
   - Amounts with more than 2 decimals are rejected rather than silently rounded.
   - Fee tests that pin down the edge cases.
2. **Making invalid data impossible, not just unlikely.**
   - The API validates for clear messages.
   - Database constraints and the composite foreign key still stop a bad transfer if the API ever
     has a bug.
3. **Concurrency-safe state changes.** Cancel is a single conditional `UPDATE`, so two
   simultaneous cancels can't both succeed.
4. **Tests that exercise the real thing.**
   - The integration tests run the real API against real Postgres, with no mocks, in an isolated
     test database.
   - CI runs them, and also boots the Docker stack and runs the SQL queries.
5. **Easy for a reviewer to run.** One `docker compose up`, a seed that always produces meaningful
   results, and a README with working curl examples.
