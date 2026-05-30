# Price Sign Verification System

A mobile-first, self-hosted web application for retail store price sign verification. It is designed for one-handed phone use while walking the sales floor, with OIDC login, a SvelteKit UI, an ASP.NET Core API, PostgreSQL 16 storage, repeatable catalog imports, verification history, repair/reprint queues, and legacy `.xls` reprint export.

## Repository layout

```text
root/
├── frontend/          # SvelteKit + TypeScript + TailwindCSS mobile UI
├── backend/           # ASP.NET Core 10 Web API + EF Core + PostgreSQL
├── docker-compose.yml # PostgreSQL 16, API, and frontend services
├── docs/              # Implementation notes
└── README.md
```

## Core workflow

1. Sign in with an OIDC provider such as Authentik, Keycloak, or any standards-compliant provider.
2. Import location XLSX, price CSV, and optional stock amount info.
3. Search by SKU, barcode, product name, or location pattern while walking the store.
4. Tap large verification actions: Correct, Wrong Price, Wrong Promotion Date, Missing Sign, or Damaged Sign.
5. Review automatically generated reprint and repair tasks.
6. Export reprint jobs as legacy `.xls` files with a 125-sign limit per sheet.

## Location search

The VERIFY page supports fast location patterns:

| Pattern | Meaning |
| --- | --- |
| `D016B*` | All locations beginning with `D016B` |
| `D310A032+` | `D310A032` and later locations in the same area/zone/side prefix |

Area `D` is included by default. Stock-only areas such as `C`, `S`, and `H` are ignored by location import for sign assignments.

## Imports

| Import | Accepted format | Important columns |
| --- | --- | --- |
| Location | `.xlsx` / `.xls` | B Location, C SKU, D Product Name, E Brand, F Model |
| Price | `.csv` | A SKU, F Product Name, K Current Price |
| Stock amount info | `.csv` / `.xlsx` / `.xls` | F Vendor ID, G Vendor Name, Q SKU, S Internal Barcode, T Vendor Barcode |

Location data is authoritative for SKU/location presence, while preserving existing sign type and quantity when an assignment already exists. Price import overwrites current price by SKU. Stock import preserves text barcodes and makes vendor barcode primary when both vendor and internal barcode exist.

## Local development

### Frontend

```bash
cd frontend
npm install
npm run dev
```

### Backend

The backend targets `net10.0` and uses PostgreSQL through EF Core. Set `ConnectionStrings__Default` or use Docker Compose.

```bash
cd backend
dotnet restore
dotnet run
```

## Docker Compose

Copy `.env.example` to `.env`, set a strong `JWT_SIGNING_KEY`, configure OIDC, then run:

```bash
docker compose up --build
```

Services:

- PostgreSQL 16 on the internal Compose network.
- Backend API on port `5000`.
- Frontend nginx static app on port `5173`.

The OIDC redirect URI is:

```text
<frontend-origin>/auth/callback
```

For Tailscale/nginx proxy manager exposure, point the frontend to your public API URL with `API_BASE` and set `FRONTEND_ORIGIN` to the browser-facing frontend origin.
