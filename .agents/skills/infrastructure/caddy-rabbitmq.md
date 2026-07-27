---
name: caddy-rabbitmq
description: Guidance for RabbitMQ 3 event-driven messaging (MassTransit AMQP), Dead Letter Queues, and Caddy 2 reverse proxy networking in AutoRadar.
---

# RabbitMQ & Caddy Infrastructure Guide

## 1. RabbitMQ & MassTransit (Event-Driven Architecture)
- **Event `ListingScrapedEvent`**: Скрапер Python публикует событие в RabbitMQ exchange.
- **Retry & Backoff**: МассТранзит Consumer в C# повторно обрабатывает сбои через 2с, 5с, 10с (Exponential Backoff).
- **Dead Letter Queue (DLQ)**: Если после 3 попыток обработка падает — сообщение уходит в `raw-listings-dlq`.

## 2. Caddy 2 Reverse Proxy
- **Single Point of Entry**: Клиенты обращаются строго к Caddy (порты 80/443).
- **Same-Origin Proxying**:
  - `/` $\rightarrow$ SvelteKit Frontend Node (`http://frontend:3000`)
  - `/api/` $\rightarrow$ C# Core API Gateway (`http://api:5000`)
- **Headers**: Проксирование IP клиента через `X-Forwarded-For` для корректной работы Rate Limiter.
