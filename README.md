# PulseDesk — Enterprise IT Incident & SLA Ticket Management System

**Live App:** [https://pulsedesk.nikhilbandgar09.workers.dev/](https://pulsedesk.nikhilbandgar09.workers.dev/)

PulseDesk is a full-stack IT incident and SLA management platform built with **ASP.NET Core 10 Web API**, **Entity Framework Core**, **SQL Server**, **SignalR**, and **React 19 + Vite**. It models enterprise ITSM workflows (`User → Admin → Engineer`) with role-based access control, resource-level ownership checks (BOLA protection), optimistic concurrency handling, real-time notifications, private internal staff notes, and automated SLA escalation monitoring.

## Live Deployment

| Component | Host | Details |
|---|---|---|
| **Frontend** | Cloudflare Workers (Static Assets) | React 19 + Vite (`pulsedesk.nikhilbandgar09.workers.dev`) |
| **Backend API & SignalR** | MonsterASP.NET | ASP.NET Core 10 Web API + `SlaMonitorWorker` (`pulsedesk.runasp.net`) |
| **Database** | SQL Server | Hosted SQL Server instance with automatic EF Core migrations on startup |

> **Trying the live demo:** Register an account on the login screen to test as a standard **User** (creating tickets, replying in ticket chat, and closing or reopening resolved incidents). Admin and Engineer credentials are kept private rather than committed to source control—reach out for walkthrough access to role management and assignment workflows. Because the backend runs on a free shared hosting tier, the first request after idle periods may take a few seconds to wake up.

## Key Features

- **JWT Authentication & Custom User ID Login:** Sign in using either an email address or a unique custom employee code (`ADM-001`, `ENG-101`, `USR-004`). Passwords use PBKDF2-SHA256 hashing with per-user random salts and constant-time comparison (`CryptographicOperations.FixedTimeEquals`).
- **3-Role RBAC + Resource-Level Ownership (OWASP API1 / BOLA):**
  - **User:** Creates tickets, views only their own incidents, communicates with support, and confirms **Close** or **Reopen** on resolved tickets.
  - **Engineer:** Views and works only tickets assigned to them (`Open → InProgress → Resolved`) and exchanges internal technical notes with Admins.
  - **Admin:** Full ticket visibility, engineer assignment/reassignment, override transitions, deletion, and account lifecycle management.
- **Admin User & Role Management:** Provision custom `User`, `Engineer`, or `Admin` accounts with optional custom `EmployeeCode` values (auto-prefixed if omitted), promote/demote roles, and soft-deactivate accounts (`IsActive = false`) without breaking historical ticket foreign keys. Public registration stays locked to the `User` role.
- **SLA Calculation & Automated Escalation Worker:** Assigns UTC SLA deadlines based on priority (**Critical: 4h**, **High: 12h**, **Medium: 24h**, **Low: 72h**). A hosted `BackgroundService` (`SlaMonitorWorker`) runs on a `PeriodicTimer` to dispatch one-time **SLA At Risk** and **SLA Breached** alerts over SignalR.
- **Server-Side State Machine & Optimistic Concurrency:** Enforces valid workflow transitions on the backend and protects concurrent ticket updates with SQL Server `rowversion` tokens (`409 Conflict` handling with automatic board resync).
- **Role-Aware Ticket Chat & Internal Notes:** Slide-over conversation thread stored in SQL Server (`TicketComments`). Admins and Engineers can flag **Internal Notes** that remain restricted from standard Users at both the API query and notification fan-out layers.
- **Real-Time Alerts & Notification Inbox:** Authenticated SignalR WebSocket hub (`/hubs/notifications`) pushes instant toasts and silently refreshes the board on assignments, replies, status changes, and SLA alerts—paired with a persistent SQL Server `Notifications` bell inbox for offline catch-up.
- **Global Error Handling & API Docs:** Central RFC 7807 `ProblemDetails` exception middleware mapping domain exceptions to appropriate HTTP status codes (`400`, `401`, `403`, `404`, `409`, `500`), documented via Scalar OpenAPI.

## Tech Stack

| Layer | Technologies |
|---|---|
| **Backend** | ASP.NET Core 10 Web API, Entity Framework Core, SQL Server / LocalDB, SignalR, Scalar OpenAPI |
| **Security** | JWT Bearer Auth (incl. WebSocket query token extraction), PBKDF2-SHA256, RBAC, BOLA checks |
| **Background Jobs** | `BackgroundService`, `PeriodicTimer`, `IServiceScopeFactory` |
| **Frontend** | React 19, Vite, `@microsoft/signalr`, Custom SaaS UI components (zero heavy UI libraries) |

## Role Permission Matrix

| Action | User | Engineer | Admin |
|---|---|---|---|
| Create Ticket (`POST /api/tickets`) | Yes | No | Yes |
| View Tickets (`GET /api/tickets`) | Own created | Assigned to self | All |
| Assign Engineer (`PATCH /api/tickets/{id}/assign`) | No | No | Yes |
| Start / Resolve (`Open → InProgress → Resolved`) | No | Assigned only | Yes |
| Close / Reopen (`Resolved → Closed / InProgress`) | Own ticket only | No | Yes |
| Delete Ticket (`DELETE /api/tickets/{id}`) | No | No | Yes |
| Post / View Internal Notes | No | Assigned only | Yes |
| Manage Users & Roles (`/api/users`) | No | No | Yes |

## Project Structure

```text
PulseDesk/
├── PulseDesk.Api/
│   ├── Controllers/      # AuthController, TicketsController, NotificationsController, UsersController
│   ├── Data/             # AppDbContext, DbSeeder (config-driven BootstrapAdmin)
│   ├── DTOs/             # Request/response records with DataAnnotations validation
│   ├── Hubs/             # NotificationHub (SignalR)
│   ├── Middleware/       # GlobalExceptionMiddleware (RFC 7807 ProblemDetails)
│   ├── Models/           # AppUser, Ticket, TicketComment, AppNotification
│   ├── Options/          # SlaMonitorOptions
│   ├── Services/         # Auth, Ticket, Notification, User, PasswordHelper, EmployeeCodeHelper
│   └── Workers/          # SlaMonitorWorker (BackgroundService)
└── pulsedesk-ui/
    └── src/
        ├── api/          # ticketApi.js (REST + SignalR hub URL helpers)
        └── components/   # LoginPage, TicketForm, TicketBoard, TicketChatDrawer,
                          # NotificationBell, UserManagementPanel, CustomSelect,
                          # ToastContainer, ConfirmModal
```

## Key API Endpoints

| Method | Endpoint | Access | Description |
|---|---|---|---|
| `POST` | `/api/auth/login` | Public | Login with email or `EmployeeCode` |
| `POST` | `/api/auth/register` | Public | Register a standard `User` account |
| `GET` | `/api/auth/engineers` | Admin | List active Engineers for assignment |
| `GET` | `/api/tickets` | Authenticated | Role-scoped list with search/status/priority filters |
| `POST` | `/api/tickets` | User, Admin | Create ticket with auto-calculated SLA deadline |
| `PATCH` | `/api/tickets/{id}/assign` | Admin | Assign/reassign an active Engineer (`RowVersion` checked) |
| `PATCH` | `/api/tickets/{id}/status` | Role-scoped | Transition ticket status (`RowVersion` checked) |
| `DELETE` | `/api/tickets/{id}` | Admin | Delete ticket (cascades comments & notifications) |
| `GET / POST` | `/api/tickets/{id}/comments` | Authorized ticket participant | Read/send replies or Admin/Engineer internal notes |
| `GET` | `/api/notifications` | Authenticated | Fetch latest 30 saved notifications |
| `PATCH` | `/api/notifications/{id}/read` | Authenticated | Mark single notification as read |
| `PATCH` | `/api/notifications/read-all` | Authenticated | Mark all user notifications as read |
| `GET / POST` | `/api/users` | Admin | Search/list or create custom-ID accounts |
| `PATCH` | `/api/users/{id}/role` | Admin | Change a user's role |
| `PATCH` | `/api/users/{id}/status` | Admin | Activate or deactivate a user account |
| `WS` | `/hubs/notifications` | Authenticated | SignalR real-time hub (`?access_token=`) |

## Local Setup

### Prerequisites
- .NET 10 SDK
- SQL Server LocalDB (or SQL Server instance)
- Node.js 20+ and npm

### 1. Clone the Repository

```bash
git clone [https://github.com/](https://github.com/)<your-github-username>/PulseDesk.git
cd PulseDesk
```

### 2. Configure Secrets & Run the API

```bash
cd PulseDesk.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "ReplaceWith_AtLeast_32_Char_Random_Secret_Key!"
dotnet user-secrets set "BootstrapAdmin:Password" "ChangeMe@123"

dotnet restore
dotnet ef database update
dotnet run --launch-profile https
```

On first launch, `DbSeeder` applies pending migrations and creates the initial bootstrap Admin account (`admin@pulsedesk.com` / `ADM-001` with the password you set above). Engineers and Employees can then be created under **Manage Users & Roles**.

API base URL: `https://localhost:7142`  
Scalar API Reference (Development): `https://localhost:7142/scalar/v1` *(or `/scalar`, depending on Scalar package version)*

### 3. Configure & Run the React Client

```bash
cd ../pulsedesk-ui
cp .env.example .env
npm install
npm run dev
```

*(On Windows Command Prompt, use `copy .env.example .env` instead of `cp`.)*

Open `http://localhost:5174` (or the URL printed by Vite; ports `5173` and `5174` are configured in CORS).

## Testing the SLA Escalation Worker Quickly

Instead of waiting for a 4-hour Critical SLA deadline, run this against `PulseDeskDb` while signed in as Admin or the assigned Engineer:

```sql
-- Trigger amber "SLA At Risk" warning (~10 min left)
UPDATE Tickets
SET SlaDueAtUtc = DATEADD(MINUTE, 10, GETUTCDATE()),
    SlaWarningSentAtUtc = NULL,
    SlaBreachNotifiedAtUtc = NULL
WHERE Id = (SELECT TOP 1 Id FROM Tickets WHERE Status IN ('Open', 'InProgress') ORDER BY Id DESC);

-- Trigger red "SLA Breached" alert
UPDATE Tickets
SET SlaDueAtUtc = DATEADD(MINUTE, -1, GETUTCDATE()),
    SlaBreachNotifiedAtUtc = NULL
WHERE Id = (SELECT TOP 1 Id FROM Tickets WHERE Status IN ('Open', 'InProgress') ORDER BY Id DESC);
```

Alerts typically arrive within the configured `CheckIntervalSeconds` (default: 30s) without refreshing the browser.

## Screenshots

*(Add screenshots to a `docs/` folder and reference them here: Login Screen, Admin Dashboard, Ticket Chat with Internal Notes, User Management Panel, and Live SLA Breach Notification.)*

## Notes for Production Hardening

- **Multi-instance SLA worker:** Wrap `SlaMonitorWorker` with a distributed lock (e.g., SQL `sp_getapplock` or Redis) or move scheduling to Hangfire/Quartz.NET when running multiple API replicas.
- **CORS configuration:** Externalize allowed origins via `appsettings.json` / environment variables before deploying to cloud hosting.
- **Refresh tokens & rate limiting:** Pair short-lived access JWTs with refresh tokens in `HttpOnly` cookies and add ASP.NET Core rate limiting on `/api/auth/*`.
- **Automated tests:** Add xUnit unit/integration tests covering SLA math, workflow transition guards, BOLA isolation, and optimistic concurrency.

## License

MIT