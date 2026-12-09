# Payment Processing & Compliance System

This is my solution for the .NET backend assessment. It's an ASP.NET Core 8 Web API where admins set up payment providers, users submit payments, and a background worker sends those payments to a simulated external provider. There's no UI, everything can be tested from Swagger.

## Running it

You need the .NET 8 SDK and a SQL Server instance (I used SQL Server Express, LocalDB works too).

1. Check the connection string in `src/PaymentSystem.Api/appsettings.json`:

   ```
   Server=localhost\SQLEXPRESS;Database=PaymentSystemDb;Trusted_Connection=True;TrustServerCertificate=True
   ```

   Change the server part if yours is different, e.g. `(localdb)\MSSQLLocalDB` or just `localhost`.

2. Run `PaymentSystem.Api` (F5 in Visual Studio, or `dotnet run --project src/PaymentSystem.Api`).

   On startup the app applies the migrations and seeds the test data, so you don't need to create the database yourself. If you'd rather run the migrations manually:

   ```
   dotnet ef database update -p src/PaymentSystem.DataAccess -s src/PaymentSystem.Api
   ```

   or from the Package Manager Console:

   ```
   Update-Database -Project PaymentSystem.DataAccess -StartupProject PaymentSystem.Api
   ```

   There are two migrations: `InitialCreate` (tables and indexes) and `AddDailyPaymentReport` (the report stored procedure and its index).

The API runs on https://localhost:7080 and http://localhost:5080. The fake provider is part of the same app, at `http://localhost:5080/fake-provider/charges`. If you change the ports, update `FakeProviderConfigs:BaseUrl` too.

## Swagger and test accounts

Swagger: https://localhost:7080/swagger

Call `POST /api/auth/login`, copy the `accessToken`, click Authorize and paste it.

| Email | Password | Role |
|---|---|---|
| admin@test.com | Admin@123 | Admin |
| user1@test.com | User1@123 | User |
| user2@test.com | User2@123 | User |

Users have `Payments.Create` and `Payments.View`. The admin has `Payments.View`, `Payments.Process` and `Providers.Manage`.

Two providers are seeded: `FAKEPAY` (id 1, active, USD/EUR/GBP/AED) and `LEGACYPAY` (id 2, inactive, so you can see the "inactive provider" validation).

The fake provider fails randomly, which makes some cases hard to reproduce. To force them, use these amounts:

- an amount ending in `.01` is always declined
- `.02` always gets a 503 from the provider
- `.03` always times out

## Endpoints

| Method | Route | Who can call it |
|---|---|---|
| POST | /api/auth/login | anyone |
| POST | /api/payments | users (`Payments.Create`) |
| GET | /api/payments | users see their own payments, admin sees all |
| GET | /api/payments/{id} | owner or admin, anyone else gets 404 |
| POST | /api/payments/{id}/retry | admin (`Payments.Process`) |
| GET, POST | /api/admin/providers | admin (`Providers.Manage`) |
| GET, PUT | /api/admin/providers/{id} | admin (`Providers.Manage`) |
| GET | /api/admin/reports/dailypayments?from=&to= | admin |

All errors come back as ProblemDetails.

## Architecture decisions

### Project structure

I split the solution into five projects following Clean Architecture:

- **Domain**: entities, the `Money` value object, repository interfaces. No references to other projects or frameworks.
- **Application**: the services (one per area), request/response models, permissions, and the interfaces the services need (queue, provider client, read queries).
- **DataAccess**: EF Core, the repositories, the read queries and the migrations.
- **Infrastructure**: the background jobs, the in-memory queue, the HTTP client for the provider, JWT and password hashing.
- **Api**: controllers, authorization setup, Swagger, and the fake provider.

References only go inward. Domain and Application don't know anything about EF Core or ASP.NET; DataAccess and Infrastructure implement the interfaces Application defines.

### Domain model

`Payment` is the main aggregate. Its properties have private setters and the status can only change through its methods (`StartProcessing`, `Complete`, `Fail`, `ScheduleAutomaticRetry`, `RetryManually`, `ResetAfterRestart`). Each method checks the current status first, so an invalid transition (e.g. completing a payment that's still Pending) throws instead of silently corrupting data. Every status change also adds a row to `PaymentStatusHistory`, which is the audit trail.

The amount is a `Money` value object (decimal + currency) that validates itself: must be greater than zero, max 2 decimals, and a supported ISO currency. It's stored as `decimal(19,4)` and `char(3)`.

Aggregates reference each other by id only, so `Payment` has a `ProviderId`, not a `Provider` object.

For reads (payment list, details, report) I didn't go through the aggregates. `IPaymentQueries` projects straight into the response models, which keeps the queries simple and fast.

### Errors and responses

Services return a `ServiceReply<T>` with a `ReplyCode`. The code holds both an internal number and the HTTP status (`400_404` means PaymentNotFound, HTTP 404). A global action filter turns the reply into the HTTP response: the result on success, or ProblemDetails on failure. Expected cases like "not found" or "already used key" are results, not exceptions. Unexpected exceptions go through `/error` and also return ProblemDetails.

### Security

JWT bearer authentication, with policies based on permissions rather than roles. At login the user's role is mapped to a list of permissions, which go into the token as `permission` claims. Every constant in the `Permissions` class is registered as a policy, so an endpoint just needs `[Authorize(Permissions.PaymentsCreate)]`.

For "a user should never see another user's payment", the ownership check is part of the SQL query. A user asking for someone else's payment gets a 404, so they can't even tell it exists.

Passwords are hashed with ASP.NET Core Identity's password hasher.

### Payments and idempotency

When a payment comes in, the service validates it (amount, currency, provider exists, is active and supports the currency), saves it as Pending, puts its id on the queue and returns 201. It doesn't wait for processing.

The `Idempotency-Key` is saved with a hash of the request body, and there's a unique index on `(UserId, IdempotencyKey)`. Sending the same key with the same body returns the original payment; the same key with a different body returns 409. If two identical requests arrive at the same moment, the unique index lets only one insert through and the other one returns that payment.

### Background processing

The queue is a `System.Threading.Channels` channel, but the database is the real source of truth: a Pending payment is a payment that still needs processing. That's what makes restarts safe. When the app starts, any payment stuck in Processing (the app stopped halfway) is put back to Pending, and all Pending payments are queued again.

`PaymentProcessJob` reads the queue and processes one payment at a time. Each payment gets its own DI scope, so it gets a fresh DbContext. Processing is safe to run twice: only a Pending payment can be claimed, the claim is protected by a `rowversion` column, and the provider is always called with the same idempotency key for a payment (`payment-{id}`), so it never charges twice.

The provider is called through a typed HttpClient with the standard resilience handler: 3 retries with exponential backoff and jitter, 3 seconds per attempt, 20 seconds total, and a circuit breaker. If the provider declines, the payment is Failed and not retried automatically. If it's still failing after the retries, the payment is Failed with a `NextRetryAt` date.

`FailedPaymentRetryJob` uses a `PeriodicTimer` and runs every minute (configurable). It picks up failed payments that have fewer than 3 attempts and whose retry time has passed, and queues them again. After 3 attempts only an admin can retry it.

## Indexes

| Index | Columns | Why |
|---|---|---|
| IX_Payments_UserId_Status_CreationTime | UserId, Status, CreationTime | the user's payment list, filtered by status and sorted by date |
| UX_Payments_UserId_IdempotencyKey | unique UserId, IdempotencyKey, only where the key isn't null | idempotency lookup, and what actually blocks duplicates |
| IX_Payments_Status_NextRetryAt | Status, NextRetryAt, only for Pending/Processing/Failed | restart recovery and the retry job. Completed payments are left out so the index stays small |
| IX_Payments_CreationTime_Report | CreationTime, includes ProviderId, Status, Amount, Currency | the daily report and the admin list. Covers every column the report needs, so no lookups |
| IX_Payments_ProviderId, IX_PaymentStatusHistory_PaymentId | foreign keys | joins |
| IX_PaymentProviders_Code, IX_Users_Email | unique | provider codes and login |

The report index is created with plain SQL in the migration because EF can't add owned-type columns to an INCLUDE.

In the report I filter with `CreationTime >= @From AND CreationTime < @To + 1 day` instead of casting the column to a date, so SQL Server can still use the index.

## Report query

The report is the stored procedure `dbo.usp_GetDailyPaymentReport @From, @To`, added in the `AddDailyPaymentReport` migration and exposed at `GET /api/admin/reports/dailypayments`. It returns the payment count and total amount per day, provider, status and currency. Currency is part of the grouping because adding USD and EUR together wouldn't make sense.

The MySQL version is in `sql/mysql/daily_payment_report.sql`:

```sql
DELIMITER $$
CREATE PROCEDURE usp_GetDailyPaymentReport(IN p_From DATE, IN p_To DATE)
BEGIN
    SELECT
        DATE(p.CreationTime) AS `Date`,
        p.ProviderId,
        pp.Name AS ProviderName,
        p.Status,
        p.Currency,
        COUNT(*) AS PaymentCount,
        SUM(p.Amount) AS TotalAmount
    FROM Payments p
    JOIN PaymentProviders pp ON pp.Id = p.ProviderId
    WHERE p.CreationTime >= p_From
      AND p.CreationTime < DATE_ADD(p_To, INTERVAL 1 DAY)
    GROUP BY DATE(p.CreationTime), p.ProviderId, pp.Name, p.Status, p.Currency
    ORDER BY `Date`, ProviderName, p.Status, p.Currency;
END$$
DELIMITER ;

-- MySQL doesn't support INCLUDE, so the extra columns go into the index key
CREATE INDEX IX_Payments_CreationTime_Report
    ON Payments (CreationTime, ProviderId, Status, Currency, Amount);
```

## Known limitations

- It's built for a single instance. The queue is in memory and the restart logic assumes no other instance is processing. To scale out I'd move to a database queue table with row locking or a message broker.
- If the provider actually charged but every attempt timed out, the payment ends up Failed. The retry uses the same idempotency key, so it won't charge twice, but in a real system I'd also reconcile with the provider (webhooks or a status endpoint).
- Role permissions are defined in code and copied into the token, so changes apply on the next login. No refresh tokens.
- The JWT secret is in `appsettings.json`. In production it should come from a secret store.
- Only currencies with 2 decimal places are supported.
- The fake provider keeps its idempotency data in memory, so it's lost when the app restarts.
- I didn't add automated tests since they weren't part of the requirements. The first ones I'd add are for the `Payment` status rules and the idempotency logic.
