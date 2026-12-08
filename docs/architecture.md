# Архитектура web-ИС

## Схема из трёх узлов

```mermaid
flowchart LR
    Browser["Vue 3 + Vite<br>localhost:5173"]
    API["ASP.NET Core Web API<br>localhost:5000"]
    DB[("PostgreSQL<br>localhost:5432")]

    Browser -- "HTTP: POST /api/support-tickets" --> API
    API -- "Запросы к БД" --> DB
```

**Это и есть архитектура web-ИС семестра.**

Vue отображает формы и список. ASP.NET Core проверяет данные, права и переходы статусов. PostgreSQL хранит заявки, оборудование, клиентов и пользователей. Браузер обращается только к API, чтобы серверные правила нельзя было обойти прямой записью в БД.

## Слои API

- `SupportTicketsController` вызывает `ISupportTicketService`. Сервис отвечает за права, правила назначения и переходы статусов. `ISupportTicketStore` выполняет чтение и запись. `EfSupportTicketStore` использует PostgreSQL и проверяет переход под блокировкой строки в транзакции. Для проверки сервиса без БД можно передать `InMemorySupportTicketStore` с учебными справочниками.
- `EquipmentController` и `UsersController` вызывают `IReferenceDataService`. Сервис проверяет фильтр инженеров и читает справочники через `AppDbContext`.
- `AuthController` вызывает `IAuthService`. Сервис проверяет учётные данные, выдаёт JWT и возвращает сведения о сотруднике.

## Пример запроса

```http
POST /api/support-tickets HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "title": "Не печатает сетевой принтер",
  "equipmentId": 7,
  "description": "После отправки задания документ не появляется в очереди принтера"
}
```

Сервер определяет вошедшего диспетчера, проверяет оборудование и сохраняет `SupportTicket` со статусом `New`. Ответ — `201 Created`, заголовок `Location: /api/support-tickets/17` и созданная заявка с техническим `id` и номером `number`.
