# Emak PO CRM — Pre-Order & WhatsApp Delivery Management API

A production-ready **ASP.NET Core (.NET 9) Web API** built to replace manual WhatsApp chat order tracking for a real-world UMKM food Pre-Order (PO) business.

Instead of manually scrolling through hundreds of WhatsApp chats to recap orders, calculate kitchen production totals, and track COD payments, this system structures the entire workflow across **3 roles**:
- **Customer (Public):** Browse active menu items, check open PO batches, and submit orders.
- **Admin / Kitchen:** Open/close PO batches, manage menu pricing (with soft delete), and view real-time kitchen production & revenue summaries.
- **Courier:** View delivery sheets per PO batch with one-click pre-filled WhatsApp notification links and update payment/delivery statuses on the road.

---

## Live API

- **Base URL:** `http://emakpocrm.runasp.net`
- **Database Health Check:** [`GET /api/health/db`](http://emakpocrm.runasp.net/api/health/db)
- **Public Active Menu:** [`GET /api/products`](http://emakpocrm.runasp.net/api/products)
- **Public PO Batches:** [`GET /api/pobatches`](http://emakpocrm.runasp.net/api/pobatches)

---

## Tech Stack

- **Backend:** C# / ASP.NET Core Web API (.NET 9, Controller-based Layered Architecture)
- **ORM & Database:** Entity Framework Core 9 (`Npgsql`) + PostgreSQL (Supabase Cloud)
- **Security & Auth:** BCrypt password hashing (`BCrypt.Net-Next`) + HS256 JWT Bearer Authentication + Role-Based Access Control (`admin`, `courier`)
- **Containerization & Deployment:** Multi-stage `Dockerfile` (`sdk:9.0` -> `aspnet:9.0`) & deployed on MonsterASP.NET

---

## Database Schema (ERD)

```mermaid
erDiagram
    customers ||--o{ orders : places
    po_batches ||--o{ orders : contains
    orders ||--o{ order_items : includes
    products ||--o{ order_items : referenced_in

    customers {
        bigint id PK
        text name
        varchar phone UK
        text address
        timestamptz created_at
    }

    products {
        bigint id PK
        text name
        decimal price
        boolean is_active
    }

    po_batches {
        bigint id PK
        text title
        text status
        date delivery_date
        timestamptz created_at
    }

    orders {
        bigint id PK
        bigint po_batch_id FK
        bigint customer_id FK
        decimal total_amount
        text payment_method
        text payment_status
        text delivery_status
        text notes
        timestamptz created_at
    }

    order_items {
        bigint id PK
        bigint order_id FK
        bigint product_id FK
        int quantity
        decimal unit_price
    }

    users {
        bigint id PK
        text username UK
        text password_hash
        text role
        timestamptz created_at
    }
```

---

## Key Engineering Highlights

- **Atomic Multi-Table Transactions:** Creating an order wraps `orders` and `order_items` inside an explicit database transaction (`BeginTransactionAsync` / `CommitAsync`) so partial/orphaned orders can never occur.
- **Server-Side Pricing & Historical Snapshot:** Order totals are always calculated on the server from active `products` prices (preventing client-side price tampering), and `unit_price` is snapshotted in `order_items` so future price changes never corrupt past revenue reports.
- **Soft Delete for Referential Integrity:** `DELETE /api/products/{id}` sets `is_active = false` instead of physically deleting rows, keeping historical order records intact.
- **Kitchen & Financial Aggregation:** `GET /api/pobatches/{id}/summary` uses EF Core LINQ (`Join`, `GroupBy`, `Sum`) to compute total orders, paid vs. unpaid revenue, and total portions to cook per menu item.
- **Role-Based Security & Secret Isolation:** Passwords are never stored in plaintext (hashed via BCrypt); endpoints are guarded by `[Authorize(Roles = "...")]`; database credentials and JWT signing keys are excluded from Git via `dotnet user-secrets` (local) and server-side configuration (production).
- **WhatsApp Service (Dependency Injection):** `WhatsAppService` normalizes Indonesian phone numbers (`08...` -> `628...`) and generates URL-encoded `https://wa.me/...` notification links for couriers.

---

## API Endpoints

### Health & Auth
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/health/db` | Public | Verify live PostgreSQL connectivity |
| `POST` | `/api/auth/register` | Public | Register `admin` or `courier` account (BCrypt hashed) |
| `POST` | `/api/auth/login` | Public | Authenticate and receive a 24-hour JWT Bearer token |

### Products (Menu)
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/products` | Public | List all active menu items |
| `POST` | `/api/products` | `admin` | Create a new menu item |
| `PUT` | `/api/products/{id}` | `admin` | Update menu item name/price |
| `DELETE` | `/api/products/{id}` | `admin` | Soft delete menu item (`is_active = false`) |

### Customers
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/customers` | `admin` | List registered customers |
| `POST` | `/api/customers` | Public | Register customer (returns `409 Conflict` on duplicate phone) |

### PO Batches
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/pobatches` | Public | List PO batches |
| `POST` | `/api/pobatches` | `admin` | Open a new PO batch (validates status & future delivery date) |
| `GET` | `/api/pobatches/{id}/summary` | `admin` | Kitchen production totals & paid/unpaid revenue summary |

### Orders & Courier Delivery
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/orders` | Public | Place a transactional multi-item order |
| `GET` | `/api/orders/po/{poBatchId}` | `admin`, `courier` | Courier delivery sheet with pre-filled `wa.me` links |
| `PATCH` | `/api/orders/{id}/status` | `admin`, `courier` | Update `paymentStatus` (`paid`/`unpaid`) and/or `deliveryStatus` |

---

## Running Locally

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/)
- A PostgreSQL database (local or Supabase)

### Setup
```bash
git clone https://github.com/RaflyGG/emak-po-crm.git
cd emak-po-crm/EmakCrm.Api

# 1. Configure secrets locally (never committed to Git)
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=YOUR_HOST;Port=5432;Database=postgres;Username=YOUR_USER;Password=YOUR_PASSWORD;SSL Mode=Require;Trust Server Certificate=true"
dotnet user-secrets set "Jwt:Key" "YOUR_32_PLUS_CHAR_SECRET_KEY"

# 2. Run the API
dotnet run
```

### Docker Build
```bash
docker build -t emak-po-crm .
docker run -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="YOUR_CONNECTION_STRING" \
  -e Jwt__Key="YOUR_SECRET_KEY" \
  emak-po-crm
```
