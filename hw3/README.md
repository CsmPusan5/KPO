# ВышBuild — микросервисная серверная часть

Система приёма сдач домашних работ с автоматической проверкой «собираемости»
проекта и сводкой для преподавателя.

---

## Содержание

1. [Быстрый старт](#быстрый-старт)
2. [Ответы на обязательные вопросы](#ответы-на-обязательные-вопросы)
3. [Архитектура](#архитектура)
4. [Алгоритм «сборки»](#алгоритм-сборки)
5. [Синхронное взаимодействие](#синхронное-взаимодействие)
6. [API](#api)
7. [Документация API (Swagger / OpenAPI / Postman)](#документация-api)
8. [Обработка ошибок](#обработка-ошибок)
9. [Тестирование](#тестирование)
10. [Структура репозитория](#структура-репозитория)
11. [Известные ограничения](#известные-ограничения)
12. [Что сделал ИИ, что изменили вручную](#что-сделал-ии-что-изменили-вручную)
13. [Что дальше](#что-дальше)

---

## Быстрый старт

### Требования

- Docker 24+ и Docker Compose V2.
- Свободный порт `8080` (Gateway).

### Запуск

```bash
# 1. Собрать образы и поднять всё
docker compose up --build -d

# 2. Дождаться healthy (30–40 секунд)
docker compose ps
# NAME                         STATUS
# hw3-store-db-1               Up (healthy)
# hw3-analysis-db-1            Up (healthy)
# hw3-file-storing-service-1   Up (healthy)
# hw3-file-analysis-service-1  Up (healthy)
# hw3-gateway-1                Up (healthy)

# 3. Проверить, что Gateway отвечает
curl -s http://localhost:8080/health
# Healthy

# 4. Прогнать end-to-end
chmod +x scripts/e2e.sh
./scripts/e2e.sh
# ...
# E2E: ALL OK
```

### Остановка

```bash
docker compose down        # данные в volume'ах остаются
docker compose down -v     # удалить данные (чистый старт)
```

### Публичные порты

Снаружи доступен только `http://localhost:8080` (Gateway). Store и Analysis
изолированы в docker-сети (`expose: ["8080"]`, без `ports:`).

---

## Ответы на обязательные вопросы

### 1. Как разрезаны ответственности Store / Analysis / Gateway

| Сервис | Что делает | Что не делает | Своя БД? |
|---|---|---|---|
| **File Storing Service** | принимает файл, пишет на диск, ведёт `assignments`/`artifacts`/`submissions`, отдаёт артефакты | не анализирует, не знает про build-отчёты, не оркестрирует | `store-db` |
| **File Analysis Service** | скачивает артефакт из Store, гоняет проверку, хранит `build_reports`, отдаёт отчёты | не хранит файлы, не знает про студентов/задания (только id), не оркестрирует | `analysis-db` |
| **API Gateway** | единая точка входа, синхронно вызывает Store → Analysis, склеивает ответы, различает 404/502 | не хранит состояние, не имеет своей БД, не содержит бизнес-правил | нет |

**Правило разделения:** Store владеет файлом и сдачей, Analysis - вердиктом,
Gateway — пользовательским сценарием. Каждый сервис можно заменить
независимо.

**Что специально не слито:** Analysis не пишет в `store-db`, Store не пишет в
`analysis-db`. Связь — только через `submission_id`/`artifact_id` (обычные
`Guid`, без FK между базами). Database-per-service; иначе сервисы превращаются
в распределённый монолит.

### 2. End-to-end сценарий сдачи (пошагово, кто кого вызывает)

```
Клиент → POST /api/submissions (multipart: file + assignment_id + student_id + student_name)
  │
  ▼ Gateway.SubmitWorkUseCase
  ├─ (1) await StoreClient.CreateSubmissionAsync(...)
  │      ▼ POST /submissions
  │      ▼ Store.CreateSubmissionUseCase
  │        ├─ валидация VO (FileName, StudentId)
  │        ├─ LocalFileStorage.SaveAsync → файл на диск + streaming SHA-256
  │        ├─ Artifact + Submission в одной транзакции
  │        └─ 201 { submissionId, artifactId }
  │
  ├─ (2) await AnalysisClient.AnalyzeAsync(submissionId, artifactId, ...)
  │      ▼ POST /analyses
  │      ▼ Analysis.AnalyzeSubmissionUseCase
  │        ├─ идемпотентность: GetBySubmissionAsync — если отчёт есть, вернуть его
  │        ├─ await StoreClient.FetchAsync(artifactId) → GET /artifacts/{id}/download
  │        ├─ Analyzer.AnalyzeAsync(stream, size, name) → 6 чеков
  │        ├─ BuildReport.Create(...) → IsSuccessful = нет критичных Failed
  │        └─ INSERT build_reports + build_report_checks
  │      ▲ 201 { reportId, isSuccessful, checks[] }
  │
  └─ (3) return 201 { submissionId, artifactId, reportId, isSuccessful, checks[] }
```

Пошагово:

1. Gateway принимает multipart, открывает `Stream` файла.
2. Gateway синхронно (`await`) вызывает Store `POST /submissions`.
3. Store валидирует метаданные через VO, пишет файл на диск с лимитом 100 MiB
   (проверяется по ходу записи), атомарно создаёт `Artifact + Submission`,
   возвращает `submissionId`/`artifactId`.
4. Gateway синхронно вызывает Analysis `POST /analyses`, передавая
   `submissionId`, `artifactId`, `assignmentId`, `studentId`, `studentName`.
5. Analysis идемпотентно проверяет, нет ли уже отчёта (по `submissionId`);
   если нет — синхронно скачивает артефакт из Store
   `GET /artifacts/{id}/download`, гоняет проверки, сохраняет отчёт,
   возвращает его.
6. Gateway склеивает Store-ответ и Analysis-ответ в один `SubmitWorkResult` и
   отдаёт клиенту 201 с полным результатом.

Синхронность: клиент получает ответ только после того, как все три
сервиса отработали.

### 3. Что происходит, если Store или Analysis недоступен

| Что упало | Когда | Что видит клиент | Что с данными |
|---|---|---|---|
| **Store** | `POST /api/submissions` | **502**, `title: "File Storing Service: service unavailable"` + `traceId` | Ничего не создано, файл не записан |
| **Store** | `GET /api/assignments/{id}/summary` | **502** | Сводки нет |
| **Store** | `GET /api/artifacts/{id}/download` | **502** | Потока нет |
| **Analysis** | `POST /api/submissions` | **201 Created** с `submissionId` (валиден) + `reportId: null`, `isSuccessful: null`, `analysisError: "..."` | **Сдача сохранена в Store**, отчёта нет. Клиент может запросить отчёт позже через `GET /api/submissions/{id}` |
| **Analysis** | `GET /api/assignments/{id}/summary` | **200 OK** с `analysisAvailable: false` + `analysisError`, сдачи видны, `isSuccessful: null` | Store-данные отдаются, отчётов нет |
| **Analysis** | `GET /api/reports/{id}` | **502** | Отчёта нет |

Ключевое архитектурное решение — partial success при падении Analysis в
submit-сценарии. Альтернатива — вернуть 502 на весь запрос — плохая:

- Store уже сохранил файл, retry клиента создаст дубль в Store;
- клиент не знает, что делать: «попробовать ещё раз» — создаст дубли,
  «не пробовать» — потеряет сдачу.

Partial success решает оба: клиент видит `submissionId` (может запросить отчёт
позже) и `analysisError` (понимает, почему отчёта нет). Store — критичная
зависимость → честный 502. Analysis — опциональная для сохранения сдачи → 201
с явным `analysisError`.

В коде:

- `SubmitWorkUseCase` ловит `DownstreamUnavailableException` только от
  Analysis.
- `GetAssignmentSummaryUseCase` параллельно (`Task.WhenAll`) опрашивает Store и
  Analysis; Store-ошибка пробрасывается, Analysis-ошибка →
  `AnalysisAvailable = false`.
- `ExceptionHandlingMiddleware` в Gateway: `DownstreamNotFoundException` → 404,
  `DownstreamUnavailableException` → 502, оба с указанием сервиса в `title`.

Проверка: `./scripts/e2e.sh`, шаги 8 (Analysis упал → 201 partial) и 9
(Store упал → 502).

### 4. Алгоритм «сборки» и почему такой

Выбрано: эвристика из 6 проверок (см. [полный раздел](#алгоритм-сборки)).
Реальная компиляция не выполняется.

**Почему эвристика, а не реальная сборка:**

1. **Прямое разрешение ТЗ.** «Не нужно реально компилировать произвольный код:
   достаточно эвристической проверки (структура проекта, входные точки,
   базовые правила).»
2. **Безопасность.** Компиляция произвольного кода студента = исполнение чужого
   кода на сервере. Требует Docker-песочницу с изоляцией, таймаутом, ограничением CPU.
3. **Скорость.** `dotnet build`/`npm install && npm test` — 30–90 секунд.
   Эвристика — 5–50 миллисекунд. Синхронный `POST /api/submissions` с реальной
   сборкой висел бы минуту.
4. **Предсказуемость.** Эвристика детерминирована: один файл → один вердикт.
   Реальная сборка зависит от версии SDK, сети, окружения.
5. **Достаточность для кейсов ТЗ.** «Архив из одного README» — проверка 4.
   «Не собирается без манифеста» — проверка 5. «Нет точки входа» — проверка 6.

Как расширять: новая проверка → enum `CheckCode` + `switch` в `Analyzer`
+ тест. `AnalyzerVersion` поднимается (`1.0` → `1.1`). Старые отчёты в БД
остаются валидными «на момент версии 1.0» — колонка `analyzer_version` в
`build_reports` это фиксирует. Реальная сборка — замена одного
`IFileAnalyzer` в DI на `DockerBuildAnalyzer`; остальной код не меняется.

### 5. Что сделал ИИ, что изменили вручную

Проект разработан с активным использованием **Claude (Anthropic)** в роли
архитектурного советника и генератора кода:

**ИИ (Claude):**

- Предложил структуру VO (`StudentId`, `FileName`, `Sha256Hash`), портов
  (`IArtifactFetcher`, `IArchiveReader`), паттерн маппинга исключений.
- Написал `Analyzer` (6 проверок), `LocalFileStorage` (streaming SHA-256
  + лимит), `ExceptionHandlingMiddleware` (ProblemDetails), `scripts/e2e.sh`, красивое оформление README.
- Помог разобраться с конкретными ошибками: `42P01` (миграции не попали в
  DLL), `23505` (дубликат → нужна `GetByCodeAsync` + нормализация), `Exited 139`
  (оказалось — `IFileAnalyzer` не зарегистрирован в DI), `Cannot convert lambda to string` (`HasIndex("report_id", "code")` — искал CLR-свойство `code`).

**Вручную / с участием пользователя:**

- **Ослабление `AssignmentCode` regex** — исходный `^[A-Za-z]{1,8}[-_]?[0-9]{1,4}  
  ломал `HW-1733567890` в e2e. Заменил на `^[A-Za-z][A-Za-z0-9_-]{0,31}.
- **Фикс пустого файла при скачивании** — `using var response` в
  `StoreHttpClient.DownloadArtifactAsync` dispose'ил поток до того, как MVC
  успевал прочитать. Исправлено убиранием
  `HttpCompletionOption.ResponseHeadersRead` (буферизация для MVP).
- **Фикс `scripts/e2e.sh`** — `diff && echo "OK"` не останавливал скрипт при
  провале `diff` (особенность `set -e` и `&&`). Заменил на
  `if ! diff; then exit 1; fi`.
- **Правка `BuildReportConfiguration`** — `HasIndex("report_id", "code")` искал
  CLR-свойство `code`, а его нет (есть `Code`); EF создавал shadow-свойство не
  того типа. Убрал, переделал `OwnsMany` + `CheckResult` из `record` в класс
  с `private CheckResult() { }`.
- **Отладка DI-валидации** — `Exited 139` + `[createdump] signal 6` оказались
  `AggregateException: IFileAnalyzer not registered`. Добавил
  `AddSingleton<IFileAnalyzer, Analyzer>()` в `UseCases.DependencyInjection`.
- **Все архитектурные решения** (sync vs async, database-per-service, partial
  success, эвристика вместо компиляции, критические проверки 1–4) — приняты самостоятельно.
- **Финальная интеграция и запуск** — сборка образов, поднятие контейнеров,
  отладка по логам, прогон e2e до `ALL OK`.


**Оценка вклада:** ~60% кода — сгенерировано ИИ по запросу.

---

## Архитектура

```
                        ┌──────────────────────────────┐
                        │  Клиент (Postman, .http, SPA)│
                        └──────────────┬───────────────┘
                                       │ HTTP :8080
                                       ▼
                        ┌──────────────────────────────┐
                        │          API Gateway         │  ← единственный публичный
                        │  оркестрация + склейка       │
                        └───────┬──────────────┬───────┘
                                │ HTTP (sync)  │ HTTP (sync)
                                ▼              ▼
              ┌──────────────────────┐  ┌──────────────────────┐
              │ File Storing Service │  │ File Analysis Service│
              │  файлы + сдачи       │  │  build-отчёты        │
              └──────────┬───────────┘  └──────────┬───────────┘
                         │ HTTP (sync)             │
                         │◄────────────────────────┘
                         │ (Analysis тянет артефакт)
                         ▼
              ┌──────────────────────┐  ┌──────────────────────┐
              │      store-db        │  │     analysis-db      │
              │     PostgreSQL 16    │  │     PostgreSQL 16    │
              └──────────────────────┘  └──────────────────────┘
```

**Ключевые принципы:**

- **Database per service** — у Store и Analysis свои PostgreSQL, без FK между
  базами. Store знает `assignment/artifact/submission`, Analysis —
  `build_report` и ссылается на `submission_id`/`artifact_id` как на внешние
  идентификаторы.
- **Gateway — единственный публичный сервис.** Store и Analysis находятся только
  в docker-сети, `ports:` не публикуют.
- **Синхронное взаимодействие** — request/response, без очередей.
- **Слои внутри каждого сервиса** — `Entity / UseCases / Infrastructure / Web`,
  зависимости направлены внутрь.

### Слои внутри сервиса

```
Web → UseCases → Entity
      ↑
Infrastructure ─┘
```

- **`Entity`** — сущности, VO, доменные исключения, порты. Не зависит ни от
  чего.
- **`UseCases`** — оркестрация. Зависит от `Entity` и своих DTO. Не знает про
  EF Core, ASP.NET Core (кроме `IServiceCollection` в `DependencyInjection.cs`).
- **`Infrastructure`** — реализации портов: EF Core, HTTP, файловая система.
- **`Web`** — ASP.NET Core, контроллеры, middleware, `Program.cs`. Единственный
  проект с `Microsoft.NET.Sdk.Web`.

---

## Алгоритм «сборки»

Реальная компиляция не выполняется — эвристика «похоже ли это на собираемый
проект». Реализация —
`FileAnalysisService.UseCases.Analysis.Analyzer`, версия `1.0`.

### 6 проверок

| # | Чек | Passed | Failed | Warning / Skipped | Критичный? |
|---|---|---|---|---|---|
| 1 | `FileNotEmpty` | size > 0 | size = 0 | — | да |
| 2 | `FileSizeUnderLimit` | size ≤ 100 MiB | size > 100 MiB | — | да |
| 3 | `IsZipArchive` | открывается как ZIP | — | не ZIP → Skipped | да |
| 4 | `ArchiveHasNonReadmeFiles` | есть содержательные файлы | только README/.gitignore | не ZIP → Skipped | да |
| 5 | `HasBuildManifest` | найден `package.json` / `*.csproj` / … | — | не найден → Warning | нет |
| 6 | `HasEntryPoint` | найден `Program.cs` / `main.*` / … | — | не найден → Warning | нет |

**Вердикт `IsSuccessful = true`** только если ни одна критичная проверка не
провалилась. Warnings/Skips на вердикт не влияют (проект может собираться без
`package.json` и без явной точки входа — библиотека, скрипт).

### Что считается «содержательным» файлом (чек 4)

README, LICENSE, CHANGELOG, `.gitignore`, `.gitattributes`, `.gitkeep` — не
считаются содержательными. Архив из одного `README.md` → Failed на чеке 4,
вердикт красный. Прямой кейс ТЗ.

### Манифесты сборки (чек 5)

Точное имя: `package.json`, `Cargo.toml`, `go.mod`, `pom.xml`, `build.gradle`,
`build.gradle.kts`, `Makefile`, `CMakeLists.txt`, `pyproject.toml`, `setup.py`,
`requirements.txt`, `composer.json`, `Gemfile`, `mix.exs`.

По расширению: `*.csproj`, `*.fsproj`, `*.sln`, `*.vbproj`.

### Точки входа (чек 6)

`Program.cs`, `Main.cs`, `main.c`, `main.cpp`, `main.cc`, `main.java`,
`main.go`, `main.rs`, `main.py`, `index.js`, `index.ts`, `index.tsx`,
`app.py`, `app.js`, `app.ts` — в любом каталоге архива.

### Примеры

**Одиночный `sample.py`:**
```
FileNotEmpty              Passed   (18 байт)
FileSizeUnderLimit        Passed
IsZipArchive              Skipped  (не ZIP)
ArchiveHasNonReadmeFiles  Skipped
HasBuildManifest          Warning  (нет манифеста)
HasEntryPoint             Warning  (файл не main.py)
→ IsSuccessful = true
```

**Архив из одного README:**
```
FileNotEmpty              Passed
FileSizeUnderLimit        Passed
IsZipArchive              Passed
ArchiveHasNonReadmeFiles  Failed   ← критично
HasBuildManifest          Warning
HasEntryPoint             Warning
→ IsSuccessful = false
```

---

## Синхронное взаимодействие

**Архитектурно система синхронная:** Gateway вызывает Store, дожидается
ответа, затем вызывает Analysis, дожидается отчёта, и только затем отвечает
клиенту.

### Почему в коде `async/await`

`async/await` — примитивы неблокирующего I/O в .NET, а не асинхронная
архитектура. `await _http.PostAsync(...)` ждёт ответа сети, но не блокирует
поток ASP.NET Core — тот обслуживает другие запросы, пока наш ждёт.

| Уровень | Что | У нас |
|---|---|---|
| Архитектура межсервисного взаимодействия | request/response vs events | sync |
| Язык/рантайм | `async/await`, `Task<T>` | `async` (не блокируем потоки) |

---

## API

Полная спецификация — `GET /openapi/v1.json` на Gateway. Ниже — основные
эндпоинты.

### `POST /api/submissions` — сдать работу

**Тело:** `multipart/form-data`: `file`, `assignment_id` (UUID), `student_id`,
`student_name`.

**Ответ `201 Created`:**

```json
{
  "submissionId": "8f7093de-...",
  "artifactId": "27a500a2-...",
  "reportId": "77642841-...",
  "isSuccessful": true,
  "checks": [
    {
      "code": "FileNotEmpty",
      "outcome": "Passed",
      "message": "Файл не пустой (18 байт)",
      "detail": null
    }
  ],
  "analysisError": null
}
```

Если Analysis недоступен, но Store сохранил — 201 с
`"reportId": null, "isSuccessful": null, "analysisError": "..."`. Сдача
сохранена, отчёта нет.

### `GET /api/submissions/{id}` — детали сдачи

```json
{
  "submissionId": "...",
  "assignmentId": "...",
  "studentId": "b22-501-01",
  "studentName": "Иванов Иван",
  "submittedAtUtc": "...",
  "originalFileName": "hw.zip",
  "sizeBytes": 1024,
  "reportId": "...",
  "isSuccessful": true,
  "checks": [...]
}
```

### `GET /api/assignments/{id}/summary` — сводка для преподавателя

```json
{
  "assignmentId": "...",
  "submissions": [
    {"submissionId": "...", "studentName": "Иванов", "isSuccessful": true, "checks": [...]},
    {"submissionId": "...", "studentName": "Петров", "isSuccessful": false, "checks": [...]}
  ],
  "analysisAvailable": true,
  "analysisError": null,
  "totalCount": 2,
  "passedCount": 1,
  "failedCount": 1
}
```

Если Analysis упал — 200 с `"analysisAvailable": false` + `analysisError`,
сдачи видны, `isSuccessful: null`. Partial data полезнее полного 502.

### `GET /api/artifacts/{id}/download` — скачать артефакт

Поток с `Content-Disposition: attachment; filename=<оригинальное имя>`.

### `POST /api/assignments` — создать задание

`{ "code": "HW-1", "title": "ДЗ-1" }` → `201 { id, code, title, createdAtUtc }`.

### `GET /api/reports/{id}` — отчёт по id

```json
{
  "id": "...",
  "submissionId": "...",
  "isSuccessful": true,
  "checks": [...],
  "analyzerVersion": "1.0",
  "duration": "00:00:00.0051234",
  "createdAtUtc": "..."
}
```

---

## Документация API

### 1. Swagger UI


Открыть: `http://localhost:8080/swagger`.


### 2. Машинная спецификация

`GET /openapi/v1.json` (OpenAPI 3.1).

---

## Обработка ошибок

Все ошибки — `application/problem+json` (RFC 7807). Клиент всегда видит
`title`/`detail`/`traceId`, а не пустое тело.

| Сценарий | HTTP | `title` |
|---|---|---|
| Успешная сдача | 201 | — |
| Невалидные входные данные | 400 | `Invalid request` / `Malformed request` |
| Дубликат `assignment.code` | 400 | `Invalid request` |
| Сдача/задание/отчёт не найдены | 404 | `<Service>: resource not found` |
| Файл > 100 MiB | 413 | `File too large` |
| **Store недоступен** | **502** | `File Storing Service: service unavailable` |
| **Analysis недоступен (submit)** | **201** | (partial success с `analysisError`) |
| **Analysis недоступен (summary)** | **200** | (partial с `analysisAvailable: false`) |
| Внутренняя ошибка | 500 | `Internal server error` + `traceId` |

Пример 502:

```json
{
  "type": "https://httpstatuses.io/502",
  "title": "File Storing Service: service unavailable",
  "status": 502,
  "detail": "File Storing Service is unavailable: network error: ...",
  "instance": "/api/submissions",
  "traceId": "00-c214aab7...-..."
}
```

`traceId` совпадает с логом сервиса: `docker compose logs gateway | grep c214aab7`.

---

## Тестирование

### E2E

```bash
./scripts/e2e.sh
```

9 шагов:

1. Все 5 контейнеров `Up (healthy)`.
2. OpenAPI отдаёт 6 эндпоинтов Gateway.
3. `POST /api/assignments` → 201.
4. `POST /api/submissions` → 201 + отчёт (Store → Analysis → склейка).
5. Скачивание артефакта байт-в-байт (`diff`).
6. `GET /api/submissions/{id}` — детали.
7. `GET /api/assignments/{id}/summary` — счётчики.
8. Остановка Analysis → `POST /api/submissions` → 201 с `analysisError`
   (partial success).
9. Остановка Store → `POST /api/submissions` → 502 с внятным `title`.

### Health-эндпоинты

```bash
curl -s http://localhost:8080/health
docker compose exec gateway sh -c \
  'bash -c "</dev/tcp/file-storing-service/8080" && echo "store OK"'
```

---

## Структура репозитория

```
.
├── docker-compose.yml
├── README.md
├── scripts/
│   └── e2e.sh
│
├── FileStoringService/
│   ├── FileStoringService.Entity/          # Assignment, Artifact, Submission, VO, порты
│   ├── FileStoringService.UseCases/        # CreateSubmission, GetSummary, ...
│   ├── FileStoringService.Infrastructure/  # EF Core, LocalFileStorage
│   └── FileStoringService.Web/             # контроллеры, middleware, Program.cs, Dockerfile
│
├── FileAnalysisService/
│   ├── FileAnalysisService.Entity/         # BuildReport, CheckResult, порты
│   ├── FileAnalysisService.UseCases/       # Analyzer, AnalyzeSubmissionUseCase
│   ├── FileAnalysisService.Infrastructure/ # EF Core, ZipArchiveReader, StoreHttpClient
│   └── FileAnalysisService.Web/
│
├── Gateway/
│   ├── Gateway.Entity/                     # SubmissionSummary, IStoreClient, IAnalysisClient
│   ├── Gateway.UseCases/                   # SubmitWorkUseCase, GetAssignmentSummaryUseCase
│   ├── Gateway.Infrastructure/             # StoreHttpClient, AnalysisHttpClient
│   └── Gateway.Web/                        # контроллеры, middleware, Dockerfile
```

### Технологический стек

| Слой | Технология |
|---|---|
| Runtime | **.NET 10** (LTS) |
| Web | **ASP.NET Core Web API**, `Microsoft.NET.Sdk.Web` |
| OpenAPI | встроенный **`Microsoft.AspNetCore.OpenApi`** |
| UI | `Swashbuckle.AspNetCore.SwaggerUI` |
| ORM | **EF Core 10** + **Npgsql.EntityFrameworkCore.PostgreSQL 10** |
| БД | **PostgreSQL 16** (по одной на сервис) |
| Миграции | **EF Core migrations**, `Database.MigrateAsync()` на старте |
| Межсервисное HTTP | **`IHttpClientFactory`** + `HttpClient` |
| Ошибки | **`application/problem+json`** (RFC 7807) |
| Контейнеризация | **Docker** multi-stage + **docker compose** |
| E2E | bash-скрипт `scripts/e2e.sh` |

---

## Известные ограничения

Осознанные упрощения для MVP:

| Что | Почему так | Что было бы в проде |
|---|---|---|
| **Нет авторизации** | ТЗ не требует | JWT / OIDC в Gateway, `[Authorize]` на контроллерах |
| **`StudentName` — `string`, не VO** | Одна валидация (`trim`, длина) — `string` проще | VO с валидацией |
| **Эвристика, не компиляция** | ТЗ: «достаточно эвристической проверки» | Docker-песочница с `dotnet build` / `npm test` |
| **Анализ скачивает файл в память** | Лимит 100 MiB, MVP | Временный файл / streaming |
| **`GetSubmissionDetails` фильтрует отчёты по `submissionId` на клиенте** | Analysis не имеет `/reports/by-submission/{id}` | Добавить эндпоинт в Analysis |
| **`StoreHttpClient.DownloadArtifactAsync` буферизует ответ** | Быстрый фикс бага с disposed stream для MVP | `HttpCompletionOption.ResponseHeadersRead` + `RegisterForDisposeAsync` |
| **Нет rate limiting** | MVP | `AspNetCore.RateLimiting` на Gateway |
| **Нет метрик/трейсинга** | MVP | OpenTelemetry → Jaeger / Prometheus |
| **Нет retry/circuit breaker** | Синхронная модель, клиент повторяет вручную | Polly на HTTP-клиентах |
| **Нет `Idempotency-Key` на `POST /api/submissions`** | Store отбивает дубль по `submission_id` в Analysis (идемпотентность) | `Idempotency-Key` заголовок в Gateway + Store |

---
