# BookStore Web API

A .NET 8 Web API for a bookstore: JWT-based auth with customer/admin roles,
books/categories/authors management, and order placement — companion
project to Task 1 (SQL design) and Task 2 (console app), now exposed as an
HTTP API a frontend can call.

## Tech stack

- ASP.NET Core 8 Web API
- Entity Framework Core + SQLite (single file database, no server to install)
- ASP.NET Core Identity for user accounts, roles, and password hashing
- JWT Bearer authentication
- Swashbuckle (Swagger / OpenAPI), with a working "Authorize" button for JWTs

## How to run it

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later.

> If you only have a newer SDK installed (e.g. .NET 10) and don't want to
> install .NET 8 separately, open `src/BookStoreApi/BookStoreApi.csproj`
> and change `<TargetFramework>net8.0</TargetFramework>` to match your
> installed SDK (e.g. `net10.0`). No other code changes are needed.

```bash
git clone <your-repo-url>
cd BookStoreApi
dotnet run --project src/BookStoreApi
```

On first run, the app creates a `bookstore.db` SQLite file next to the
project and seeds the two roles it needs (`Admin`, `Customer`) — no book
data or admin account is created automatically.

Once it's running, open **https://localhost:5001/swagger** (or the HTTP
URL shown in the console) to see the interactive API docs.

### ⚠️ Before you go further: change the secrets

`appsettings.json` ships with placeholder values you should replace before
using this for anything real:

```json
"Jwt": { "Key": "CHANGE_THIS_TO_A_LONG_RANDOM_SECRET_AT_LEAST_32_CHARACTERS_LONG" },
"AdminRegistration": { "Key": "CHANGE_THIS_ADMIN_SETUP_KEY" }
```

- `Jwt:Key` signs every token issued — must be at least 32 characters.
- `AdminRegistration:Key` is the shared secret required to create an admin
  account (see below). For local development the defaults are fine to test with.

## Creating the first admin account

There's no seeded admin — you create one explicitly through the API using
the admin registration key from `appsettings.json`:

**Via Swagger:**
1. Open `/swagger`, expand `POST /api/auth/register-admin`.
2. Click "Try it out" and fill in the request body:
   ```json
   {
     "fullName": "Store Admin",
     "email": "admin@bookstore.local",
     "password": "Admin123!",
     "adminKey": "CHANGE_THIS_ADMIN_SETUP_KEY"
   }
   ```
3. Execute. You'll get back a JWT — copy the `token` value.
4. Click the **Authorize** button at the top of the Swagger page, enter
   `Bearer <paste the token>`, and click Authorize. You can now call every
   admin-only endpoint directly from the docs page.

**Via curl:**
```bash
curl -X POST https://localhost:5001/api/auth/register-admin \
  -H "Content-Type: application/json" \
  -d '{"fullName":"Store Admin","email":"admin@bookstore.local","password":"Admin123!","adminKey":"CHANGE_THIS_ADMIN_SETUP_KEY"}'
```

Regular customers register the normal way, with no key required:
`POST /api/auth/register`.

## Testing the API

1. **Register a customer** — `POST /api/auth/register`.
2. **Log in** — `POST /api/auth/login` — copy the returned `token`.
3. **Authorize** in Swagger with `Bearer <token>` (or send
   `Authorization: Bearer <token>` as a header from any other client).
4. As the admin, create an author, a category, then a book (`POST
   /api/authors`, `POST /api/categories`, `POST /api/books`).
5. As a customer, browse books (`GET /api/books`), then place an order
   (`POST /api/orders`) referencing a book's id.
6. Check `GET /api/orders/mine` as that customer, and `GET /api/orders` as
   the admin to see every order.

## Endpoint reference

| Method | Route | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | none | Register a customer account |
| POST | `/api/auth/register-admin` | none + admin key | Register an admin account |
| POST | `/api/auth/login` | none | Log in, returns a JWT |
| GET | `/api/books` | none | Browse/search/filter/paginate books |
| GET | `/api/books/{id}` | none | Get one book |
| POST | `/api/books` | Admin | Create a book |
| PUT | `/api/books/{id}` | Admin | Update a book |
| DELETE | `/api/books/{id}` | Admin | Delete a book |
| GET | `/api/categories` | none | List categories |
| GET | `/api/categories/{id}` | none | Get one category |
| POST/PUT/DELETE | `/api/categories...` | Admin | Manage categories |
| GET | `/api/authors` | none | List authors |
| GET | `/api/authors/{id}` | none | Get one author |
| POST/PUT/DELETE | `/api/authors...` | Admin | Manage authors |
| POST | `/api/orders` | any logged-in user | Place an order (1+ books) |
| GET | `/api/orders/mine` | any logged-in user | View your own orders |
| GET | `/api/orders` | Admin | View every order |
| GET | `/api/orders/{id}` | owner or Admin | View a single order |

`GET /api/books` query parameters: `search`, `categoryId`, `authorId`,
`minPrice`, `maxPrice`, `sortBy` (`title` \| `price_asc` \| `price_desc`),
`page`, `pageSize`.

## Design decisions & how each requirement is met

| # | Requirement | How it's handled |
|---|---|---|
| 1 | Endpoint design | REST-ish routes under `/api/...`, resource nouns, plural collections, standard verbs — see the endpoint table above. |
| 2 | JWT registration/login | `AuthController` + `AuthService` + `JwtTokenService`; ASP.NET Identity handles password hashing. |
| 3 | Two roles, admin-restricted endpoints | Identity roles `Admin`/`Customer`; `[Authorize(Roles = RoleNames.Admin)]` on every write endpoint for books/categories/authors. |
| 4 | Books endpoints | `BooksController`/`BookService`: browse (with search/filter/paging), get by id, create/update/delete (admin only). |
| 5 | Categories & authors CRUD | `CategoriesController`/`AuthorsController` with matching services; reads public, writes admin-only; blocks deleting a category/author still referenced by a book. |
| 6 | Orders endpoints | `OrdersController`/`OrderService`: create (any authenticated user), `mine` (own orders), all orders (admin), get-by-id (owner or admin). |
| 7 | Structured validation errors | Data annotations on every request DTO + a custom `InvalidModelStateResponseFactory` in `Program.cs` that returns the same `ApiErrorResponse` shape as every other error. |
| 8 | Never expose entities, use DTOs | `Models/` (EF entities) and `Dtos/` (wire contracts) are entirely separate; controllers and services only ever return `*Dto` types. |
| 9 | Pagination/search/filter on books | `BookQueryParameters` (`search`, `categoryId`, `authorId`, `minPrice`, `maxPrice`, `sortBy`, `page`, `pageSize`) + `PagedResult<T>` envelope. |
| 10 | Swagger docs, testable auth | Swashbuckle with XML-comment descriptions on every action, plus a JWT Bearer security scheme wired to the "Authorize" button. |
| 11 | CORS for a different-origin frontend | `Cors:AllowedOrigins` in `appsettings.json` (defaults cover `localhost:3000/5173/4200/8080`); a named `"Frontend"` policy is applied globally. |
| 12 | Global error handling, no leaked internals | `ExceptionHandlingMiddleware` catches everything: known `ApiException` subtypes map to their status code and message, anything else becomes a generic 500 with no exception details — full details still go to the log. |
| 13 | Logging of key events | `ILogger` calls for successful/failed logins, account registration, order creation, and every caught exception (`ExceptionHandlingMiddleware`, `AuthService`, `OrderService`, `BookService`, etc.). |
| 14 | Thin controllers, DI | Controllers only translate HTTP ↔ service calls; all business rules (stock checks, uniqueness, ownership) live in `Services/`, injected via constructor and registered in `Program.cs`. |

## Notes on the database

The app calls `EnsureCreatedAsync()` at startup rather than using EF Core
migrations, so there's no separate migration step to run — the schema is
created from the current model automatically. If you want proper migration
history (e.g. before deploying this for real), you can switch to:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/BookStoreApi
dotnet ef database update --project src/BookStoreApi
```
(and replace `EnsureCreatedAsync()` in `Program.cs` with `MigrateAsync()`).

## Publishing this to GitHub

```bash
cd BookStoreApi
git init
git add .
git commit -m "BookStore Web API"
git branch -M main
git remote add origin <your-empty-github-repo-url>
git push -u origin main
```
