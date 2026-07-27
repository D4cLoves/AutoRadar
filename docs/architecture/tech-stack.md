# 🛠️ Стек Технологий AutoRadar (Accepted Tech Stack)

| Компонент | Технология | Обоснование выборки |
| :--- | :--- | :--- |
| **Core API Gateway** | C# .NET 8 / FastEndpoints | Паттерн REPR (1 файл = 1 эндпоинт), Kestrel пропускная способность |
| **Data Layer (CQRS)** | EF Core 8 (Write) + Dapper (Read) | Транзакции через ORM, выборки за $<10$ мс через Dapper |
| **Frontend** | SvelteKit 2 / Svelte 5 (Runes) | Отсутствие Virtual DOM, реактивные Руны (`$state`, `$derived`) |
| **BFF Server** | SvelteKit Node Adapter | Безопасность JWT в HttpOnly Cookies, изоляция сессий на сервере |
| **Scraper Engine** | Python 3.11+ / Crawlee / `curl_cffi` | Эмуляция TLS JA3/JA4 fingerprinting, Playwright Stealth |
| **Analytics Engine** | Python / gRPC / Pandas | Алгоритм чистки аномалий цен по методу IQR, бинарный gRPC |
| **Database** | PostgreSQL 16 | JSONB, GIN-индексы, частичные B-Tree индексы |
| **In-Memory Cache** | Dragonfly DB | Мультипоточный Redis-совместимый кеш high-speed |
| **Message Broker** | RabbitMQ 3 + MassTransit | Асинхронные очереди AMQP, Ack/Nack, DLQ |
| **Reverse Proxy** | Caddy 2 | HTTPS / HTTP3, automatic Let's Encrypt |
