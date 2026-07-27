# 🏛️ AutoRadar — Backend Engineering Guide & Skills

## 1. REPR Pattern (FastEndpoints)
- **Принцип:** 1 Файл = 1 Эндпоинт (Request, Endpoint, Response).
- Отказываемся от толстых Controllers в пользу изолированных Vertical Slices (`Features/Listings/Search/`).
- Каждая фича содержит свой `Endpoint.cs`, `Request.cs`, `Response.cs` и `Validator.cs`.

## 2. CQRS: EF Core 8 (Write) + Dapper (Read)
- **Команды (Запись / Мутации):** Наследование Entity, агрегаты, транзакции и ChangeTracker обрабатываются через EF Core `DbContext`.
- **Запросы (Чтение / Выборка):** Выборки каталога и карточек делаются напрямую через **Dapper** с сырыми SQL-запросами и индексом `idx_listings_catalog`. Время ответа $<10$ мс.
- Запрещено использовать EF Core `AsNoTracking()` для высоконагруженных списков каталога — только Dapper DTO mapping.

## 3. Resilience & Messaging
- Все внешние gRPC вызовы к Python Analytics оборачиваются в **Polly Circuit Breaker** (открытие цепи при $>15\%$ ошибок).
- Обработка сообщений из RabbitMQ делается через **MassTransit Consumers** с гарантией повтора (Exponential Backoff) и уходом в `raw-listings-dlq`.
