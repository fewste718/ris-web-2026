# Модель данных

## Словарь проекта

| Термин курса | Термин моей темы |
|---|---|
| Ticket | Заявка технической поддержки (`SupportTicket`) |
| Site | Оборудование (`Equipment`) |
| User | Сотрудник системы: диспетчер или инженер (`User`) |
| Организация-клиент | Получатель услуги (`Client`) |

## ER-диаграмма

```mermaid
erDiagram
    Client ||..o{ Equipment : "имеет оборудование"
    Equipment ||..o{ SupportTicket : "указано в заявках"
    User ||..o{ SupportTicket : "создаёт"
    User |o..o{ SupportTicket : "назначен исполнителем"

    Client {
        int id PK
        string name
    }

    Equipment {
        int id PK
        string name
        int clientId FK
    }

    User {
        int id PK
        string login UK
        string fullName
        string role
        string passwordHash
    }

    SupportTicket {
        int id PK
        string number UK
        string title
        string description
        string status
        int equipmentId FK
        int createdByUserId FK
        int assigneeUserId FK "может быть null"
        datetime createdAt
    }
```

**Связи словами:**

- У одного клиента может быть много единиц оборудования; каждая единица относится к одному клиенту.
- По одной единице оборудования может быть много заявок; у каждой заявки есть одно оборудование.
- Один диспетчер может создать много заявок; у каждой заявки один автор.
- Один инженер может исполнять много заявок; у заявки может быть ноль или один исполнитель.
- Организация-клиент заявки определяется через `SupportTicket.equipmentId → Equipment.clientId → Client.id`.

## Ключи

| Сущность | Первичный ключ (PK) | Внешние ключи (FK) | Уникальные поля (UK) |
|---|---|---|---|
| Client | id | — | — |
| Equipment | id | clientId → Client.id | — |
| User | id | — | login |
| SupportTicket | id | equipmentId → Equipment.id; createdByUserId → User.id; assigneeUserId → User.id | number |

`Equipment.clientId`, `equipmentId` и `createdByUserId` обязательны. `assigneeUserId` допускает `null`. Удаление используемого оборудования, клиента или пользователя не должно нарушать связи заявок. Перенос оборудования между клиентами не предусмотрен.

## Поля главного объекта

| Поле | Тип PostgreSQL | Обязательное | Смысл и ограничение |
|---|---|---|---|
| id | integer | да | Положительный технический ключ, формируется сервером |
| number | varchar(32) | да | Отдельный уникальный номер, например `SUP-2026-0001` |
| title | varchar(80) | да | Заголовок, 5–80 символов после удаления пробелов по краям |
| description | varchar(500) | да | Описание, 10–500 символов после удаления пробелов по краям |
| status | varchar(16) | да | Только `New`, `InProgress`, `Closed`, `Cancelled`; при создании `New` |
| equipmentId | integer | да | Положительная ссылка на существующее оборудование |
| createdByUserId | integer | да | Ссылка на вошедшего диспетчера; задаётся сервером |
| assigneeUserId | integer | нет | Ссылка на инженера; при создании `null` |
| createdAt | timestamp with time zone | да | Дата и время создания; задаются сервером, в API передаются в UTC |

У `Client` обязательны `id` и `name`; у `Equipment` — `id`, `name`, `clientId`; у `User` — `id`, `login`, `fullName`, `role`, `passwordHash`. Значения `User.role` — `Dispatcher` или `Engineer`. В `passwordHash` хранится хеш, а не пароль; это поле не включается в ответы API.

## Статусы и назначение

| Исходный статус | Действие | Кто выполняет | Результат |
|---|---|---|---|
| Записи ещё нет | Создание | Диспетчер | `New`, исполнитель отсутствует |
| New | Назначение или переназначение | Диспетчер | Меняется исполнитель, статус остаётся `New` |
| New | Взять в работу | Только назначенный инженер | InProgress |
| InProgress | Завершить | Только назначенный инженер | Closed |
| New или InProgress | Отменить | Диспетчер | Cancelled |

`Closed` и `Cancelled` — конечные состояния. Другие переходы и назначение после начала работы запрещены. Отмена сохраняет запись и назначенного исполнителя, если он был указан.

## Проверка 3НФ

Каждая сущность имеет отдельный ключ `id`; её неключевые атрибуты описывают только эту сущность. Название оборудования хранится в `Equipment`, название клиента — в `Client`, данные сотрудника — в `User`. В `SupportTicket` хранятся ссылки, а не копии этих названий и ФИО.

Поле `clientId` не дублируется в заявке: клиент определяется по `equipmentId`. Поэтому в заявке нет дополнительной зависимости `equipmentId → clientId` между неключевыми полями. Переименование клиента или оборудования выполняется в одной записи справочника.

## SQL-схема ЛР9

Схема реализована в `db/schema.sql`: `Client` → `clients`, `Equipment` → `equipment`, `User` → `users`, `SupportTicket` → `support_tickets`. Имена SQL записаны без кавычек в `snake_case`; имена полей JSON ЛР8 сохраняются.

`clients.name`, `equipment.name` и `users.full_name` имеют длину до 200 символов. Для `users.login` предел равен 100, для `users.password_hash` — 256. Индексы внешних ключей используют суффикс `_idx`. В итоговой схеме EF имена и состав индексов совпадают с SQL.

| Поле модели / JSON | Столбец SQL |
|---|---|
| clientId у оборудования | equipment.client_id |
| fullName | users.full_name |
| passwordHash | users.password_hash |
| equipmentId | support_tickets.equipment_id |
| createdByUserId | support_tickets.created_by_user_id |
| assigneeUserId | support_tickets.assignee_user_id |
| createdAt | support_tickets.created_at |

Остальные имена полей (`id`, `name`, `login`, `role`, `number`, `title`, `description`, `status`) совпадают. Идентификаторы создаются через `GENERATED BY DEFAULT AS IDENTITY`, номер заявки имеет `UNIQUE`, время хранится как `timestamptz`. Ограничения проверяют обязательность полей, существование ссылок, роли, длину и отсутствие пробелов по краям текста, четыре кода статуса. По статусу и `equipment_id` созданы индексы.

В ЛР9 база проверена SQL-запросами независимо от API. В ЛР10 `AppDbContext` сопоставляет эти же таблицы с C#-сущностями, а сервис читает и сохраняет данные через EF Core. Проверка роли автора и исполнителя, доступ к заявкам и разрешённые переходы остаются правилами сервиса; FK подтверждает существование сотрудника, но сам по себе не проверяет его роль.

## Сопоставление с EF Core

| Свойство C# | Столбец PostgreSQL |
|---|---|
| Equipment.ClientId | equipment.client_id |
| User.FullName / PasswordHash | users.full_name / password_hash |
| SupportTicket.EquipmentId | support_tickets.equipment_id |
| SupportTicket.CreatedByUserId | support_tickets.created_by_user_id |
| SupportTicket.AssigneeUserId | support_tickets.assignee_user_id |
| SupportTicket.CreatedAt | support_tickets.created_at |

`SupportTicketStatus` и `UserRole` сохраняются строками с исходными кодами. Обязательность полей, длины, CHECK, внешние ключи и уникальность задаются в `AppDbContext`. Миграция создаёт начальные справочники, после чего HTTP-запросы читают их из БД. `ReferenceData` содержит данные для миграций и проверки сервиса с хранилищем в памяти.

Технический `id` формирует identity-столбец. Для отдельного человеческого номера добавлена последовательность `support_ticket_number_seq`; уникальный индекс защищает `number` от повторов. Счётчик сохраняется при перезапуске API. Оба PATCH используют транзакцию и блокировку строки до проверки и сохранения изменения.
