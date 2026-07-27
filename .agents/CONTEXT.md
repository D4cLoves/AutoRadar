# 🚗 AutoRadar — Technical Context (Max 200 Lines, Pure Tech)

## 📌 Core Specs
- **Project:** High-load Automotive Listing Aggregator & Price Analytics Engine.
- **Key Modules:** Auto Scraper, Deduplication (D-Hash + VIN), IQR Price Analytics, Reactive Catalog UI.

## 🏗️ Architecture & Component Mapping
1. **Frontend (BFF & UI):** `src/AutoRadar.Frontend`
   - SvelteKit 2 + Svelte 5 (Runes: `$state`, `$derived`, `$effect`) + Tailwind v4.
   - `hooks.server.ts`: BFF proxy, HttpOnly cookie JWT session isolation.
2. **Core API Gateway:** `src/AutoRadar.Api`
   - C# .NET 8 + FastEndpoints (REPR: 1 File = 1 Endpoint).
   - CQRS: EF Core 8 (Write/Transactions) + Dapper (Read/High-speed Queries <10ms).
   - MassTransit (RabbitMQ Consumer), Polly resilience (Circuit Breaker for gRPC).
3. **Scraper & Analytics:** `src/AutoRadar.Python`
   - `scraper/`: Crawlee + `curl_cffi` (JA3/JA4 TLS spoofing) + Playwright Stealth.
   - `analytics/`: Python gRPC Server (`protos/analytics.proto`), Pandas IQR outlier cleaning.

## 🗄️ Database & Cache Schema
- **PostgreSQL 16:**
  - `listings`: Primary registry (`id`, `vin`, `dedup_hash`, `generation_id`, `price`, `mileage_bucket`, `dhash`, `sources` JSONB, `options` JSONB, `status`).
  - Indexes: `idx_listings_catalog` (Partial B-Tree `WHERE status = 'Active'`), `idx_listings_vin` (`WHERE vin IS NOT NULL`), `idx_options_gin` (GIN index on JSONB).
- **Dragonfly DB (Redis-compatible):**
  - `catalog:brands:tree`: Brand -> Model -> Gen tree JSON.
  - `stats:median:{gen_id}:{year}`: IQR Median prices.
  - `rate_limit:ip:{ip_address}`: Sliding window rate limit.
- **RabbitMQ 3:** AMQP Broker, `raw-listings-dlq` Dead Letter Queue.

## ⚙️ Mentorship & Workflow Rules
- **Mode:** Hardcore Mentor (User writes code, AI specifies & reviews).
- **Cycle:** `Plan -> Do -> Verify`.
- **Language:** Russian.
