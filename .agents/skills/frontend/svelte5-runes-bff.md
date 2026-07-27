# 🎨 AutoRadar — Frontend Engineering Guide & Skills

## 1. Svelte 5 Runes Architecture
- **`$state()`:** Локальное и глобальное реактивное состояние. Аналог `useState` из React, но без пересоздания функции компонента.
- **`$derived()`:** Вычисляемые производные значения. Автоматически пересчитывается при изменении зависимых `$state`.
- **`$effect()`:** Побочные эффекты. Замена `useEffect`. Используется для синхронизации с URL, вызовов API и подписок.

## 2. BFF (Backend-For-Frontend) & Session Security
- Клиентский браузер **никогда не обращается напрямую** к C# Core API.
- Все запросы идут через SvelteKit Server (`hooks.server.ts` / `/api-proxy/`).
- JWT-токены хранятся в защищенных **HttpOnly Cookies** со статусом `SameSite=Strict`.
- BFF извлекает токен из куки и подставляет заголовок `Authorization: Bearer <token>` при проксировании в Core API.

## 3. UI Aesthetics & Performance
- Использовать **Tailwind CSS v4** для верстки.
- Обязателен **Debounce 300мс** при вводе в фильтрах каталога перед отправкой запроса на сервер.
- Карточки авто и списки должны иметь визуальный отклик (hover-эффекты, плавные скелетоны при загрузке).
