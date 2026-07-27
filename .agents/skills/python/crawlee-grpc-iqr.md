# 🐍 AutoRadar — Python Scraper & Analytics Guide

## 1. Scraper Cascade & TLS Spoofing
- **Приоритет 1 (Mobile API):** Извлечение нативных JSON откликов мобильных приложений доноров.
- **Приоритет 2 (`curl_cffi` + TLS Spoofing):** Подмена отпечатков TLS Handshake (JA3/JA4) под актуальный Chrome/Safari для пробития простых Cloudflare брошек.
- **Приоритет 3 (Playwright Stealth):** Использование headless-браузера только при сложнейших JS-проверках и капчах.

## 2. Analytics & IQR Price Cleaning
- Метод **Межквартильного размаха (IQR)** отсекает аномальные цены (заниженные из-за кредитов или завышенные аномалии):
  $$IQR = Q_3 - Q_1$$
  $$\text{Bounds} = [Q_1 - 1.5 \cdot IQR, Q_3 + 1.5 \cdot IQR]$$
- Вычисления выполняются векторизованно в **Pandas** по группам `generation_id` + `year`.
- Запрещено считать медиану при выборке $N < 10$.

## 3. gRPC Contracts
- Сервис `AnalyticsService` с методом `CalculateFairPrice`.
- Спецификации хранятся в `.proto` файлах в `src/AutoRadar.Python/protos/`.
