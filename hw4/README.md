# КПО дз 4: Orders & Payments

Набор из двух микросервисов для создания заказов и обработки платежей. Сервисы обмениваются событиями через RabbitMQ, хранят данные в отдельных базах PostgreSQL и используют паттерны **Transactional Outbox** и **Inbox**.

## Содержание

- [Архитектура](#архитектура)
- [Сценарий взаимодействия сервисов](#сценарий-взаимодействия-сервисов)
- [Паттерны отказоустойчивости асинхронного взаимодействия](#паттерны-отказоустойчивости-асинхронного-взаимодействия)
- [Технологии](#технологии)
- [Требования](#требования)
- [Запуск](#запуск)
- [Проверка состояния](#проверка-состояния)
- [API](#api)
- [Проверка сквозного сценария через API](#проверка-сквозного-сценария-через-api)
- [Тестирование](#тестирование)
- [Полезные команды](#полезные-команды)
- [Конфигурация](#конфигурация)
- [Использование ИИ](#использование-ии)

## Архитектура

В проект входят следующие компоненты:

| Компонент | Назначение | Внешний адрес |
|---|---|---|
| API Gateway | Единая точка входа, маршрутизация запросов с помощью YARP | `http://localhost:8000` |
| OrdersService | Создание заказов, хранение их статусов и обработка результатов платежей | `http://localhost:5002` |
| PaymentsService | Счета пользователей, пополнение баланса и обработка платежей | `http://localhost:5001` |
| PostgreSQL (orders) | Отдельная база данных заказов | `localhost:5433` |
| PostgreSQL (payments) | Отдельная база данных платежей | `localhost:5432` |
| RabbitMQ | Асинхронный обмен событиями между сервисами | `localhost:5672` |
| RabbitMQ Management | Веб-интерфейс управления RabbitMQ | `http://localhost:15672` |

`OrdersService` и `PaymentsService` разделены на слои `Api`, `Application`, `Domain` и `Infrastructure`. Каждый сервис использует собственную базу данных.

Сервисы взаимодействуют асинхронно через RabbitMQ. `OrdersService` не вызывает `PaymentsService` синхронно: после создания заказа запрос на оплату записывается в Outbox и публикуется фоновым обработчиком. Результат оплаты возвращается отдельным событием.

## Сценарий взаимодействия сервисов

Основной сценарий состоит из двух асинхронных этапов: отправки запроса на оплату и получения результата.

```mermaid
sequenceDiagram
    autonumber
    participant Client as Клиент
    participant Gateway as API Gateway
    participant Orders as OrdersService
    participant OrdersDB as Orders PostgreSQL
    participant Rabbit as RabbitMQ
    participant Payments as PaymentsService
    participant PaymentsDB as Payments PostgreSQL

    Client->>Gateway: POST /accounts
    Gateway->>Payments: Создать счёт пользователя
    Payments->>PaymentsDB: Сохранить Account с балансом 0
    PaymentsDB-->>Payments: Commit
    Payments-->>Gateway: Счёт создан
    Gateway-->>Client: Ответ

    Client->>Gateway: POST /accounts/deposit
    Gateway->>Payments: Пополнить счёт
    Payments->>PaymentsDB: Транзакция: увеличить баланс + BalanceTransaction
    PaymentsDB-->>Payments: Commit
    Payments-->>Gateway: Новый баланс
    Gateway-->>Client: Ответ

    Client->>Gateway: POST /orders
    Gateway->>Orders: Создать заказ + X-User-Id
    Orders->>OrdersDB: Транзакция: заказ NEW + Outbox
    OrdersDB-->>Orders: Commit
    Orders-->>Gateway: 201 Created, orderId, status NEW
    Gateway-->>Client: Ответ с orderId

    loop Фоновая публикация Outbox
        Orders->>OrdersDB: Выбрать необработанные записи
        OrdersDB-->>Orders: Пакет записей Outbox
        Orders->>Rabbit: orders.payment.requested
        Rabbit-->>Orders: Publisher confirm
        Orders->>OrdersDB: Пометить запись опубликованной
    end

    Rabbit->>Payments: OrderPaymentRequested
    Payments->>PaymentsDB: Транзакция: Inbox + списание + журнал + ProcessedPayment + Outbox
    PaymentsDB-->>Payments: Commit
    Payments-->>Rabbit: ACK входного сообщения

    loop Фоновая публикация Outbox
        Payments->>PaymentsDB: Выбрать необработанные записи
        PaymentsDB-->>Payments: Пакет записей Outbox
        Payments->>Rabbit: payments.payment.processed
        Rabbit-->>Payments: Publisher confirm
        Payments->>PaymentsDB: Пометить запись обработанной
    end

    Rabbit->>Orders: PaymentProcessed
    Orders->>OrdersDB: Транзакция: NEW -> FINISHED / CANCELLED
    OrdersDB-->>Orders: Commit
    Orders-->>Rabbit: ACK результата

    Client->>Gateway: GET /orders/{id}
    Gateway->>Orders: Получить заказ
    Orders->>OrdersDB: Прочитать статус
    Orders-->>Gateway: Заказ и текущий статус
    Gateway-->>Client: FINISHED / CANCELLED
```

### Этап 1. Создание заказа и отправка запроса на оплату

1. Клиент отправляет `POST /orders` через Gateway. `X-User-Id` передаётся в `OrdersService`.
2. `CreateOrderUseCase` в одной транзакции PostgreSQL создаёт заказ со статусом `NEW` и запись Outbox с событием `orders.payment.requested`. В событии находятся `MessageId`, `OrderId`, `UserId`, `Amount` и `OccurredAt`.
3. Фоновый `OutboxPublisher` каждые 2 секунды выбирает до 50 неопубликованных записей и отправляет их в topic exchange `payments` с routing key `orders.payment.requested`.
4. Очередь `orders.payment.requested` доставляет событие consumer-у `PaymentsService`.

### Этап 2. Обработка платежа

1. `OrderPaymentConsumer` принимает сообщение с ручным подтверждением доставки (`autoAck = false`).
2. `ProcessOrderPaymentService` проверяет `MessageId` по Inbox. Если сообщение уже обработано, повторное списание не выполняется.
3. Дополнительно сервис ищет ранее сохранённый результат по `OrderId`. Это защищает от повторной оплаты того же заказа, даже если повторный запрос пришёл с другим `MessageId`: сервис формирует событие с уже сохранённым результатом.
4. Если платёж ещё не обрабатывался, сервис проверяет счёт и пытается атомарно списать сумму. При успешном списании в той же транзакции создаются запись в журнале баланса (`BalanceTransaction`), `ProcessedPayment`, Inbox и запись Outbox с результатом. При отсутствии счёта или недостатке средств сохраняется неуспешный результат без списания.
5. Только после успешного завершения транзакции consumer подтверждает исходное сообщение RabbitMQ.

### Этап 3. Публикация результата и обновление заказа

1. `PaymentsService` публикует Outbox-событие `payments.payment.processed` в exchange `payments`.
2. Очередь `payments.payment.processed` доставляет его consumer-у `OrdersService`.
3. `ProcessPaymentResultUseCase` в транзакции переводит заказ из `NEW` в `FINISHED` при результате `Success` или в `CANCELLED` при `Failed`.
4. Consumer отправляет ACK только после успешного завершения транзакции. Клиент может получить актуальный статус через `GET /orders/{id}`.

Создание заказа возвращает управление до завершения оплаты. Поэтому сразу после `POST /orders` нормален статус `NEW`; окончательный статус появляется после асинхронной обработки события.

## Паттерны отказоустойчивости асинхронного взаимодействия

В проекте используется несколько взаимодополняющих механизмов. Они обеспечивают надёжную доставку и обработку при сбоях, но не дают глобальной гарантии exactly-once: система рассчитана на доставку **at-least-once** и безопасную обработку повторов.

### 1. Transactional Outbox

Проблема: запись в PostgreSQL и отправка сообщения в RabbitMQ — две независимые операции. Если сначала сохранить заказ, а затем сервис упадёт до публикации события, платёжный запрос потеряется. Если отправить событие до фиксации транзакции БД, сообщение может описывать несуществующий заказ.

Решение: бизнес-изменение и запись Outbox сохраняются в одной локальной транзакции:

- в `OrdersService`: заказ + `orders.payment.requested`;
- в `PaymentsService`: результат списания, запись журнала баланса, `ProcessedPayment`, Inbox и `payments.payment.processed`.

Отдельный фоновый `OutboxPublisher` читает неопубликованные записи и отправляет их в RabbitMQ. Если публикация не удалась, запись остаётся необработанной и будет выбрана при следующем проходе.

Публикаторы опрашивают БД каждые 2 секунды, пакетами до 50 сообщений. Записи выбираются с `FOR UPDATE SKIP LOCKED`: это не позволяет двум экземплярам publisher одновременно захватить одну и ту же строку, пока действует транзакция.

### 2. Publisher Confirms и устойчивые сообщения

Для publisher-каналов включены Publisher Confirms и confirmation tracking. `BasicPublishAsync` ожидает подтверждения брокера. Сообщения публикуются с `Persistent = true`, exchange и рабочие очереди объявляются durable, а `mandatory = true` позволяет обнаружить сообщение, которое не удалось маршрутизировать в очередь.

Запись Outbox помечается опубликованной/обработанной только после успешного завершения публикации. Ошибка публикации сохраняется в Outbox (`RetryCount`/`LastError` в OrdersService; счётчик и последняя ошибка в PaymentsService), а следующая попытка выполняется фоновым publisher-ом.

### 3. Inbox и идемпотентная обработка

Повторная доставка возможна, например, если consumer успел обработать сообщение, но упал до отправки ACK. Поэтому `PaymentsService` сохраняет `MessageId` входного события в Inbox в той же транзакции, что и платёжные изменения. Повторное сообщение с тем же `MessageId` распознаётся и не приводит к повторному списанию.

Дополнительная защита — сохранённый `ProcessedPayment` с уникальным результатом для `OrderId`. Если запрос на оплату того же заказа пришёл с другим `MessageId`, сервис использует существующий результат и повторно публикует ответ, не списывая деньги второй раз.

У `OrdersService` для результата оплаты отдельная таблица Inbox не используется. Повторная обработка результата защищена переходом состояния заказа: повторный перевод в тот же финальный статус не меняет состояние, а конфликтующий переход в другой финальный статус считается постоянной ошибкой.

### 4. Ручное подтверждение сообщений (ACK/NACK)

Consumers работают с `autoAck = false` и `prefetchCount = 1`:

- ACK отправляется после успешной бизнес-транзакции;
- при временной ошибке сообщение сначала копируется в retry-очередь, и только после успешной публикации исходная доставка подтверждается;
- если отправить сообщение в retry или dead-letter очередь не удалось, исходное сообщение возвращается в очередь через NACK с `requeue = true`.

Таким образом, сообщение не подтверждается до тех пор, пока его обработка или передача на повторную обработку не завершилась успешно.

### 5. Retry-очереди и Dead Letter Queue

Для каждого consumer-а создаются основная очередь, retry-очередь и dead-letter queue:

| Consumer | Основная очередь | Retry queue | Dead-letter queue |
|---|---|---|---|
| PaymentsService | `orders.payment.requested` | `orders.payment.requested.retry` | `orders.payment.requested.dead` |
| OrdersService | `payments.payment.processed` | `payments.payment.processed.retry` | `payments.payment.processed.dead` |

Retry-очереди имеют TTL 5000 мс. После истечения TTL RabbitMQ автоматически возвращает сообщение в исходную очередь через dead-letter exchange и routing key. Счётчик повторов хранится в заголовке `x-retry-count`.

- Временные исключения приводят к повторной попытке. После пяти повторных попыток сообщение переносится в DLQ.
- Некорректный JSON и постоянные доменные ошибки отправляются в DLQ сразу.
- В DLQ сохраняется заголовок с описанием причины (`x-processing-error` или `x-last-error`).

DLQ предназначена для диагностики и последующего ручного анализа/повторного запуска. Самостоятельного механизма автоматического разбора DLQ в проекте нет.

### 6. Конкурентная обработка

Для публикации Outbox используется `FOR UPDATE SKIP LOCKED`, а consumers ограничивают число неподтверждённых сообщений через `prefetchCount = 1`. Списание и пополнение баланса выполняются атомарными SQL-обновлениями с условием на текущий баланс. Это защищает баланс от параллельных операций, которые иначе могли бы прочитать одно значение и перезаписать результат друг друга.

### Ограничения текущей реализации

- Outbox-публикаторы повторяют неудачную публикацию с периодом опроса 2 секунды. Для Outbox нет максимального числа попыток, exponential backoff или отдельной DLQ: запись остаётся в БД и повторяется до успешной публикации.
- Публикатор держит транзакцию PostgreSQL и блокировки строк на время отправки выбранного пакета в RabbitMQ. При медленном брокере это увеличивает длительность транзакций и удержания блокировок.
- Если процесс завершится после подтверждения публикации RabbitMQ, но до фиксации `PublishedAt`/`ProcessedAt` в PostgreSQL, сообщение может быть опубликовано повторно. Поэтому Inbox и идемпотентность бизнес-операций необходимы; exactly-once доставка не заявляется.
- `AutomaticRecoveryEnabled` и `TopologyRecoveryEnabled` включены для соединений consumers, а publishers повторно проверяют соединение перед публикацией. Однако начальное подключение consumers выполняется при старте hosted service: отдельного цикла повторных попыток при недоступном RabbitMQ в момент первого подключения нет. В Docker Compose запуск сервисов зависит от healthcheck RabbitMQ, но для эксплуатации вне Compose этот сценарий нужно учитывать.

## Технологии

- .NET 10 / ASP.NET Core
- PostgreSQL 18
- Entity Framework Core и EF Core Migrations
- RabbitMQ 3 с Management Plugin
- YARP Reverse Proxy
- Docker Compose

## Требования

Для запуска через Docker Compose:

- Docker Engine;
- Docker Compose Plugin (`docker compose`);
- свободные порты `8000`, `5001`, `5002`, `5432`, `5433`, `5672` и `15672`.

Для запуска без Docker дополнительно потребуется .NET SDK 10 и локально запущенные PostgreSQL и RabbitMQ.

## Запуск

```bash
docker compose up --build -d
```

Проверка состояния контейнеров:

```bash
docker compose ps
```

При первом запуске сервисы применяют EF Core migrations автоматически. Дождитесь запуска API и RabbitMQ consumers перед отправкой запросов.

Чтобы посмотреть логи всех сервисов:

```bash
docker compose logs -f
```

Логи отдельного сервиса:

```bash
docker compose logs -f orders-api
docker compose logs -f payments-api
docker compose logs -f gateway
docker compose logs -f rabbitmq
```

## Проверка состояния

После запуска доступны health endpoints:

| Сервис | URL |
|---|---|
| Gateway | `http://localhost:8000/health` |
| OrdersService | `http://localhost:5002/health` |
| PaymentsService | `http://localhost:5001/health` |

`PaymentsService` включает проверку подключения к PostgreSQL в health response.

Swagger доступен напрямую на API-сервисах в Development-окружении:

- OrdersService: `http://localhost:5002/swagger`
- PaymentsService: `http://localhost:5001/swagger`

Swagger UI для Gateway не настроен.

RabbitMQ Management UI:

- URL: `http://localhost:15672`
- Логин: `app`
- Пароль: `app_password`

Указанные учётные данные предназначены только для локального демонстрационного запуска.

## API

Все запросы к бизнес-эндпоинтам должны содержать заголовок `X-User-Id` с GUID пользователя. В этом проекте Gateway передаёт готовый идентификатор пользователя в сервисы.

### Маршруты через API Gateway

| Метод | Маршрут | Назначение |
|---|---|---|
| `POST` | `/accounts` | Создать счёт пользователя |
| `POST` | `/accounts/deposit` | Пополнить баланс |
| `GET` | `/accounts/balance` | Получить баланс |
| `POST` | `/orders` | Создать заказ |
| `GET` | `/orders` | Получить список заказов пользователя |
| `GET` | `/orders/{id}` | Получить заказ по ID |

Прямые маршруты PaymentsService содержат префикс `/api`: например, `POST http://localhost:5001/api/accounts`. Gateway добавляет `/api` при проксировании запросов `/accounts/...`.

### Примеры запросов

Создание GUID пользователя:

```bash
USER_ID="$(python3 -c 'import uuid; print(uuid.uuid4())')"
```

Создание счёта:

```bash
curl -i -X POST http://localhost:8000/accounts \
  -H "X-User-Id: $USER_ID"
```

Пополненить баланс:

```bash
curl -i -X POST http://localhost:8000/accounts/deposit \
  -H "X-User-Id: $USER_ID" \
  -H "Content-Type: application/json" \
  -d '{"amount":100.00}'
```

Получить баланс:

```bash
curl -i http://localhost:8000/accounts/balance \
  -H "X-User-Id: $USER_ID"
```

Создать заказ:

```bash
curl -i -X POST http://localhost:8000/orders \
  -H "X-User-Id: $USER_ID" \
  -H "Content-Type: application/json" \
  -d '{"amount":30.00,"description":"Test order"}'
```

Создание заказа возвращает `201 Created`. В ответе содержится `id` заказа. Сохраните его для проверки статуса:

```bash
ORDER_ID="<id из ответа создания заказа>"

curl -i "http://localhost:8000/orders/$ORDER_ID" \
  -H "X-User-Id: $USER_ID"
```

Заказ сначала имеет статус `NEW`. После асинхронной обработки платежа он переходит в `FINISHED` или `CANCELLED`.

Получите список заказов пользователя:

```bash
curl -i "http://localhost:8000/orders?limit=20&offset=0" \
  -H "X-User-Id: $USER_ID"
```

Для денежных значений разрешены суммы от `0.01` до `9999999999999999.99` с точностью не более двух знаков после запятой.

## Проверка сквозного сценария через API

Для успешной оплаты:

1. Создайте счёт пользователя.
2. Пополните его, например, на `100.00`.
3. Создайте заказ на сумму `30.00`.
4. Дождитесь завершения асинхронной обработки.
5. Проверьте заказ: ожидаемый статус — `FINISHED`.
6. Проверьте баланс: ожидаемое значение — `70.00`.

Если средств недостаточно или счёт отсутствует, заказ должен перейти в `CANCELLED`. При отказе баланс не списывается.

## Тестирование

В корне проекта находится `test-e2e.sh`. Скрипт проверяет health endpoints, наличие consumers в RabbitMQ, создание счёта, пополнение, успешную оплату, отказ при недостатке средств, обработку пользователя без счёта, идемпотентность и конкурентное списание.

```bash
chmod +x test-e2e.sh
./test-e2e.sh
```

Скрипт обращается напрямую к API-сервисам на портах `5001` и `5002`, а к RabbitMQ Management API — на порту `15672`. При необходимости адреса можно переопределить переменными `PAY`, `ORD`, `RABBIT` и `RABBIT_AUTH`. Например:

```bash
PAY=http://localhost:5001 \
ORD=http://localhost:5002 \
RABBIT=http://localhost:15672 \
RABBIT_AUTH=app:app_password \
./test-e2e.sh
```

## Конфигурация

Основные настройки находятся в `docker-compose.yml` и `appsettings.json` соответствующих сервисов.

В Docker Compose используются следующие параметры:

| Параметр | Значение для локального Compose |
|---|---|
| Orders DB | `orders_db`, порт контейнера `5432`, внешний порт `5433` |
| Payments DB | `payments_db`, порт контейнера `5432`, внешний порт `5432` |
| RabbitMQ host | `rabbitmq` |
| RabbitMQ port | `5672` |
| RabbitMQ exchange | `payments` |
| RabbitMQ user | `app` |
| RabbitMQ password | `app_password` |

## Использование ИИ

ИИ-ассистент (ChatGPT) использовался как основной инструмент генерации кода: примерно 70% кода обоих сервисов написано с его помощью, 30% — вручную. Архитектурные решения, межсервисное взаимодействие, отладка и тестирование выполнены самостоятельно.

### Что генерировалось с помощью ИИ

**`OrdersService`**

- Domain: `Order`, `OrderStatus`, доменные исключения.
- Application: `GetOrderUseCase`, `GetListOrdersUseCase`, порты (`IOrderRepository`, `IOutboxRepository`, `IUnitOfWork`, `IIdGenerator`), `PaymentContract/PaymentEvents`.
- Infrastructure: `OrdersDbContext`, конфигурации EF
- Web: `UserMiddleware`, `ExceptionHandlingMiddleware`, `HttpContextExtensions`, DTOs.

**`PaymentsService`**

- Domain: `Account`, `BalanceTransaction`, `InboxMessage`, `OutboxMessage`, `ProcessedPayment`, enum'ы `BalanceTransactionType`, `PaymentResult`, `DomainException`.
- Application: DTOs (`AccountDto`, `BalanceDto`, `DepositRequest`, `OrderPaymentRequested`, `PaymentProcessed`, `PaymentEventTypes`), интерфейсы репозиториев, сервисы `CreateAccountService`, `DepositService`, `GetBalanceService`, `ProcessOrderPaymentService`.
- Infrastructure: `PaymentsDbContext`, конфигурации EF 
- Web: `ExceptionHandlingMiddleware`.

**Общее**

- `docker-compose.yml` (шаблон с двумя PostgreSQL и RabbitMQ).
- Тест `test-e2e.sh`.
- Схема сценаия взаимодействия сервисов.

### Что сделано вручную

**Архитектура и межсервисное взаимодействие**

- Onion Architecture (`Domain → Application → Infrastructure → Web`) в обоих сервисах, направление зависимостей через порты/интерфейсы.
- Контракт сообщений между сервисами:
  - Exchange `payments` (topic, durable).
  - Очереди `orders.payment.requested` (Orders → Payments) и `payments.payment.processed` (Payments → Orders).
  - `messageId` — в AMQP property и в теле сообщения.
  - `PaymentResult` — `Success` / `Failed` + `reason`.
- Идемпотентность: на стороне `OrdersService` — доменные no-op'ы (`Order.Transition`), Inbox не нужен; на стороне `PaymentsService` — Inbox по `messageId` + `UNIQUE(order_id)` + CAS по балансу.
- Транзакционность Outbox: запись бизнес-сущности и сообщения в `outbox` в одной транзакции; `SaveChangesAsync` до `CommitAsync`.
- Application: Основные Use Case-ы (`CreateOrderUseCase`, `ProcessPaymentResultUseCase`)
- Инфраструктура обоих сервисов (кроме конфигураций)
- Оба consumer'а по шаблону: manual ack, retry-очередь с TTL (`x-message-ttl`, dead-letter обратно в основной exchange), DLQ после 5 попыток (`x-retry-count`, `x-last-error`), разделение `DomainException`/`JsonException` (сразу в DLQ) и транзиентных ошибок (retry, при сбое публикации — `BasicNack(requeue: true)`), publisher confirms, `prefetchCount = 1`.
- Web: Контроллеры
- `ApiGateway` (YARP): `Program.cs`, `appsettings.json`, `Dockerfile`.