# ✈️ SkyReserve — Speech-Enabled Airline Reservation System

SkyReserve is a full-stack airline booking platform built as the final project for **Code Academy**. Customers can search flights by typing or by **speaking in Azerbaijani or English**, choose seats on an interactive seat map, add baggage and meals, and pay through a simulated payment gateway. Airline staff manage flights, bookings, reviews and customer messages in a separate **admin portal**.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API%20%2B%20MVC-512BD4)
![EF Core](https://img.shields.io/badge/EF%20Core-10-6DB33F)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Express-CC2927?logo=microsoftsqlserver)
![JavaScript](https://img.shields.io/badge/JavaScript-ES6%2B-F7DF1E?logo=javascript&logoColor=black)
![Tests](https://img.shields.io/badge/tests-1150%2B%20passing-brightgreen)

## 🌐 Live Demo

| | URL |
|---|---|
| Client | https://skyreserve-seven.vercel.app |
| Admin panel | https://skyreserve-admin.flyasp.net |
| API docs (Scalar) | https://skyreserve-api.flyasp.net/scalar/v1 |

The client is hosted on Vercel, the API and admin panel on MonsterASP.NET (IIS), and the database is SQL Server.

---

## 📑 Table of contents

1. [Screenshots](#-screenshots)
2. [Features](#-features)
3. [Tech stack](#-tech-stack)
4. [Architecture](#-architecture)
5. [Database](#-database)
6. [Project structure](#-project-structure)
7. [Getting started](#-getting-started)
8. [Running tests](#-running-tests)
9. [Business rules](#-business-rules)
10. [Security](#-security)
11. [API overview](#-api-overview)
12. [Known limitations](#-known-limitations)
13. [Future plans](#-future-plans)
14. [Git workflow](#-git-workflow)
15. [Author](#-author)

---

## 📸 Screenshots

<!--
  TODO: add screenshots to docs/screenshots/ and uncomment the table below.
-->

<!--
| Home page | Flight results |
|---|---|
| ![Home](docs/screenshots/home.png) | ![Flights](docs/screenshots/flights.png) |

| Seat map | Checkout |
|---|---|
| ![Seat map](docs/screenshots/seatmap.png) | ![Checkout](docs/screenshots/checkout.png) |

| Confirmation | Admin dashboard |
|---|---|
| ![Confirmation](docs/screenshots/confirmation.png) | ![Admin](docs/screenshots/admin-dashboard.png) |
-->

---

## ✨ Features

### Customer website

| Area | What it does |
|---|---|
| 🎙️ **Voice search** | Say a route such as *"Bakıdan İstanbula sabah iki nəfər"* or *"From Baku to Istanbul tomorrow"*. The parser fills origin, destination, date and passenger count. Works in Azerbaijani and English (Web Speech API). |
| 🔎 **Flight search** | One-way and round-trip search, filters (stops, airlines, price), sorting and paging. Cards show a **real starting price** calculated by the backend. |
| 🗺️ **Popular destinations** | Home page cards show the cheapest upcoming fare for each route and open the search on that date. |
| 💺 **Interactive seat map** | Business and Economy cabins, window/aisle/exit-row pricing, live updates of seats taken by other users, passenger icons. |
| ⏱️ **10-minute seat hold** | Selected seats are reserved for 10 minutes while the customer completes the booking. A countdown is shown on checkout. |
| 🧳 **Baggage and meals** | Extra baggage (+20 kg, +32 kg) and meals (breakfast, vegetarian, halal) per passenger. |
| 🏷️ **Promo code** | `BLACKFRIDAY` gives 10% off the whole booking. |
| 💳 **Checkout** | Passenger details, card validation (Luhn), simulated payment, price-change protection (the form keeps all data if the price changes). |
| ✅ **Confirmation** | Booking status, payment status, passenger table, printable ticket and **boarding pass PDF**. The voice assistant reads the PNR aloud. |
| 🧾 **My Trips** | Upcoming, past and cancelled bookings. Cancellation preview shows the exact refund before confirming. |
| 🔐 **PNR lookup** | Guests can view a booking with PNR + last name. Personal data is masked in this view. |
| 🛰️ **Live tracking** | Map of flights in the air (simulated position along a great-circle route). |
| 🤖 **SkyAssistant** | Rule-based help assistant: baggage, meals, prices, cheapest flight, seat hold, cancellation. |
| ⭐ **Reviews** | Customers with a confirmed or completed trip can leave a review. Reviews are published after admin approval. |
| ✉️ **Contact form** | Messages are stored and appear in the admin inbox. |
| 🌐 **Two languages** | Full Azerbaijani / English interface. |
| 🌗 **Light and dark theme** | Theme switch with accessible contrast in both modes. |
| 📱 **Responsive design** | Works on phones, tablets and desktops (mobile menu from 320 px). |

### Admin portal

| Area | What it does |
|---|---|
| 📊 **Dashboard** | KPIs (tickets sold, revenue, occupancy, cancellation rate, average ticket price), revenue trend, top routes, flight occupancy. Date range filters. |
| 🛫 **Flights** | Create, bulk create, edit, change status (with allowed transitions only), cancel with automatic refunds. |
| 💺 **Seat inventory** | View seats per flight, block and unblock seats. |
| 🎫 **Bookings (PNR)** | Search, filter, details, cancellation preview, CSV export. |
| 🍽️ **Catering report** | Meal counts per flight for the kitchen. |
| ⭐ **Reviews** | Moderation (approve / reject). |
| ✉️ **Messages** | Contact form inbox with unread counter, read status and delete. |
| 🗂️ **Reference data** | Airlines, airports, aircraft (with seat templates), routes. |
| 🌗 **Light and dark theme** | Theme switch for the admin interface. |

---

## 🧰 Tech stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API |
| Architecture | Clean Architecture, CQRS with MediatR, Repository + Unit of Work |
| Validation | FluentValidation with a MediatR `ValidationBehavior` pipeline |
| Mapping | Riok.Mapperly (compile-time source generator) |
| Data | Entity Framework Core 10, Microsoft SQL Server |
| Identity | ASP.NET Core Identity, JWT bearer tokens, roles `Admin` and `Customer` |
| API docs | OpenAPI + Scalar |
| Admin portal | ASP.NET Core MVC, Chart.js, typed `HttpClient` to the API |
| Customer website | Vanilla JavaScript (ES modules), HTML, CSS, Web Speech API |
| Tests | xUnit, `WebApplicationFactory` integration tests on a dedicated SQL Server test database |

---

## 🏛️ Architecture

The solution follows **Clean Architecture**. Dependencies point inwards: the Domain knows nothing about the database or the web.

```mermaid
flowchart TB
    subgraph Clients
        WEB["Customer website<br/>(Vanilla JS)"]
        ADMIN["Admin portal<br/>(ASP.NET Core MVC)"]
    end

    API["AirlineReservation.API<br/>Controllers · Middleware · Auth"]
    APP["AirlineReservation.Application<br/>CQRS handlers · Validators · DTOs · Interfaces"]
    DOMAIN["AirlineReservation.Domain<br/>Entities · Enums · Rules · Specifications"]
    INFRA["AirlineReservation.Infrastructure<br/>EF Core · Repositories · Identity · Services"]
    DB[("SQL Server")]

    WEB -- "HTTP / JSON" --> API
    ADMIN -- "HTTP / JSON" --> API
    API --> APP
    APP --> DOMAIN
    INFRA --> APP
    INFRA --> DOMAIN
    API -. "DI registration" .-> INFRA
    INFRA --> DB
```

### Request flow

Every request travels the same path. Validation runs automatically before the handler.

```mermaid
sequenceDiagram
    participant C as Client
    participant Ctrl as Controller
    participant M as MediatR
    participant V as ValidationBehavior
    participant H as Handler
    participant U as UnitOfWork
    participant DB as SQL Server

    C->>Ctrl: POST /api/v1/bookings/checkout
    Ctrl->>M: Send(CheckoutCommand)
    M->>V: validate request
    alt invalid
        V-->>C: 400 ApiResponse with field errors
    else valid
        V->>H: Handle()
        H->>U: claim seats, create booking, tickets, payment
        U->>DB: transaction
        DB-->>U: commit
        H-->>Ctrl: ApiResponse<CheckoutResultDto>
        Ctrl-->>C: 201 Created
    end
```

All responses use one envelope, `ApiResponse<T>`, with `success`, `message`, an optional machine-readable `code` and `data`. Expected business errors (400, 404, 409, 429) are logged as warnings without stack traces; unexpected errors (5xx) are logged as errors.

---

## 🗄️ Database

Simplified entity model (Identity tables omitted):

```mermaid
erDiagram
    AIRLINE ||--o{ AIRCRAFT : owns
    AIRLINE ||--o{ FLIGHT : operates
    AIRCRAFT ||--o{ SEAT : has
    AIRCRAFT ||--o{ FLIGHT : "flies"
    AIRPORT ||--o{ FLIGHT : "departs from / arrives at"
    FLIGHT ||--o{ SEAT_HOLD : "temporary holds"
    FLIGHT ||--o{ FLIGHT_SEAT_BLOCK : "admin blocks"
    FLIGHT ||--o{ TICKET : sold
    SEAT ||--o{ TICKET : assigned
    USER ||--o{ BOOKING : makes
    BOOKING ||--o{ PASSENGER : includes
    BOOKING ||--o{ TICKET : contains
    BOOKING ||--|| PAYMENT : "paid by"
    PASSENGER ||--o{ TICKET : holds
```

`Review` and `ContactMessage` are stand-alone tables. Soft delete (`IsDeleted`) is applied through a global query filter. Unique indexes in the database prevent the same seat from being sold or held twice.

---

## 📁 Project structure

```text
FinalProject/
├── src/
│   ├── Core/
│   │   ├── AirlineReservation.Domain/          # Entities, enums, business rules, specifications
│   │   └── AirlineReservation.Application/     # CQRS features, DTOs, validators, interfaces, services
│   ├── Infrastructure/
│   │   └── AirlineReservation.Infrastructure/  # EF Core context, configurations, repositories,
│   │                                           # migrations, identity, seeders, background services
│   ├── Presentation/
│   │   └── AirlineReservation.API/             # Controllers, middleware, Program.cs
│   ├── Admin/
│   │   └── AirlineReservation.Admin/           # ASP.NET Core MVC admin portal
│   └── Client/                                 # Customer website (HTML, CSS, JS)
├── tests/
│   ├── AirlineReservation.Application.Tests/   # Unit tests
│   ├── AirlineReservation.Admin.Tests/         # Admin controller and API contract tests
│   └── AirlineReservation.IntegrationTests/    # API tests against a real SQL Server test database
├── docs/
├── AGENT_RULES.md
└── AirlineReservationSystem.slnx
```

---

## 🚀 Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Microsoft SQL Server (Express is enough; the default connection string uses `.\SQLEXPRESS`)
- Visual Studio 2022+ or VS Code
- A static file server for the customer website, for example the VS Code **Live Server** extension
- Google Chrome or Microsoft Edge for voice search

### 1. Clone

```bash
git clone https://github.com/xosmanova/AirlineReservationSystem.git
cd AirlineReservationSystem
```

### 2. Configure secrets

Secrets are **never** stored in the repository. Set them with `dotnet user-secrets`:

```powershell
# API
dotnet user-secrets set "Jwt:Key" "<random key, at least 32 characters>" --project src/Presentation/AirlineReservation.API
dotnet user-secrets set "Seed:AdminPassword" "<strong admin password>" --project src/Presentation/AirlineReservation.API
dotnet user-secrets set "Seed:DemoCustomerPassword" "<strong demo customer password>" --project src/Presentation/AirlineReservation.API

# Admin portal (used only to prefill the login form in Development)
dotnet user-secrets set "Seed:AdminPassword" "<same admin password>" --project src/Admin/AirlineReservation.Admin
```

Passwords must contain at least 8 characters, an uppercase letter, a lowercase letter, a digit and a symbol. If a seed password is missing, the seeder skips that account and logs a warning.

### 3. Run the API

```powershell
dotnet run --project src/Presentation/AirlineReservation.API --launch-profile http
```

In Development the API applies EF Core migrations automatically and seeds airports, airlines, aircraft, seat layouts, a flight schedule, demo bookings and the admin account (only when the tables are empty).

- API: `http://localhost:5000`
- Scalar API reference: `http://localhost:5000/scalar/v1` (Development only)

### 4. Run the admin portal

```powershell
dotnet run --project src/Admin/AirlineReservation.Admin --launch-profile http
```

- Admin portal: `http://localhost:5068`

### 5. Run the customer website

Serve the repository root with Live Server and open:

```text
http://127.0.0.1:5500/src/Client/index.html
```

The API base URL is configured in `src/Client/js/api/config.js` (default `http://localhost:5000`). In Development the API accepts requests from `localhost` and `127.0.0.1`; in Production only the origins listed in `Cors:AllowedOrigins` are allowed.

---

## 🧪 Running tests

```powershell
dotnet test
```

| Project | Focus | Tests |
|---|---|---|
| `AirlineReservation.Application.Tests` | Handlers, validators, pricing, cancellation policy, payment gateway, assistant | ~750 |
| `AirlineReservation.Admin.Tests` | Admin controllers, API error handling, **API-to-ViewModel contract tests** | ~135 |
| `AirlineReservation.IntegrationTests` | Full API over HTTP: auth, checkout, concurrency, rate limits, refunds | ~260 |

Integration tests run against a separate database, `AirlineReservationDb_Test`. A guard refuses to run them against any database whose name does not end with `_Test`.

---

## 📐 Business rules

| Rule | Value |
|---|---|
| Seat hold | 10 minutes; expired holds are cleaned up every 30 seconds |
| Passengers per booking | 1–9 |
| Business class | 2.5 × base price |
| Exit row | 1.25 × base price |
| Window seat / aisle seat | +10 AZN / +5 AZN |
| Last-minute pricing | +20% when departure is 3 days away or less |
| Included baggage | 20 kg |
| Extra baggage | +20 kg — 25 AZN, +32 kg — 45 AZN |
| Meals | Standard snack free; hot breakfast 15 AZN, vegetarian 18 AZN, halal 15 AZN |
| Promo code | `BLACKFRIDAY` — 10% off seats, baggage and meals |
| PNR | 6 characters |
| Passport rule | One passport cannot be used twice in a booking, twice on the same flight, or on flights less than 2 hours apart |

### Cancellation refunds

| Time before departure | Refund |
|---|---|
| More than 30 days | 100% |
| 20–30 days | 80% |
| 14–20 days | 60% |
| 7–14 days | 50% |
| 1–7 days | 40% |
| Last 24 hours | 20% |
| After departure | No refund |

### Flight status transitions

```mermaid
stateDiagram-v2
    [*] --> Scheduled
    Scheduled --> Delayed
    Scheduled --> Boarding
    Scheduled --> Cancelled
    Delayed --> Scheduled
    Delayed --> Boarding
    Delayed --> Cancelled
    Boarding --> Delayed
    Boarding --> Departed
    Boarding --> Cancelled
    Departed --> Landed
    Landed --> [*]
    Cancelled --> [*]
```

Cancelling a flight cancels all its bookings and refunds every payment through the payment gateway. A failed refund is stored as `RefundFailed` and shown to the admin, never silently marked as refunded.

---

## 🔒 Security

- **Authentication:** JWT bearer tokens (60 minutes) for the API; cookie authentication for the admin portal.
- **Authorization:** roles `Admin` and `Customer`. Customers cannot open the admin portal, and admins cannot book tickets.
- **Ownership checks:** a customer can only access their own bookings. Requests for another user's booking return `404`, the same as a booking that does not exist.
- **Personal data:** the anonymous PNR lookup masks passport, email and phone and hides date of birth and payment references. Personal data is masked in logs.
- **Rate limiting:** login, PNR lookup, registration, seat holds, contact form, assistant and reviews.
- **Account lockout:** 5 failed sign-ins lock the account for 15 minutes.
- **Payment data:** card number and CVV are never stored.
- **Admin portal:** anti-forgery tokens on all state-changing forms.
- **Secrets:** kept in user-secrets, never committed.

---

## 🔌 API overview

All endpoints are versioned under `/api/v1`. The full, interactive reference is available in **Scalar** (Development).

| Group | Examples |
|---|---|
| Auth | `POST /auth/register`, `POST /auth/login` |
| Flights | `GET /flights/search`, `GET /flights/{id}`, `GET /flights/route-prices` |
| Seat map and holds | `GET /flights/{id}/seatmap`, `GET /flights/{id}/seatmap/status`, `POST /flights/{id}/holds`, `GET /flights/{id}/holds/mine` |
| Bookings | `POST /bookings/checkout`, `GET /bookings/my`, `GET /bookings/pnr/{pnr}`, `GET /bookings/{id}/cancel-preview`, `POST /bookings/{id}/cancel`, `GET /bookings/{id}/boarding-pass` |
| Reference data | `GET /airports`, `GET /airlines` |
| Tracking | `GET /tracking/flights` and flight positions |
| Reviews | `POST /reviews`, `GET /reviews/approved`, moderation (admin) |
| Contact | `POST /contact`; inbox, read and delete (admin) |
| Assistant | `POST /ai/chat` |
| Admin | flight management and status, seat blocks, aircraft, dashboard statistics, catering report |

---

## ⚠️ Known limitations

This is an educational project. The following trade-offs are known and documented:

- **Payments are simulated.** `IPaymentGateway` is implemented by a mock gateway; a real provider can be plugged in behind the same interface.
- **Time zones** use fixed UTC offsets without daylight saving time.
- **Round trips** are booked as two separate bookings.
- **SkyAssistant** is rule-based (keyword matching), not a large language model.
- **Reviews** are not linked to a user account; the passenger name is free text.
- **Booking status** does not change to `Completed` automatically after a flight lands (demo data is seeded with the correct status).
- **Seat holds** are limited per flight, not across all flights of one account.
- **Aircraft change:** there is a very small race window between checking for active tickets and saving a new aircraft.
- **Admin portal** shows operational times in UTC (the aviation standard) and is available in Azerbaijani only.
- **My Trips** loads at most 50 bookings.
- **Contact messages** are answered by e-mail manually; no automatic replies are sent.
- **Scalar** is enabled only in the Development environment.

---

## 🗺️ Future plans

- Real-time admin notifications with SignalR (new bookings, cancellations, messages)
- Promo code management in the admin portal (validity dates, usage limits)
- Settings page for prices, hold duration and last-minute rules
- Super-admin role and audit log
- English version of the admin portal
- Integration with a real payment provider
- E-mail and SMS notifications
- Real-time seat map updates with SignalR
- Background job to mark bookings as completed after landing

---

## 🌿 Git workflow

- `main` — released versions (tagged, e.g. `v1.0`)
- `develop` — integration branch
- Feature branches: `feat/...`, `fix/...`, `chore/...`, `docs/...`, merged into `develop` with `--no-ff`
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/) (`feat(api): ...`, `fix(client): ...`)

---

## 👩‍💻 Author

**Xumar Osmanova** — Code Academy final project, 2026
GitHub: [xosmanova](https://github.com/xosmanova)
