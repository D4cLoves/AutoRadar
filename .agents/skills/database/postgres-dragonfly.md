---
name: postgres-dragonfly
description: Guidance for high-performance PostgreSQL 16 queries, JSONB indexing (GIN), partial B-Tree indexes, and Dragonfly DB caching strategies in AutoRadar.
---

# PostgreSQL 16 & Dragonfly DB Engineering Guide

## 1. PostgreSQL 16 Optimization
- **Partial B-Tree Indexes**: Используем partial индексы для активных объявлений:
  ```sql
  CREATE INDEX idx_listings_catalog ON listings (generation_id, price, year, mileage_bucket) WHERE status = 'Active';
  ```
- **GIN Indexing for JSONB**: Таблица `listings` содержит столбец `options` (`JSONB`). Индексируем через GIN:
  ```sql
  CREATE INDEX idx_options_gin ON listings USING GIN (options);
  ```
- **TOAST Avoidance**: Хранение сырых отчетов доноров изолировано в отдельной таблице `LISTING_RAW_PAYLOADS`, чтобы не раздувать главную таблицу `LISTINGS`.

## 2. Dragonfly DB Caching (Redis-Compatible)
- **Multi-threaded Performance**: Dragonfly в 25 раз быстрее Redis.
- **Key Patterns**:
  - `catalog:brands:tree` (TTL 24h) — иерархическое дерево бренд/модель.
  - `stats:median:{gen_id}:{year}` (TTL 12h) — рассчитанные медианы цен IQR.
  - `rate_limit:ip:{ip_address}` (Sliding Window) — защита API от спама.
- **Cache-Aside Pattern**: При недоступности Dragonfly C# API обращается напрямую к Postgres.
