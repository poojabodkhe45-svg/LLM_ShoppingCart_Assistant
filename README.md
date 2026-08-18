# Cart Genie

An AI-powered ecommerce demo: shoppers describe what they need in plain language
("setup a new office conference room"), and an AI shopping assistant retrieves
relevant products via semantic search and assembles an editable, reasoned
shopping list they can add straight to their cart.

This is a real, runnable Clean Architecture ASP.NET Core 8 solution — not a
mockup. It's scoped to the **core experience**: AI shopping assistant, Product
Listing Page, Product Details Page, and Cart. Checkout and user accounts are
intentionally not built yet (see "What's not here" below).

---

## Quick start (Visual Studio)

1. Open `CartGenie.sln` in Visual Studio 2022 (17.8 or later) with the
   **ASP.NET and web development** workload installed (this gives you
   LocalDB, which the app uses by default, and the .NET 8 SDK if it isn't
   already on your machine).
2. Set `CartGenie.Api` as the startup project (it should be by default).
3. Press **F5** / Run.

That's it. On first run the app will:
- Create a `CartGenieDb` database on your local SQL Server LocalDB instance.
- Seed it with ~64 sample products across office furniture, gaming,
  conference equipment, networking, laptops, audio, and more.
- Generate embeddings for every product (offline, no API key needed) and
  build an in-memory vector index.
- Open your browser to the home page.

No Docker, no separate vector database process, no Node build step required
at runtime — the compiled frontend JS is already checked into `wwwroot/js`.

### If LocalDB isn't available
The default connection string in `appsettings.json` targets
`(localdb)\mssqllocaldb`. If you're on a machine without LocalDB (e.g. you
skipped that part of the Visual Studio installer), either:
- Re-run the Visual Studio Installer and add the "ASP.NET and web
  development" workload (LocalDB comes with it), or
- Point `ConnectionStrings:DefaultConnection` in `appsettings.json` at any
  SQL Server instance you do have access to.

---

## What's actually working

- **AI Shopping Assistant** (floating widget on every page): natural-language
  prompt → embedding → in-memory vector search → rule-based (or, if
  configured, real OpenAI) recommendation generation → editable list with
  quantity steppers, confidence scores, and removal → bulk add to cart.
  Conversation memory persists per browser session, so follow-ups like
  *"replace the TV with a projector"* or *"add 2 more chairs"* work against
  the previous recommendation set.
- **Product Listing Page**: search, category/brand/price filters, sorting,
  pagination, all backed by real EF Core queries.
- **Product Details Page**: full product info, quantity stepper, add to
  cart, related products (same-category lookup).
- **Cart**: add/update/remove, price summary with estimated tax, persisted
  per anonymous browser session.

## What's not here (by design, for this version)

- **Checkout and orders** — the spec's full checkout flow (shipping/billing
  address, payment, order confirmation) isn't built. The cart page has a
  placeholder "Proceed to checkout" button that explains this.
- **Authentication** — there are no user accounts. Cart and AI chat history
  are scoped to an anonymous session id (a GUID in `localStorage`), which is
  enough to make the app usable and demo-able without the added surface
  area of login/registration/JWT issuance.
- **A real vector database** (Qdrant/Pinecone) — see "Architecture
  decisions" below for why, and how to swap one in if you need to.

If you want either of these built out next, the architecture is set up so
they're additive (a new `Auth` slice in Application/Infrastructure/Api,
a `Checkout`/`Orders` slice the same shape as `Cart`) rather than requiring
rework of what's already here.

---

## Switching AI providers

The app supports three AI providers, controlled by a single config value.
No code changes are needed to switch — set `Ai:Provider` in
`appsettings.Development.json` and drop/recreate the database (so embeddings
are regenerated with the newly-active provider).

### Gemini (recommended — free tier, no credit card)

1. Go to **https://aistudio.google.com/app/apikey** and create a free API key.
2. In `appsettings.Development.json`:
   ```json
   {
     "Ai": {
       "Provider": "Gemini",
       "Gemini": { "ApiKey": "your-key-here" }
     }
   }
   ```
3. Drop `CartGenieDb` from SQL Server Object Explorer so it reseeds with real
   Gemini embeddings (`text-embedding-004`, 768 dimensions) instead of the
   offline placeholder vectors.
4. Run the app.

Gemini free-tier limits relevant to Cart Genie:
- `text-embedding-004`: 1500 requests/day — the whole product catalog seeds
  in a single batch call, leaving the full daily quota for user queries.
- `gemini-2.0-flash`: 1500 requests/day, 1M tokens/minute — plenty for
  development and demos.

### OpenAI (if you have a key)

```json
{
  "Ai": {
    "Provider": "OpenAi",
    "OpenAi": { "ApiKey": "sk-..." }
  }
}
```
Uses `text-embedding-3-small` for embeddings and `gpt-4.1` for recommendations.

### Offline (default, zero external calls)

```json
{ "Ai": { "Provider": "Offline" } }
```
Deterministic hash-based embeddings + rule-based recommendation logic.
No API key, no internet, no free-tier limits. Good for local development
when you don't want to burn API quota.

**When switching from Offline to a real provider** (or between providers):
drop the `CartGenieDb` database so the app regenerates all product embeddings
using the newly-active model. The offline vectors are in a different
dimensionality (256-d) from Gemini (768-d) or OpenAI (1536-d), so they're
incompatible and must be regenerated. The app handles this automatically on
the next startup once the database is fresh.


---

## Architecture decisions worth knowing about

**In-process vector store instead of Qdrant/Pinecone.** A real vector
database needs a separate running process (or cloud account), which works
against "open in Visual Studio and press F5." `InMemoryCosineVectorStore`
holds every product embedding in memory and computes cosine similarity
directly — O(n) per search, which is fine for a catalog of dozens to a few
thousand products. The `IVectorStore` interface is small and isolated
specifically so swapping in a real vector DB later is one new class plus one
line in `DependencyInjection.cs`, not a rewrite.

**`EnsureCreated()` instead of EF Core migrations.** This means the database
schema "just appears" correctly on first run with no Package Manager Console
step. The trade-off is that `EnsureCreated()` can't incrementally evolve an
existing database's schema. If you need real migrations later (e.g. before
a production deploy), switch `DbSeeder` to use `MigrateAsync()` and run
`dotnet ef migrations add InitialCreate` once from the solution root — see
the comment in `DbSeeder.cs` for the exact command.

**Anonymous session-based cart/chat instead of accounts.** Both are keyed by
a `sessionId` string end to end (`ICartRepository`, `IChatSessionRepository`,
every controller). When auth is added, that string becomes the
authenticated user's id and nothing else needs to change.

**Clean Architecture layering:**
```
CartGenie.Domain          — entities only, zero dependencies
CartGenie.Application     — interfaces, DTOs, orchestration services (MediatR-ready, CQRS not yet needed at this scope)
CartGenie.Infrastructure  — EF Core, the vector store, offline + OpenAI AI providers, repositories
CartGenie.Api             — controllers, DI wiring, static frontend (TypeScript compiled to wwwroot/js)
```

---

## Frontend

Plain TypeScript (compiled to ES2020 modules), no framework, no bundler,
served as static files directly from the API project — so there's nothing
extra to run or configure. Source lives in `CartGenie.Api/frontend-src/`,
compiled output in `CartGenie.Api/wwwroot/js/` (already checked in and
ready to run as-is).

If you change the `.ts` files and want to recompile, from
`src/CartGenie.Api`:
```bash
npm install -g typescript   # one-time, if you don't already have tsc
tsc -p tsconfig.json
```
This is **not** required to run the app — only to edit the frontend.

---

## Running tests

`tests/CartGenie.Application.Tests` covers the pieces most worth unit
testing without a database: the offline embedding service (determinism,
relative similarity sanity checks), the in-memory vector store (ranking
correctness), and the offline recommendation service (fresh recommendations
plus the "replace"/"add more" follow-up handlers). Run via Visual Studio's
Test Explorer or `dotnet test` from the solution root.

---

## Project structure

```
CartGenie.sln
src/
  CartGenie.Domain/
    Entities/              Product, Cart, CartItem, ChatSession, ChatMessage
  CartGenie.Application/
    Common/Interfaces/     IEmbeddingService, ILlmRecommendationService, IVectorStore, repository interfaces
    Products/, Cart/, AiAssistant/   DTOs + orchestration services per feature
  CartGenie.Infrastructure/
    Persistence/            EF Core DbContext, entity configurations, seed data
    VectorStore/             InMemoryCosineVectorStore, index initializer
    Ai/Offline/               Zero-dependency embedding + recommendation implementations
    Ai/OpenAi/                Real OpenAI-backed implementations
    Repositories/
  CartGenie.Api/
    Controllers/             Products, Cart, Ai
    frontend-src/             TypeScript source
    wwwroot/                  index.html, products.html, product.html, cart.html, css/, js/ (compiled), images/
tests/
  CartGenie.Application.Tests/
```
