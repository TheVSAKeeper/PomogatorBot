# Инструкция по развертыванию: Docker Hub

## Шаг 1: Сборка и отправка (Локальная машина)

```bash
docker login

docker build -t thevsakeeper/pomogatorbotweb:latest -f PomogatorBot.Web/Dockerfile .

docker push thevsakeeper/pomogatorbotweb:latest
```

## Шаг 2: Настройка на сервере

1. **Директория**:
   ```bash
   mkdir -p pomogatorbot/logs
   cd pomogatorbot
   ```

2. **`.env`** файл с секретами:
   ```bash
   nano .env
   ```

3. **Содержимое `.env`**:
   ```env
   POSTGRES_PASSWORD=ВАШ_СИЛЬНЫЙ_ПАРОЛЬ
   BOT_TOKEN=ВАШ_ТОКЕН_БОТА
   ADMIN_USERNAME=bob217
   ```

4. **`compose.yaml`**:
   ```bash
   nano compose.yaml
   ```

5. **Содержимое**:
   ```yaml
   services:
     pomogatorbot:
       image: thevsakeeper/pomogatorbotweb:latest
       depends_on:
         - pomogator-db
       environment:
         - ConnectionStrings__DefaultConnection=Host=pomogator-db;Database=pomogator;Username=postgres;Password=${POSTGRES_PASSWORD}
         - BotConfiguration__Token=${BOT_TOKEN}
         - Admin__Username=${ADMIN_USERNAME}
       volumes:
         - ./logs:/app/logs
       restart: always

     pomogator-db:
       image: postgres:16-alpine
       environment:
         - POSTGRES_DB=pomogator
         - POSTGRES_USER=postgres
         - POSTGRES_PASSWORD=${POSTGRES_PASSWORD}
       volumes:
         - pomogator-pgdata:/var/lib/postgresql/data
       restart: always

   volumes:
     pomogator-pgdata:
   ```

## Шаг 3: Запуск

```bash
sudo docker compose up -d
```

## Шаг 4: Восстановление бэкапа базы данных (если есть)

```bash
# Скопировать SQL-бэкап на сервер
scp backup.sql root@45.43.90.234:/root/pomogatorbot/

# Восстановить
sudo docker compose exec -T pomogator-db psql -U postgres -d pomogator < backup.sql
```

## Обслуживание

### Обновление бота

```bash
sudo docker compose pull

sudo docker compose up -d
```

### Dev-окружение (Локальная разработка)

Для запуска в режиме разработки:

```bash
docker compose -f docker-compose.dev.yml up --build
```

*Этот режим поднимает отдельную БД на порту 5433 и веб на порту 8080.*

### Просмотр логов

```bash
sudo docker compose logs -f
```

### Бэкап базы данных

```bash
sudo docker compose exec pomogator-db pg_dump -U postgres pomogator > backup_$(date +%Y%m%d).sql
```
