# AR Library Management System

A browser library: a public shelf for browsing, and a staff desk for catalog, inventory, members, and circulation. Titles are separate from physical copies, stock is an append-only ledger, and each loan is posted only after every rule passes. Availability on the shelf is derived from that ledger.

**Stack:** .NET 10, Blazor WebAssembly, C#, xUnit, GitHub Pages.

Live demo: https://alexander-e-relano.github.io/AR_Library_Management_System/

## Domain rules

- A **title** (ISBN, name, author, genre, year) is distinct from a physical **copy** (barcode, condition, status).
- On-hand quantity is the sum of an append-only stock ledger: receipt, adjustment, and write-off. Nothing stores a mutable stock counter. A correction is a new ledger entry. Average cost is replayed from those entries.
- Receiving a purchase order creates the copies and the receipt entries together.
- Members are active or expired. Expired members cannot borrow.
- Issue and return validate every rule before they change any state: at most 6 open loans, a 14-day loan period, a copy cannot be on two open loans, and the same member cannot have two open loans of one title.
- Overdue fines are computed at a configurable daily rate (default ₱10 per day) and stored as charges when the copy is returned. Damage and loss add a charge and a write-off. Payments are recorded separately. Balance is charges minus payments.
- A member may leave one review per title. The rating is 1 to 5, and the average and distribution are counted from those reviews.

## Run locally

```bash
dotnet test
dotnet run --project src/Library.Web
```

The dev server hosts the app at `http://localhost:5251/AR_Library_Management_System/`.

## Demo data

Data stays in this browser (`localStorage`). Nothing is sent to a server. The sample library has 30 titles with cover art, multiple copies, 10 members, and a mix of active and overdue loans. Covers come from Open Library by ISBN, with a generated fallback when a cover is missing.

The staff desk asks for an administrator sign-in. GitHub Pages only serves static files, so this is a client-side demo gate: the repository stores a salted PBKDF2-SHA256 hash, not a password, and the session lives in this tab until logout or eight hours. A real deployment would check that password on a server, for example with ASP.NET Core Identity. Resetting the sample library is on the console, after signing in.
