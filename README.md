# demo-api — учебный сервис задач на ASP.NET (Docker, PostgreSQL)

Учебный backend на ASP.NET (.NET 10): проекты и задачи с REST API, PostgreSQL, Docker и Docker Compose.

## Основные эндпоинты

| Метод и адрес | Что делает |
|---|---|
| `GET /api/projects` | список проектов |
| `POST /api/projects` | создать проект `{ "name": "..." }` |
| `GET /api/projects/{id}` | проект по id |
| `GET /api/projects/{id}/stats` | статистика задач проекта: по статусам и просроченные |
| `GET /api/tasks?projectId=1&status=Todo` | задачи с фильтром |
| `POST /api/tasks` | создать задачу `{ "projectId": 1, "title": "..." }` |
| `PATCH /api/tasks/{id}/status` | сменить статус: Todo → InProgress → Done |
| `GET /health/live`, `GET /health/ready` | проверки живости и готовности |

Полное описание — Swagger: `http://localhost:8080/swagger` (только в окружении Development).

## Как запустить

Нужен Docker Desktop.

```powershell
Copy-Item <путь к kit>\.env.example .env   # пароль БД; .env не коммитится
docker compose up -d --build --wait
docker compose ps                          # api и db — (healthy)
```

Сервис: `http://localhost:8080`, adminer: `http://localhost:8083` (сервер `db`, пользователь и БД `demo`).

Проверить, что сервис отвечает:

```powershell
curl.exe http://localhost:8080/health/ready          # Healthy
curl.exe http://localhost:8080/api/projects          # список проектов (JSON)
curl.exe -X POST http://localhost:8080/api/projects -H "Content-Type: application/json" -d '{\"name\":\"Мой проект\"}'
```

Остановить: `docker compose down`. Удалить вместе с данными: `docker compose down -v`.

## Как разрабатывать

БД в контейнере, код в Visual Studio 2026:

```powershell
docker compose up -d --wait db
```

Откройте `DemoApi.slnx` и нажмите F5 (профиль `http`). Хранилище и строка подключения — в `src/DemoApi/appsettings.Development.json` (`"Storage": "Postgres"`).

## Как запустить тесты

Тесты работают с PostgreSQL, поэтому сначала поднимите БД:

```powershell
docker compose up -d --wait db
dotnet test DemoApi.slnx
```

Или в Visual Studio: Test → Test Explorer → Run All. Ожидается, что все тесты зелёные.
