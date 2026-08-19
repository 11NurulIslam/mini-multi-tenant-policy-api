# Mini Multi-Tenant Policy API

A minimal ASP.NET Core Web API demonstrating tenant-isolated access to customer policy data.

## Stack

- .NET 10 / ASP.NET Core minimal APIs
- EF Core with SQLite (file `policyapi.db`, created and seeded automatically on first run)
- xUnit for tests

## Running it

```bash
dotnet run --project src/PolicyApi.Api
```

The API listens on the URL printed at startup (e.g. `http://localhost:5299`). The database is created and seeded with two tenants, four customers, and four policies the first time it runs — no manual setup needed.

Every request must include a tenant header:

```
X-Tenant-Id: 1
```

Seed data: Tenant `1` (Acme Insurance) owns customers `1` (Alice) and `2` (Bob), with policies `1` and `2`. Tenant `2` (Globex Insurance) owns customers `3` (Carol) and `4` (Dave), with policies `3` and `4`.

### Endpoints

- `GET /api/customers/{customerId}/policy` — policy for a customer, scoped to the requesting tenant.
- `GET /api/policies/expiring?withinDays=30` — policies expiring within N days, scoped to the requesting tenant.
- `GET /api/policies/{policyId}/expiration` (bonus) — the exact stored expiration date for one policy, scoped to the requesting tenant, or a 404. No inference or generation involved.

Example — an attempted cross-tenant read is indistinguishable from "not found":

```bash
curl -H "X-Tenant-Id: 1" http://localhost:5299/api/customers/3/policy   # -> 404, even though customer 3 exists (under tenant 2)
curl -H "X-Tenant-Id: 2" http://localhost:5299/api/customers/3/policy   # -> 200
```

## Running the tests

```bash
dotnet test
```

Four tests cover: retrieving a policy within the correct tenant, **blocking retrieval when the customer id belongs to a different tenant**, filtering expiring policies to the requesting tenant only, and blocking the bonus endpoint across tenants.

## Assumptions

- `GET /api/customers/{customerId}/policy` returns a single policy (the assignment's wording and schema imply one active policy per customer for this exercise). The schema doesn't stop a customer having multiple `Policy` rows; if that's needed, the endpoint would return a list instead of `FirstOrDefaultAsync()`.
- `X-Tenant-Id` is a plain integer for simplicity — see the auth note below on why this isn't production-ready as-is.

## How tenant isolation is enforced, and why

Tenant identity is resolved once, in a single `IEndpointFilter` (`TenantEndpointFilter`), from the `X-Tenant-Id` header. It validates the tenant exists and stashes the tenant id on `HttpContext.Items`; every tenant-scoped endpoint applies this filter, so there's one place that owns "who is calling," not one per handler.

The isolation itself is enforced **inside the database query**, not by fetching a record and then checking whether it belongs to the caller. `PolicyService` always joins through `Customer.TenantId` as part of the `WHERE` clause, e.g.:

```csharp
db.Policies.Where(p => p.CustomerId == customerId && p.Customer!.TenantId == tenantId)
```

If the `customerId` belongs to another tenant, the row simply doesn't match the query — the result is `null`/empty, and the API returns a plain 404. This is deliberate: a record that exists under another tenant looks identical to a record that doesn't exist at all. That avoids leaking tenant existence through response codes (no 403-vs-404 distinction to probe) and, more importantly, means isolation can't be forgotten by a future handler that fetches-then-filters — the tenant check is baked into the only way to reach the data, not bolted on after.

Trusting a client-supplied header for tenant identity is fine for this exercise but is the main thing to change before production.

## What I'd change for production scale

- **Authentication-derived tenant identity, not a raw header.** The tenant id should come from a validated JWT claim (or similar) issued at login, not a client-supplied header anyone could set to any value.
- **Row-level security at the database**, as defense in depth beyond the application query filter — e.g. Postgres RLS policies keyed on tenant id, so a bug in application code isn't the only thing standing between tenants.
- **A global EF Core query filter** (`HasQueryFilter`) on `Customer`/`Policy` keyed off an injected "current tenant" service, so isolation is the default for *any* query against these tables, not something each new query has to remember to add.
- **Pagination** on the expiring-policies endpoint once tenants have non-trivial data volumes.
- **Structured logging/auditing** of cross-tenant access attempts (not just a silent 404) to catch misconfigured clients or probing.
- **Migrations instead of `EnsureCreated`**, and a real connection string/secrets setup per environment.
