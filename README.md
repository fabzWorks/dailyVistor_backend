# FYP2 – DailyVisitor / SmartEntry · Backend API

A REST API for a neighbourhood **daily-service marketplace**. **Residents** subscribe to recurring home services (milk delivery, garbage collection, newspaper delivery); **Providers** ("visitors") accept requests, visit daily, and get paid monthly based on the days they actually showed up.

This README covers only the backend. The frontend is a separate Next.js app.

---

## 1. Tech stack

| Part | Technology |
|---|---|
| Language / framework | C# · ASP.NET Core Web API on **.NET 9** (`net9.0`) |
| Database | **MySQL 8+** (managed with MySQL Workbench) |
| Data access | **Dapper** (hand-written SQL, no Entity Framework) + `MySql.Data` driver |
| API docs | Swagger UI (Swashbuckle) at `/swagger` |
| Architecture | Controller → Repository → Dapper → MySQL |
| Auth | Simple email/password check. **No JWT** – the returned `token` is the literal string `session_active` |
| Port | `http://0.0.0.0:5298` (set in `Program.cs`) |

---

## 2. Project structure

```
backend/
├── README.md
├── FYP2_Complete_Setup.sql           # run this in MySQL Workbench
├── FYP2_Backend.postman_collection.json
├── Program.cs                        # Startup: port 5298, CORS (allow all), Swagger, DI registration
├── appsettings.json                  # <- MySQL connection string lives here
├── fyp2.csproj                       # NuGet packages: Dapper, MySql.Data, Swashbuckle
├── Data/SqlConnectionFactory.cs      # Creates a MySqlConnection from the connection string
├── Controllers/                      # HTTP endpoints (15 controllers)
└── Repositories/                     # All SQL queries (11 repositories)
```

---

## 3. Prerequisites

1. **.NET 9 SDK** – <https://dotnet.microsoft.com/download/dotnet/9.0> → check with `dotnet --version`
2. **MySQL Server 8+** and **MySQL Workbench** (running on `localhost:3306`)
3. **Postman** (to import the included collection)

---

## 4. Database setup with MySQL Workbench

### ⚠️ Why this SQL file?
The original project's two SQL scripts did **not** build a database the code could run against (they have been removed from this package):

| Problem in the original scripts | Effect |
|---|---|
| `ServiceRequest` table is never created (the clean schema even `ALTER`s it before it exists) | Script errors; booking requests impossible |
| `User.alert_radius_meters` missing | `GET /api/user`, `GET /api/user/{id}` and the radius update fail |
| `Subscription.start_date`, `address_id` missing | Accepting a request fails |
| `Notification.type` missing | Every notification insert fails |
| `Attendance.marked_by` missing; `visit_status` lacks `REQUESTED` / `COUNTER_OFFER` | Adjustment workflow fails |
| `OutOfStation.status` lacks `CANCELLED` | Cancel fails |
| `Payment` has no UNIQUE(subscription, month) | "Confirm payment" creates duplicate rows |
| `Product` seed uses service ids 5 and 6 (don't exist) | 11 of 23 product rows silently dropped |

**`FYP2_Complete_Setup.sql`** fixes all of this: it creates the database **FYP2**, all **14 tables** with the exact columns the code uses, and seed data.

### Steps
1. Open **MySQL Workbench** → click your local connection (e.g. *Local instance MySQL80*) → enter your root password.
2. **File → Open SQL Script…** → choose `FYP2_Complete_Setup.sql`.
3. Click the **⚡ Execute** button (runs the whole script).
4. Verify (bottom result grid should show `Tables created: 14`), or run:
   ```sql
   USE FYP2;
   SHOW TABLES;
   SELECT user_id, user_name, role FROM `User`;
   ```
5. In the left **Schemas** panel, click the refresh icon – you will see `fyp2`.

> ⚠️ The script starts with `DROP DATABASE IF EXISTS FYP2;` – it **wipes** any existing FYP2 data. Remove that line if you have data to keep.

### Tables (14)
`User`, `Service`, `ServiceProvider`, `Shift`, `Address`, `Product`, `ProviderPrice`, `ServiceRequest`, `Subscription`, `Attendance`, `Alternate`, `OutOfStation`, `Payment`, `Notification`

### Seeded demo accounts (password for all: `Password123!`)

| userId | Name | Email | Role | providerId / Service |
|---|---|---|---|---|
| 1 | Jahanzaib | jahanzaib.resident@gmail.com | RESIDENT | – |
| 2 | Muhammad Rashid | rashid.milk@gmail.com | PROVIDER | **1** – Milk Delivery (10 km) |
| 3 | Tariq Mehmood | tariq.garbage@gmail.com | PROVIDER | **2** – Garbage Collector (8 km) |
| 4 | Hamza Naveed | hamza.news@gmail.com | PROVIDER | **3** – Newspaper Boy (12 km) |

> Note `userId` ≠ `providerId`. Requests/subscriptions use **providerId**; notifications/alternates/out-of-station use **userId**.

---

## 5. Connecting the backend to MySQL

The connection string is in **`appsettings.json`**:

```json
"ConnectionStrings": {
  "DefaultConnection": "server=localhost;port=3306;database=FYP2;user=root;password=test1234;"
}
```

Match it to your Workbench connection (Workbench → *Database → Manage Connections* shows host, port, user):

| Field | Meaning | Change if… |
|---|---|---|
| `server` | MySQL host | DB is on another machine / Docker |
| `port` | MySQL port (default 3306) | Workbench shows a different port |
| `database` | Must be `FYP2` | you renamed the schema |
| `user` / `password` | Your MySQL login | your root password is not `test1234` |

**Recommended – don't commit your password.** Override without editing the file:

```bash
# macOS / Linux
export ConnectionStrings__DefaultConnection="server=localhost;port=3306;database=FYP2;user=root;password=YOUR_PASSWORD;"

# Windows PowerShell
$env:ConnectionStrings__DefaultConnection="server=localhost;port=3306;database=FYP2;user=root;password=YOUR_PASSWORD;"
```

(Optional) create a dedicated user in Workbench instead of using root:
```sql
CREATE USER 'fyp2user'@'localhost' IDENTIFIED BY 'StrongPass123!';
GRANT ALL PRIVILEGES ON FYP2.* TO 'fyp2user'@'localhost';
FLUSH PRIVILEGES;
```
then use `user=fyp2user;password=StrongPass123!;`.

---

## 6. Running the backend

```bash
dotnet restore
dotnet run
```

Check it works:

* <http://localhost:5298/api/test> → `API is working fine 🚀`
* <http://localhost:5298/swagger> → interactive docs

The port is hard-coded in `Program.cs` (`UseUrls("http://0.0.0.0:5298")`). `0.0.0.0` also lets other devices on your network reach it at `http://<your-computer-ip>:5298`.

---

## 7. Testing with Postman

1. Postman → **Import** → select `FYP2_Backend.postman_collection.json`.
2. The collection variable `baseUrl` is `http://localhost:5298` (change it for a phone/remote host).
3. Run folders **in order (00 → 14)** or use *Run collection*. IDs such as `requestId`, `subscriptionId`, `alternateId` are captured automatically by test scripts.

**Quick happy path:** `Login (Resident)` → `Find provider` → `Create service request` → `Provider ACCEPTS request` → `Provider: mark ARRIVED` → `Resident: APPROVE` → `Provider: mark COMPLETED` → `Monthly bill` → `Confirm payment`.

> **Parameter style:** most endpoints read **query-string parameters**, *not* a JSON body (e.g. `POST /api/shift?providerId=1&startTime=...`). Only Auth, Service Request create, Subscription create and Find-Provider use JSON bodies. The collection already does this correctly.

---

## 8. Functionality (what the backend does)

### 8.1 Authentication & users
* **Register** (`/api/auth/register`, aliases `/api/residents/signup`, `/api/visitors/signup`): creates the `User`; if `latitude`/`longitude` are sent, also creates an `Address`; if `role = PROVIDER`, also creates a `ServiceProvider` row (service + radius). Rejects duplicate emails.
* **Login** (`/api/auth/login`, aliases `/api/residents/login`, `/api/visitors/login`): returns userId, name, role, alert radius and a user object.
* **User CRUD**, full-profile update (user + address + provider in one call), and a per-user **proximity alert radius** (metres) for the "visitor approaching" feature.

### 8.2 Services, products & pricing
* `Service` CRUD (Milk Delivery, Garbage Collector, Newspaper Boy).
* **Catalog**: product list per service (Cow/Goat/Camel milk, cheese, ghee, Dawn, Jang, …) and **provider-specific price list** (upsert).

### 8.3 Providers, shifts & addresses
* Provider profile CRUD (radius km, service, rating).
* **Shifts**: working hours + days for each provider.
* **Addresses** with latitude/longitude; "nearby users" lookup for choosing neighbours/colleagues as alternates.

### 8.4 Smart provider search
`POST /api/serviceprovider/find-provider` (alias `/api/residents/find-provider`) finds providers for a resident by:
1. **Service type** match,
2. **Distance** – Haversine formula in SQL against the resident's latest address; must be within both the requested radius and the provider's own `service_radius_km`,
3. **Shift overlap** – provider's shifts must cover **every** requested day and overlap the requested time window,
4. **Capacity** – max **6 residents per 1-hour slot** (10 min each). Full providers are hidden; results include `slots_available`, `slots_booked`, `max_capacity`.

### 8.5 Booking workflow
1. Resident creates a **ServiceRequest** (`PENDING`) → provider gets a notification.
2. Provider **accepts** → capacity re-checked → request `ACCEPTED` → an `ACTIVE` **Subscription** is created (default rate Rs. 200/day) → resident notified.
3. Provider **rejects** → request `REJECTED` → resident notified.

### 8.6 Subscriptions
View by id / resident / provider (includes provider out-of-station info + alternate and today's visit status); create manually; change status `ACTIVE / PAUSED / COMPLETED`.

### 8.7 Attendance & visit tracking
* **Provider's today list** and **resident's daily schedule** (per date).
* **Visit workflow**: `UPCOMING → ARRIVED → APPROVED → COMPLETED` (COMPLETED/APPROVED automatically mark the day `PRESENT`).
* **Calendar** view per subscription/month (Present / Absent / Out-of-station).
* **Day adjustments**: resident can skip a day or change quantity directly (`adjust`), or **request** a change (`request-adjustment`) which the provider answers with `ACCEPT`, `COUNTER` (counter-offer quantity) or `DECLINE` (`respond-adjustment`). Each step notifies the other party.

### 8.8 Alternates & out-of-station
* **Alternates**: a resident's neighbours/family (receive delivery when away) or a provider's backup colleagues.
* **Out of station**: a date range with action `PAUSE` or `ALTERNATE`; notifies the counterpart users. Cancel sets status `CANCELLED` and notifies "services resumed".

### 8.9 Payments
**Total = present days in month × daily rate**, calculated live from Attendance. Confirming a payment stores a `PAID` record (CASH or ONLINE). Month format: `yyyy-MM`.

### 8.10 Notifications
Create, list (newest first), mark read, delete. Types: `REQUEST, VISIT, ARRIVAL, COMPLETION, ALTERNATE, OUT_OF_STATION, PAYMENT`. Many are created automatically by the workflows above.

---

## 9. Endpoint reference

Base URL: `http://localhost:5298`. Params marked *(q)* go in the query string.

| Area | Method & route | Purpose |
|---|---|---|
| Health | `GET /api/test` | Is the API alive |
| Auth | `POST /api/auth/register` · `POST /api/auth/login` (JSON) | Sign up / sign in |
| Users | `GET /api/user` · `GET /api/user/{id}` · `POST /api/user` *(q)* · `PUT /api/user/{id}` *(q)* · `PUT /api/user/{id}/profile` *(q)* · `PUT /api/user/{id}/radius?meters=` · `DELETE /api/user/{id}` | User CRUD, profile, alert radius |
| Services | `GET/POST /api/service` · `GET/PUT/DELETE /api/service/{id}` | Service CRUD |
| Providers | `GET/POST /api/serviceprovider` · `GET /{id}` · `GET /user/{userId}` · `GET /service/{serviceId}` · `GET /nearby/{userId}?serviceId=` · `PUT /{userId}` · `DELETE /{id}` | Provider CRUD & nearby |
| Search | `POST /api/serviceprovider/find-provider` (also `/search`, `/api/residents/find-provider`; GET supported) | Smart search |
| Shifts | `GET/POST /api/shift` · `GET/PUT/DELETE /api/shift/{id}` · `GET /api/shift/provider/{providerId}` | Shift CRUD |
| Addresses | `GET/POST /api/address` · `GET/PUT/DELETE /{id}` · `GET /user/{userId}` · `GET /nearby?currentUserId=&role=` | Address CRUD |
| Catalog | `GET /api/catalog/services` · `GET /api/catalog/products?serviceId=` · `GET/POST /api/catalog/providers/{providerId}/prices` | Products & prices |
| Requests | `POST /api/servicerequest` (alias `/api/residents/service-request`) · `GET /provider/{providerId}` · `GET /resident/{residentId}` · `POST /{requestId}/accept` · `POST /{requestId}/reject` | Booking workflow |
| Subscriptions | `GET /api/subscriptions/{id}` · `/resident/{id}` · `/provider/{id}` · `POST /api/subscriptions` · `PUT /{id}/status?status=` | Active contracts |
| Attendance | `GET /api/attendance/today/{providerId}` · `/resident/{residentId}` · `/subscription/{id}?year=&month=` · `POST /visit` · `POST /adjust` · `POST /request-adjustment` · `POST /respond-adjustment` | Visits & calendar |
| Alternates | `GET /api/alternates/user/{userId}` · `POST /api/alternates` · `PUT /{id}/status` · `DELETE /{id}?userId=` | Neighbours/backups |
| Out of station | `GET /api/outofstation/user/{userId}` · `POST /api/outofstation` · `DELETE /{id}?userId=` | Vacations/leave |
| Payments | `GET /api/payments/subscription/{id}?billingMonth=` · `POST /api/payments/confirm` | Billing |
| Notifications | `GET /api/notifications/user/{userId}` · `POST /api/notifications` · `PUT /{id}/read?userId=` · `DELETE /{id}?userId=` | In-app alerts |

---

## 10. Database relationships

```
User ──< Address
User ──1:1── ServiceProvider ──< Shift
Service ──< ServiceProvider      Service ──< Product ──< ProviderPrice >── ServiceProvider
User(resident) ──< ServiceRequest >── ServiceProvider
ServiceRequest ──1:0..1── Subscription ──< Attendance
Subscription ──< Payment   (unique per subscription + month)
User ──< Alternate     User ──< OutOfStation >── Alternate
User ──< Notification
```

---

## 11. Troubleshooting

| Error | Fix |
|---|---|
| `Unable to connect to any of the specified MySQL hosts` | MySQL not running, or wrong `server`/`port` in the connection string |
| `Access denied for user 'root'` | Wrong password – fix `appsettings.json` or the env variable |
| `Unknown database 'fyp2'` | You haven't run `FYP2_Complete_Setup.sql` yet |
| `Table 'fyp2.servicerequest' doesn't exist` / `Unknown column 'alert_radius_meters'` | You used the old SQL files – re-run `FYP2_Complete_Setup.sql` |
| `Authentication to host failed` / public key retrieval | Add `AllowPublicKeyRetrieval=True;` (and if needed `SslMode=None;`) to the connection string |
| `Address already in use` (port 5298) | Stop the other instance or change the port in `Program.cs` |
| Service request returns 500 "Incorrect time value" | Send `fromTime`/`toTime` as **24-hour `HH:mm:ss`** (e.g. `06:00:00`), not `06:00 AM` |
| Table names case error on Linux | MySQL on Linux is case-sensitive; keep names exactly as in the script (`User`, `Address`, …) |

---

## 12. Known limitations (worth fixing before a final demo/viva)

These come straight from reading the code:

1. **Security** – passwords are stored in **plain text**; there is **no JWT/authorization** (any caller can read/modify any user's data by changing an id); CORS allows every origin; Swagger is always on.
2. **Login shortcut** – `UserRepository.Login` accepts the passwords `demo123`, `Password123`, `Password123!` for **any** account, and any email ending in `demo.com` with **any** password. Remove for production.
3. **Credentials in source** – the DB password is in `appsettings.json`; use env variables / `dotnet user-secrets`.
4. **Inconsistent time formats** – service requests store `TIME` (`06:00:00`) while manual subscriptions default to text like `07:00 AM`; search/capacity code handles both, but the service-request create endpoint only accepts 24-hour times.
5. **Raw error leakage** – `ServiceRequestController` returns `ex.Message` in 500 responses.
6. **Accept/reject don't check current status** – an already accepted request can be accepted again (creating a second subscription) or rejected afterwards.
7. **Input validation is minimal** – e.g. status/role strings are not validated before hitting enum columns (MySQL will error).

---

## 13. Using it from a Next.js frontend

* CORS already allows every origin, so `http://localhost:3000` can call the API directly.
* Keep the address in `.env.local`: `NEXT_PUBLIC_API_URL=http://localhost:5298`
* Most endpoints take **query-string parameters** (use `URLSearchParams`); only auth, service-request create, subscription create and provider search take a JSON body.
* Login returns `userId` and `role` (the `token` is just `session_active`) – store them yourself and send the ids with each call.
* Send times in 24-hour format (`06:00:00`).


---

## 9. Latest changes

- **Profile endpoints** (used by *Edit Profile*): `GET /api/user/{id}/profile` returns the user, the saved address/location and - for a provider - radius, service and all shifts with their days. `PUT /api/user/{id}/profile` saves name, email, password, gender, phone, address/location, service radius. Whatever is not sent stays unchanged. A duplicate e-mail, an empty name, a password shorter than 6 characters or a radius outside 1-100 km is refused with a clear message, and nothing is saved in that case.
- **Bug fixed:** updating only the service radius used to reset the provider's service to *Milk* (the missing service id defaulted to 1). The old service is now kept.
- **Shifts need days:** `POST /api/shift` and `PUT /api/shift/{id}` refuse an empty `days` value (a shift without days can never match a resident's request).
- **Images removed:** the `user_image` column and every `userImage` / `ProviderImage` field are gone from the SQL script, the repositories and the API responses. Existing databases keep working; see `FYP2_Remove_Image_Migration.sql` to drop the unused column.

---

## 10. Search / request / alternates update

* **Run `FYP2_Search_Logic_Migration.sql`** on an existing database (or re-run `FYP2_Complete_Setup.sql` for a fresh one - it now also seeds *Ali Raza*, a Mon-Fri 06:00-18:00 milkman without camel milk, and a second resident *Sara Khan*).
* `POST /api/residents/find-provider` now takes `groups: [{ days, from, to, items: [{ productName, quantity }] }]`. A provider is returned only if, for **every** group: he works on every day (shift) at that time, he sells every product (`ProviderPrice`), a 1-hour slot is free (max 6), and the resident is inside his service radius (Haversine, no more `acos` NULL when both are at the same point).
* `POST /api/servicerequest` stores the groups (`groups_json`), re-validates them, blocks duplicate pending requests; accept/reject only work on `PENDING` requests; the subscription's daily rate comes from the provider's own prices.
* `GET/PUT /api/serviceprovider/{providerId}/products` - products + prices of a provider (saved at sign-up, editable in Edit Profile). A provider's **service can no longer be changed**.
* `GET /api/alternate-workflow/nearby-providers/{userId}` - registered providers inside the caller's own service radius; invitations now work provider-to-provider.
* Attendance lists only show a subscription on the days it really runs.
