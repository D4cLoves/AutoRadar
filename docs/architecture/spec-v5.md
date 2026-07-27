# 🚗 AutoRadar — Мастер-Спецификация и Архитектура Системы (v5.0 Pure Spec)

> [!abstract] **Статус документа**
> 
> **Версия:** 5.0 Pure Specification & Design Blueprint (Без блоков кода)
> 
> **Назначение:** Полная архитектурная и инженерная спецификация для разработки. Содержит схемы БД (Data Dictionaries & ERD), спецификации контрактов API, диаграммы последовательностей, матрицы решений, математические модели дедупликации и правила проектирования парсеров.

## 🗺️ 1. Обзор Системы и Структура Каталогов Репозитория

### 1.1. Архитектурная карта взаимодействия компонентов

```
┌────────────────────────────────────────────────────────────────────────────────────────┐
│                          БРАУЗЕР ПОЛЬЗОВАТЕЛЯ (Same-Origin)                            │
└───────────────────────────────────┬────────────────────────────────────────────────────┘
                                    │ HTTPS (HttpOnly Cookie: SameSite=Strict)
                                    ▼
┌────────────────────────────────────────────────────────────────────────────────────────┐
│                   BACKEND-FOR-FRONTEND (BFF) — SvelteKit Server                        │
│  • Единая доменная точка входа (Same-Origin для браузера)                              │
│  • Изоляция JWT-сессий на сервере / Проксирование запросов в C# Core API               │
└───────────────────────────────────┬────────────────────────────────────────────────────┘
                                    │ Внутренний HTTP / gRPC
                                    ▼
┌────────────────────────────────────────────────────────────────────────────────────────┐
│                        CORE API GATEWAY (C# / ASP.NET Core 8)                          │
│  • Паттерн REPR (FastEndpoints: 1 файл = 1 эндпоинт)                                   │
│  • CQRS: EF Core 8 (Write) + Dapper (High-Speed Read)                                  │
│  • Обработка Circuit Breaker (Polly), MassTransit Consumer                             │
└──────────────┬────────────────────┬────────────────────┬───────────────────────────────┘
               │                    │                    │
        AMQP   │              gRPC  │             S3     │      SQL / Cache / Traces
               ▼                    ▼                    ▼           ▼
┌──────────────────────┐ ┌────────────────────┐ ┌──────────────┐ ┌────────────────────────┐
│  SCRAPER ENGINE      │ │  ANALYTICS ENGINE  │ │ CLOUDFLARE R2│ │ INFRASTRUCTURE & LGTM  │
│  (Python / Crawlee)  │ │  (Python / FastAPI)│ │ (S3 Cloud)   │ │ • PostgreSQL 16        │
│  • Mobile API / Web  │ │  • IQR Analytics   │ │ • Фотографии │ │ • Dragonfly Cache      │
│  • TLS / Anti-Bot    │ │  • gRPC Endpoint   │ │   объявлений │ │ • RabbitMQ Broker      │
└──────────────────────┘ └────────────────────┘ └──────────────┘ └────────────────────────┘
```

### 1.2. Дерево файлов и структурирование кода (Directory Layout)

```
autoradar/
├── docker-compose.yml              # Оркестрация всех контейнеров
├── Caddyfile                       # Точка входа Caddy Reverse Proxy
├── .github/workflows/deploy.yml    # CI/CD пайплайн сборки и деплоя
└── src/
    ├── AutoRadar.Api/              # Core API на C# .NET 8 (REPR + CQRS)
    │   ├── Features/               # Vertical Slices (Модули фич: Auth, Listings, Ingest)
    │   ├── Domain/                 # Доменные агрегаты и сущности
    │   ├── Infrastructure/         # EF DbContext, Dapper подключения, MassTransit, gRPC клиенты
    │   └── Common/                 # Middleware, фильтры ошибок, Rate Limiter
    │
    ├── AutoRadar.Frontend/         # SvelteKit 2 + Svelte 5 + Tailwind v4
    │   └── src/
    │       ├── hooks.server.ts     # BFF Серверная логика (Сессии, Куки, Прокси)
    │       ├── lib/                # UI Компоненты, Руны-сторы, Клиентские API
    │       └── routes/             # SSR/CSR Страницы (Каталог, Карточка авто, Авторизация)
    │
    └── AutoRadar.Python/           # Скраперы и Аналитический Движок ML
        ├── scraper/                # Модуль сбора данных (Fetchers, Extractors, Normalizers)
        ├── analytics/              # gRPC Сервис расчета медианных цен и очистки IQR
        └── protos/                 # Protobuf файлы контрактов gRPC
```

## 🛠️ 2. Технический Стек и Выбор Технологий (ADR)

|   |   |   |   |   |
|---|---|---|---|---|
|**Компонент**|**Выбранный стек**|**Архитектурное обоснование**|**Альтернативы**|**Компромиссы (Trade-offs)**|
|**Frontend**|**SvelteKit + Svelte 5 + Tailwind v4**|Компиляция в чистый императивный JS без Virtual DOM. Руны (`$state`, `$derived`) обеспечивают мгновенный отклик UI.|React / Next.js, Vue 3|Меньше готовых экосистемных библиотек, требуется написание собственных UI-адаптеров.|
|**BFF Server**|**SvelteKit Node Adapter**|Полная изоляция JWT-сессий на сервере, защита от XSS/CSRF через `SameSite=Strict` HttpOnly cookies.|Direct Client-to-API|Дополнительный сетевой хоп для HTTP-запросов.|
|**Core API**|**C# / .NET 8 + FastEndpoints**|Архитектура REPR (1 файл = 1 эндпоинт). Высочайшая пропускная способность Kestrel (.NET 8).|ASP.NET Controllers, Go|Строгая вертикальная изоляция требует дисциплин структуры каталогов.|
|**Data Layer**|**EF Core 8 (Write) + Dapper (Read)**|**CQRS**: EF Core берет на себя транзакции и ORM, Dapper отдает сырые DTO за $< 10$ мс.|Only EF Core, Only SQL|Необходимость поддержки двух ORM/DAL слоев одновременно.|
|**Scraper Engine**|**Python 3.11+ / Crawlee + curl_cffi**|Эмуляция TLS-отпечатков браузеров (JA3/JA4) и бесшовная интеграция с ML/Pandas экосистемой.|Node.js Playwright, Go|Потребление памяти Python при масштабировании процессов скрапинга.|
|**Analytics Engine**|**Python / gRPC + Pandas**|Высокоскоростной векторизованный расчет медиан и фильтрация аномалий IQR.|C# MathNet|Передача данных между C# и Python требует gRPC-контракта.|
|**Database**|**PostgreSQL 16**|Строгая реляционная модель + гибридное хранение `JSONB` с GIN-индексацией для опций авто.|MongoDB, MySQL|Требуется настройка TOAST для исключения раздувания таблиц.|
|**Message Broker**|**RabbitMQ 3 + MassTransit**|Гарантия доставки AMQP (Ack/Nack), прозрачные повторы при сбоях и Dead Letter Queue (DLQ).|Kafka, Redis Streams|Повышенные требования к ресурсам оперативной памяти.|
|**In-Memory Cache**|**Dragonfly**|Мультипоточная база данных, в 25 раз быстрее Redis. Хранение справочников и дерева фильтров.|Redis, Memcached|Требуется выделение фиксированного объема RAM в Linux (`memlock`).|

## 🎯 3. Дедупликация и Бизнес-Логика (Smart Match Engine)

### 3.1. Конвейер сопоставления объявлений (Smart Match Engine)

Статическое MD5-хеширование строк **запрещено**, так как идентичные автомобили на разных площадках имеют разное текстовое описание и форматирование.

```
flowchart TD
    A[Входящее объявление] --> B{Есть VIN?}
    B -- Да --> C[Точный поиск по VIN в БД]
    B -- Нет --> D[Этап 1: Нормализация и очистка строк]
    D --> E[Этап 2: Дискретизация пробега и объема]
    E --> F[Этап 3: Расчет D-Hash главных фотографий]
    F --> G[Этап 4: Расчет итогового Confidence Score]
    G --> H{Confidence Score}
    H -- >= 90% --> I[Автоматическое слияние дублей]
    H -- 70% - 89% --> J[Очередь ручной модерации]
    H -- < 70% --> K[Создание нового объявления]
```

### 3.2. Математическая модель расчета Confidence Score

1. **Дискретизация пробега (**$MileageBucket$**):**
    
      
    
    $$MileageBucket = \lfloor \frac{mileage}{5000} \rfloor \times 5000$$
2. **Оценка визуального сходства (**$S_{\text{visual}}$**) на основе перцептивного хеша (**$D\text{-}Hash$**):**
    
    Вычисляется расстояние Хэмминга $H(d_1, d_2)$ между 64-битными перцептивными хешами изображений:
    
      
    
    $$S_{\text{visual}} = \begin{cases} 1.0, & \text{если } H(d_1, d_2) \le 3 \text{ (сходство } \ge 95\%) \\ 0.5, & \text{если } 4 \le H(d_1, d_2) \le 6 \\ 0.0, & \text{если } H(d_1, d_2) > 6 \end{cases}$$
3. **Техническое соответствие (**$S_{\text{tech}}$**):**
    
    Совпадение полей `generation_id`, `year`, `engine_capacity` дает базовый $S_{\text{tech}} = 1.0$. Совпадение `mileage_bucket` дает дополнительный коэффициент $+0.2$.
    
4. **Географическое соответствие (**$S_{\text{geo}}$**):**
    
    Совпадение нормализованного наименования города дает $S_{\text{geo}} = 1.0$, иначе $0.0$.
    
5. **Итоговая формула оценки доверия (Confidence Score):**
    
      
    
    $$\text{Score} = 0.50 \cdot S_{\text{tech}} + 0.30 \cdot S_{\text{geo}} + 0.20 \cdot S_{\text{visual}}$$

### 3.3. Матрица действий по результатам дедупликации

|   |   |   |
|---|---|---|
|**Диапазон Score**|**Действие системы**|**Модификация данных**|
|$\text{Score} \ge 0.90$|**Автоматическое слияние**|В поле `price` записывается $\min(P_{\text{existing}}, P_{\text{new}})$. Донор добавляется в массив `sources` (`JSONB`).|
|$0.70 \le \text{Score} < 0.90$|**Ручная модерация**|Объявление помещается в таблицу `MODERATION_QUEUE` со статусом `Pending`.|
|$\text{Score} < 0.70$|**Создание нового**|В таблицу `LISTINGS` вставляется новая уникальная запись.|

### 3.4. Состояния и Логика Grace Period

```
stateDiagram-v2
    [*] --> Active: Объявление найдено парсером
    Active --> Active: Найдено при повторном сканировании (Обновление last_seen_at)
    Active --> GracePeriod: Пропало из выдачи донора (Таймер 96 часов)
    GracePeriod --> Active: Повторно появилось в выдаче донора
    GracePeriod --> Frozen: Сбой парсера / Блокировка IP (Заморозка таймера)
    Frozen --> GracePeriod: Восстановление работы парсера
    GracePeriod --> Removed: Превышен порог 96 часов
```

## 🗄️ 4. Схема Базы Данных (PostgreSQL 16 & Dragonfly)

### 4.1. ER-Диаграмма сущностей (PostgreSQL 16)

```
erDiagram
    BRANDS ||--|{ MODELS : contains
    MODELS ||--|{ GENERATIONS : has
    GENERATIONS ||--|{ LISTINGS : classifies
    LISTINGS ||--|{ PRICE_HISTORY : tracks
    LISTINGS ||--|| LISTING_RAW_PAYLOADS : has_raw
    USERS ||--|{ FAVORITES : saves
    LISTINGS ||--|{ FAVORITES : favorited_by

    BRANDS {
        int id PK
        string name
        string slug UK
    }
    MODELS {
        int id PK
        int brand_id FK
        string name
        string slug UK
    }
    GENERATIONS {
        int id PK
        int model_id FK
        string name
        int year_start
        int year_end
    }
    LISTINGS {
        uuid id PK
        string vin
        string dedup_hash UK
        int generation_id FK
        decimal price
        int year
        int mileage
        int mileage_bucket
        int owners_count
        string color
        string dhash
        jsonb sources
        jsonb options
        string status
        timestamp last_seen_at
        timestamp created_at
        timestamp updated_at
    }
    LISTING_RAW_PAYLOADS {
        uuid listing_id PK_FK
        jsonb raw_payload
        timestamp updated_at
    }
    PRICE_HISTORY {
        bigint id PK
        uuid listing_id FK
        decimal price
        timestamp recorded_at
    }
```

### 4.2. Словарь данных (Data Dictionary) Таблиц

#### Таблица `LISTINGS` (Основной реестр объявлений)

|   |   |   |   |
|---|---|---|---|
|**Колонка**|**Тип данных**|**Ограничения**|**Назначение и Описание**|
|`id`|`UUID`|Primary Key, Default: `uuid_generate_v4()`|Уникальный системный идентификатор.|
|`vin`|`VARCHAR(17)`|Nullable|17-значный VIN-код (если указан).|
|`dedup_hash`|`VARCHAR(32)`|Not Null, Unique|Вычисленный MD5-хеш нормализованных параметров.|
|`generation_id`|`INT`|Not Null, FK (`generations.id`)|Ссылка на поколение модели авто.|
|`price`|`NUMERIC(12,2)`|Not Null|Актуальная минимальная цена в рублях.|
|`year`|`INT`|Not Null|Год выпуска транспортного средства.|
|`mileage`|`INT`|Not Null|Фактический пробег в километрах.|
|`mileage_bucket`|`INT`|Not Null|Дискретизированный пробег с шагом 5000 км.|
|`owners_count`|`INT`|Not Null, Default: `1`|Количество владельцев по ПТС.|
|`color`|`VARCHAR(50)`|Not Null|Нормализованное наименование цвета.|
|`dhash`|`VARCHAR(16)`|Nullable|64-битный перцептивный $D\text{-}Hash$ главной фотографии.|
|`sources`|`JSONB`|Not Null, Default: `'[]'`|Массив ссылок и оригинальных цен с площадок-доноров.|
|`options`|`JSONB`|Not Null, Default: `'{}'`|Динамические опции и комплектация (GIN-индекс).|
|`status`|`VARCHAR(20)`|Not Null, Default: `'Active'`|Статус: `Active`, `GracePeriod`, `Removed`.|
|`last_seen_at`|`TIMESTAMPTZ`|Not Null, Default: `NOW()`|Время последнего обнаружения скрапером.|
|`created_at`|`TIMESTAMPTZ`|Not Null, Default: `NOW()`|Дата и время первичного создания записи.|
|`updated_at`|`TIMESTAMPTZ`|Not Null, Default: `NOW()`|Дата и время последнего обновления записи.|

#### Таблица `LISTING_RAW_PAYLOADS` (Изолированное хранилище сырых JSON)

|   |   |   |   |
|---|---|---|---|
|**Колонка**|**Тип данных**|**Ограничения**|**Назначение и Описание**|
|`listing_id`|`UUID`|Primary Key, FK (`listings.id` ON DELETE CASCADE)|Идентификатор объявления.|
|`raw_payload`|`JSONB`|Not Null|Полный неотфильтрованный ответ API/HTML донора.|
|`updated_at`|`TIMESTAMPTZ`|Not Null, Default: `NOW()`|Время сохранения ответа.|

### 4.3. Стратегия Индексации БД

|   |   |   |   |   |
|---|---|---|---|---|
|**Название индекса**|**Целевая таблица**|**Колонки**|**Тип индекса**|**Условие (Partial Index) / Назначение**|
|`idx_listings_catalog`|`listings`|`(generation_id, price, year, mileage_bucket)`|B-Tree|`WHERE status = 'Active'` — ускорение фильтрации каталога.|
|`idx_listings_vin`|`listings`|`(vin)`|B-Tree|`WHERE vin IS NOT NULL` — точечный поиск при дедупликации.|
|`idx_listings_dedup`|`listings`|`(dedup_hash)`|B-Tree|Уникальный поиск по дедупликационному хешу.|
|`idx_options_gin`|`listings`|`(options)`|GIN|Поиск по динамическим JSONB опциям автомобиля.|

### 4.4. Схема структуры данных Dragonfly Cache

|   |   |   |   |
|---|---|---|---|
|**Ключ / Шаблон**|**Тип данных**|**TTL**|**Описание и Назначение**|
|`catalog:brands:tree`|`String (JSON)`|24 часа|Полная иерархическая структура Марка $\rightarrow$ Модель $\rightarrow$ Поколение для UI.|
|`listing:{uuid}`|`String (JSON)`|1 час|Кешированный объект карточки автомобиля для быстрых просмотров.|
|`stats:median:{gen_id}:{year}`|`Hash`|12 часов|Медианная цена и IQR диапазоны, рассчитанные Python ML Engine.|
|`rate_limit:ip:{ip_address}`|`String (Int)`|1 минута|Счетчик запросов клиентского IP для защиты API (Sliding Window).|

## 🔌 5. Контракты API, BFF и gRPC

### 5.1. Поток передачи данных SvelteKit BFF Proxy

```
sequenceDiagram
    autonumber
    participant Client as Браузер (Client)
    participant BFF as SvelteKit Server (BFF)
    participant CoreAPI as C# Core API Gateway
    participant DB as PostgreSQL 16

    Client->>BFF: POST /api-proxy/listings/search (HttpOnly Cookie)
    Note over BFF: Извлечение JWT из Cookie<br/>Проверка CSRF заголовка
    BFF->>CoreAPI: POST /api/v1/listings/search (Authorization: Bearer <token>)
    Note over CoreAPI: Выполнение Dapper SQL запроса<br/>к базе данных
    CoreAPI->>DB: Выборка по индексу idx_listings_catalog
    DB-->>CoreAPI: Набор строк (Raw DTO)
    CoreAPI-->>BFF: 200 OK + JSON Response
    BFF-->>Client: 200 OK + JSON Response
```

### 5.2. Контракт REST API — Поиск по каталогу (`POST /api/v1/listings/search`)

#### Спецификация входящего запроса (Search Request Schema)

|   |   |   |   |   |
|---|---|---|---|---|
|**Поле**|**Тип**|**Обязательность**|**Правила валидации (FluentValidation)**|**Описание**|
|`generationId`|`Integer`|Опционально|$> 0$|Идентификатор поколения модели.|
|`minPrice`|`Decimal`|Опционально|$\ge 0$, $\le \text{maxPrice}$|Минимальная цена в рублях.|
|`maxPrice`|`Decimal`|Опционально|$\ge \text{minPrice}$|Максимальная цена в рублях.|
|`minYear`|`Integer`|Опционально|$\ge 1900$, $\le \text{CurrentYear}$|Минимальный год выпуска.|
|`maxYear`|`Integer`|Опционально|$\ge \text{minYear}$|Максимальный год выпуска.|
|`page`|`Integer`|Обязательно|Default: `1`, $\ge 1$|Номер запрашиваемой страницы.|
|`pageSize`|`Integer`|Обязательно|Default: `20`, диапазон `[1..100]`|Количество элементов на страницу.|

#### Спецификация исходящего ответа (Search Response Schema)

|   |   |   |
|---|---|---|
|**Поле**|**Тип**|**Описание**|
|`items`|`Array[ListingItem]`|Массив объектов объявлений (Идентификатор, VIN, Цена, Пробег, Цвет, Источники).|
|`page`|`Integer`|Номер текущей страницы.|
|`pageSize`|`Integer`|Размер страницы.|
|`totalItems`|`Integer`|Общее количество найденных записей по фильтру.|

### 5.3. Спецификация gRPC Контракта (`AnalyticsService`)

Сервис предназначен для межсервисного взаимодействия C# Core API и Python Analytics Engine по протоколу gRPC.

- **Сервис:** `AnalyticsService`
    
- **Метод:** `CalculateFairPrice`
    
- **Таймаут выполнения (SLA):** 2000 мс.
    

#### Поля запроса (`FairPriceRequest`)

|   |   |   |   |
|---|---|---|---|
|**ID Поля**|**Наименование**|**Тип gRPC**|**Описание**|
|`1`|`generation_id`|`int32`|Идентификатор поколения автомобиля.|
|`2`|`year`|`int32`|Год выпуска.|
|`3`|`current_price`|`double`|Текущая стоимость анализируемого авто.|

#### Поля ответа (`FairPriceResponse`)

|   |   |   |   |
|---|---|---|---|
|**ID Поля**|**Наименование**|**Тип gRPC**|**Описание**|
|`1`|`median_price`|`double`|Рассчитанная медианная цена по методу IQR.|
|`2`|`price_delta_percent`|`double`|Процентное отклонение от рыночной цены ($\Delta\%$).|
|`3`|`market_badge`|`string`|Значение бейджа: `BelowMarket`, `FairPrice`, `AboveMarket`.|

## 🐍 6. Инженерный Регламент и Архитектура Парсеров (Scraper Engine)

### 6.1. Каскадная система приоритетов сбора (Priority Cascade System)

```
┌────────────────────────────────────────────────────────────────────────┐
│  ПРИОРИТЕТ 1: Mobile API Reverse Engineering                           │
│  • Анализ приложения через Frida / HTTP Toolkit                         │
│  • Нативные JSON-ответы, отсутствуют Cloudflare/Turnstile JS-проверки  │
│  • Минимальный трафик, фиксированные структуры API                     │
└───────────────────────────────────┬────────────────────────────────────┘
                                    │ Fail (403 / Signature Change)
                                    ▼
┌────────────────────────────────────────────────────────────────────────┐
│  ПРИОРИТЕТ 2: Lightweight HTTP + TLS Spoofing (curl_cffi)              │
│  • Прямые HTTP-запросы к Web API или SSR HTML                          │
│  • Подмена TLS Fingerprint (JA3/JA4) под реальный Chrome/Safari        │
│  • Парсинг через selectolax (C-based HTML parser)                      │
└───────────────────────────────────┬────────────────────────────────────┘
                                    │ Fail (Hard JS Challenge / Akamai)
                                    ▼
┌────────────────────────────────────────────────────────────────────────┐
│  ПРИОРИТЕТ 3: Headless Playwright / Stealth Browser                    │
│  • Запуск изолированного контекста с подменой fingerprint (playwright) │
│  • Выполнение JavaScript, прохождение Turnstile / Cloudflare Captcha   │
│  • Перехват отрендеренных сетевых ответов (Network Response Sniffing)  │
└────────────────────────────────────────────────────────────────────────┘
```

### 6.2. Матрица правил обхода Anti-Bot систем и ротации прокси

```
flowchart TD
    A[Инициализация скрапинга] --> B[Назначение Sticky Session IP из пула]
    B --> C[Выполнение HTTP-запроса с TLS Spoofing]
    C --> D{Результат ответа}
    D -- 200 OK --> E[Передача данных в Extractor]
    D -- 403 Forbidden / 429 Too Many --> F[Пометка IP как Banned в Dragonfly на 15 мин]
    D -- CAPTCHA Challenge --> G[Переключение контекста на Playwright]
    F --> H[Смена IP в Sticky Session]
    H --> I{Число повторов < 3?}
    I -- Да --> C
    I -- Нет --> J[Публикация события сбоя в Tracing/Loki]
```

### 6.3. Единый Пайплайн Обработки Данных (Pipeline Pattern)

```
┌──────────────┐     ┌──────────────┐     ┌──────────────────┐     ┌────────────────┐
│   FETCHER    │ ──> │  EXTRACTOR   │ ──> │   NORMALIZER     │ ──> │   PUBLISHER    │
│ Получение    │     │ Извлечение   │     │ Маппинг в Enum,  │     │ Публикация     │
│ JSON / HTML  │     │ сырых полей  │     │ очистка, D-Hash  │     │ в RabbitMQ     │
└──────────────┘     └──────────────┘     └──────────────────┘     └────────────────┘
```

### 6.4. Спецификация события публикации в брокер (`ListingScrapedEvent`)

|   |   |   |   |
|---|---|---|---|
|**Поле**|**Тип данных**|**Обязательность**|**Правила нормализации и преобразования**|
|`source`|`String`|Not Null|Идентификатор площадки: `autoru`, `avito`, `drom`.|
|`external_id`|`String`|Not Null|Внутренний ID объявления на площадке-доноре.|
|`url`|`String`|Not Null|Валидный канонический URL объявления.|
|`vin`|`String`|Nullable|Приведение к верхнему регистру, 17 символов.|
|`dedup_hash`|`String`|Not Null|MD5-хеш нормализованных ключевых полей.|
|`price`|`Decimal`|Not Null|Очистка от пробелов и валют (`"1 500 000 руб"` $\rightarrow$ `1500000.00`).|
|`year`|`Integer`|Not Null|Целое число года.|
|`mileage`|`Integer`|Not Null|Числовое значение пробега в км.|
|`mileage_bucket`|`Integer`|Not Null|Округление вниз до кратного 5000 км.|
|`transmission`|`Enum`|Not Null|Маппинг синонимов (`"Автомат"`, `"AT"`, `"АКПП"` $\rightarrow$ `"Automatic"`).|
|`dhash`|`String`|Nullable|16-ричная строка 64-битного хеша первой фотографии.|
|`scraped_at`|`DateTime`|Not Null|Время сбора в формате UTC ISO-8601.|

### 6.5. Алгоритм очистки аномальных цен по методу межквартильного размаха (IQR)

```
flowchart TD
    A[Выборка цен по generation_id и year] --> B{Размер выборки N >= 10?}
    B -- Нет --> C[Отмена расчета: Недостаточно данных]
    B -- Да --> D[Сортировка массива цен по возрастанию]
    D --> E[Расчет первого квартиля Q1 - 25%]
    D --> F[Расчет третьего квартиля Q3 - 75%]
    E & F --> G[Расчет межквартильного размаха: IQR = Q3 - Q1]
    G --> H[Вычисление границ: Lower = Q1 - 1.5*IQR, Upper = Q3 + 1.5*IQR]
    H --> I[Фильтрация: Удаление цен за пределами [Lower, Upper]]
    I --> J[Расчет медианы очищенного массива]
    J --> K[Запись результата в Dragonfly Cache]
```

## ⚡ 7. Frontend Architecture (SvelteKit 2 + Svelte 5)

### 7.1. Схема реактивного потока состояний Svelte 5 (Runes Flow)

```
flowchart TD
    A[Пользователь меняет фильтр на UI] --> B[Обновление реактивного состояния $state]
    B --> C[Вычисление производных $derived: activeFiltersCount]
    B --> D[Запуск побочного эффекта $effect]
    D --> E[Задержка Debounce 300 мс]
    E --> F[Синхронизация параметров с URL через goto]
    F --> G[Вызов fetch к SvelteKit BFF Proxy]
    G --> H[Обновление списка объявлений на UI]
```

### 7.2. Матрица вариантов рендеринга страниц (Rendering Strategy)

|   |   |   |
|---|---|---|
|**Маршрут (Route)**|**Стратегия рендеринга**|**Обоснование выбора**|
|`/` (Главная)|**SSR + ISR**|Первичная быстрая загрузка LCP, кеширование публичных блоков.|
|`/listings` (Каталог)|**CSR (Client-Side Rendering)**|Мгновенная реактивная фильтрация и пагинация без перезагрузки всей страницы.|
|`/listings/[id]` (Карточка)|**SSR (Server-Side Rendering)**|Идеальное SEO, генерация OpenGraph мета-тегов для шеринга в соцсетях.|
|`/favorites` (Избранное)|**CSR + Client Guard**|Закрытый пользовательский раздел, требующий сессионного токена.|

## ⚡ 8. Отказоустойчивость и Контракты Сбоев (Resilience)

### 8.1. Топология очередей и обработка ошибок скрапинга

```
sequenceDiagram
    autonumber
    participant Scraper as Python Scraper Worker
    participant Broker as RabbitMQ Broker
    participant CoreAPI as C# MassTransit Consumer
    participant Analytics as Python Analytics (gRPC)

    Scraper->>Broker: Публикация ListingScrapedEvent
    alt Сбой обработки сообщения (Exception / Unhandled Error)
        Broker--xCoreAPI: Ошибка обработки сообщения
        Note over Broker: Повтор через 2с, 5с, 10с (Exponential Backoff)
        Broker->>Broker: Перемещение сообщения в raw-listings-dlq
    end
    CoreAPI->>Analytics: gRPC Вызов CalculateFairPrice()
    alt Analytics Engine недоступен (Circuit Breaker OPEN)
        CoreAPI--xAnalytics: Таймаут > 2000 мс
        Note over CoreAPI: Паттерн Fallback:<br/>Установка FairPrice = null
        CoreAPI->>CoreAPI: Успешное сохранение объявления без оценки
    end
```

### 8.2. Матрица стратегий обработки сбоев (Resilience Matrix)

|   |   |   |   |
|---|---|---|---|
|**Компонент / Сбой**|**Порог срабатывания**|**Применяемый паттерн**|**Поведение системы при сбое (Fallback)**|
|**RabbitMQ Consumer**|3 неудачные попытки|Retry with Backoff|Перемещение битого сообщения в `raw-listings-dlq` без блокировки очереди.|
|**gRPC Analytics**|$> 15\%$ ошибок за 10 сек|Circuit Breaker (Polly)|Размыкание цепи на 30 сек. Поле медианной цены возвращает `null`, UI отображает карточку без бейджа.|
|**PostgreSQL Deadlock**|SQLSTATE `40001`|Transaction Retry|Автоматический повтор транзакции до 3 раз с задержкой Jitter.|
|**Dragonfly Cache Fail**|Timeout $> 500$ мс|Cache Aside / Fallback|Прямое обращение с запросом к PostgreSQL.|

## 🚀 9. Инфраструктура, Docker Compose & CI/CD

### 9.1. Сетевая топология и изоляция контейнеров

```
flowchart TD
    Client([Клиент / Браузер]) -->|HTTPS: 443| Caddy[Caddy Reverse Proxy]
    
    subgraph Isolated Docker Network [autoradar-net]
        Caddy -->|HTTP: 3000| Svelte[SvelteKit Frontend Node]
        Caddy -->|HTTP: 5000| API[C# Core API]
        
        PyWorker[Python Scraper Engine] -->|AMQP: 5672| RabbitMQ[RabbitMQ Broker]
        RabbitMQ -->|Consume Events| API
        
        API -->|Read / Write| Postgres[(PostgreSQL 16)]
        API -->|Cache / Rate Limit| Dragonfly[(Dragonfly DB)]
        
        API -.->|gRPC: 50051| PyAnalytics[Python Analytics Engine]
        PyAnalytics -->|Read / Write Medians| Dragonfly
    end
```

### 9.2. Спецификация конфигурации контейнеров (Container Matrix)

|   |   |   |   |
|---|---|---|---|
|**Сервис**|**Базовый Docker Image**|**Назначение**|**Проверка здоровья (Health Check)**|
|`caddy`|`caddy:2-alpine`|Точка входа, SSL Let's Encrypt, HTTP/3.|HTTP Запрос на порт 80/443.|
|`postgres`|`postgres:16-alpine`|Реляционное хранилище данных.|`pg_isready -U autoradar_user`|
|`dragonfly`|`dragonflydb/dragonfly`|Высокоскоростной In-Memory кеш.|`redis-cli ping`|
|`rabbitmq`|`rabbitmq:3.13-management`|Брокер сообщений AMQP.|`rabbitmq-diagnostics ping`|
|`api`|Custom Build (.NET 8)|Core API Gateway и потребитель очередей.|HTTP Запрос `/healthz`|
|`frontend`|Custom Build (Node 20)|BFF Сервер и SvelteKit.|HTTP Запрос `/`|
|`python-worker`|Custom Build (Python 3.11)|Скрапер и gRPC Сервис аналитики.|gRPC Check / Process Check|

### 9.3. Пайплайн непрерывной интеграции и развертывания (CI/CD Pipeline)

```
flowchart LR
    A[Git Push main] --> B[GitHub Actions Runner]
    B --> C[Параллельная сборка Docker Images]
    C --> D[Публикация в GitHub Container Registry]
    D --> E[SSH Подключение к целевому VPS]
    E --> F[Выполнение docker compose pull & up]
    F --> G[Очистка старых образов image prune]
```

## ✅ 10. Матрица Верификации и Граничные Сценарии

### 10.1. Ограничения проекта (Non-Goals)

- ❌ Разработка графического интерфейса модератора для ручной склейки дубликатов на текущем этапе.
    
- ❌ Поддержка интеграций с внешними платежными шлюзами.
    
- ❌ Полнотекстовый поиск по неструктурированным текстовым комментариям продавцов.
    
- ❌ Хранение истории изменения цен для удаленных (`Removed`) объявлений сроком более 30 дней.
    

### 10.2. Тестовые сценарии приемки (Acceptance Criteria)

|   |   |   |
|---|---|---|
|**ID**|**Тестовый сценарий (Given-When-Then)**|**Ожидаемый результат и Граничные условия**|
|**REQ-DUP-001**|**Дано:** В БД сохранено объявление $A_1$.<br><br>  <br><br>**Когда:** Парсер отправляет $A_2$ с $H(d_1, d_2) \le 3$ и совпадающим `mileage_bucket`.<br><br>  <br><br>**Тогда:** Новая строка не создается. Обновляется `price` и добавляется ссылка в `sources`.|Пробег отличается $\le 5000$ км. При большем расхождении создается отдельное объявление.|
|**REQ-GRC-002**|**Дано:** Объявление находится в статусе `Active`.<br><br>  <br><br>**Когда:** Объявление пропало из выдачи донора.<br><br>  <br><br>**Тогда:** Статус меняется на `Removed` ровно через **96 часов**.|В случае сбоя сети у парсера таймер Grace Period замораживается.|
|**REQ-RTL-003**|**Дано:** Неавторизованный пользователь делает запросы.<br><br>  <br><br>**Когда:** Частота превышает 60 запросов в минуту.<br><br>  <br><br>**Тогда:** Возвращается статус `429 Too Many Requests`.|Запросы к BFF проксируются без потери клиентского IP (`X-Forwarded-For`).|
|**REQ-ANL-004**|**Дано:** Python ML считает медианную цену группы.<br><br>  <br><br>**Когда:** Размер выборки $N < 10$.<br><br>  <br><br>**Тогда:** Медиана не рассчитывается, бейдж оценки на UI не отображается.|Метод IQR игнорирует экстремальные выбросы цен.|