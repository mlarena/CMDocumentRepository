# CMDocumentRepository — установка на сервер (Debian 12)

## Состав дистрибутива

```
app.zip                опубликованное приложение (бинарники + wwwroot + appsettings.json)
deploy/
├── 01-install-app.sh                  первичная установка
├── 20-update-app.sh                   обновление существующей установки
├── deploy.conf.example                шаблон конфигурации
├── deploy.conf                        рабочая конфигурация (может отсутствовать)
├── cm-document-repository-explorer.service   systemd-юнит
└── INSTALL.md                         этот файл
```

## Первичная установка

1. Распаковать архив на сервере:

   ```bash
   unzip cm-document-repository.zip -d cm-document-repository
   cd cm-document-repository
   ```

2. Подготовить конфигурацию (если `deploy.conf` не входит в дистрибутив):

   ```bash
   cp deploy/deploy.conf.example deploy/deploy.conf
   nano deploy/deploy.conf
   ```

   Основные параметры: `APP_DIR` (каталог установки), `APP_PORT` (внутренний порт),
   `DB_*` (подключение к PostgreSQL), `ENABLE_NGINX` (настраивать ли reverse proxy).

3. Запустить установку от root:

   ```bash
   sudo bash deploy/01-install-app.sh
   ```

Скрипт установит libicu, при необходимости — PostgreSQL (создаст роль и базу),
распакует приложение в `APP_DIR`, пропишет строку подключения в
`appsettings.json`, установит systemd-сервис (включён в автозапуск) и,
если включено, настроит reverse proxy в уже установленном nginx.

Порт nginx задаётся переменной `NGINX_PORT` в `deploy.conf` — можно использовать
любой кастомный порт (8080, 8443 и т.д.), он должен отличаться от внутреннего
`APP_PORT`. Nginx должен быть уже установлен на сервере: скрипт не устанавливает
его и не удаляет существующие сайты (включая `sites-enabled/default`), а только
добавляет сайт `${APP_NAME}`. Если проверка `nginx -t` не проходит, сайт
удаляется и nginx не перезагружается. Порт открывается в ufw (если файрвол
активен).

Схема БД создаётся автоматически при первом старте (EF Core-миграции).

## Обновление

```bash
sudo bash deploy/20-update-app.sh
```

Скрипт остановит сервис, создаст резервную копию конфигурации и загруженных
файлов в `/var/backups/cm-document-repository/<дата>/`, распакует новую версию,
восстановит конфигурацию и загруженные файлы, перезапустит сервис и проверит
работоспособность. Миграции БД применяются автоматически.

## Удаление

```bash
sudo bash deploy/30-uninstall-app.sh                 # база и файлы сохраняются
sudo bash deploy/30-uninstall-app.sh --purge-uploads # удалить и загруженные файлы
sudo bash deploy/30-uninstall-app.sh --purge-db      # удалить базу и роль PostgreSQL
sudo bash deploy/30-uninstall-app.sh --yes           # без подтверждения
```

Скрипт остановит и удалит systemd-сервис, уберёт сайт nginx (если настраивался)
и удалит каталог приложения. Загруженные документы по умолчанию сохраняются
в `/var/backups/cm-document-repository-uploads/` для возможной переустановки.

## Полезные команды

```bash
systemctl status cm-document-repository-explorer   # статус
journalctl -u cm-document-repository-explorer -f   # логи в реальном времени
systemctl restart cm-document-repository-explorer  # перезапуск
```

## Вход после установки

| Поле | Значение |
|------|----------|
| URL | http://<сервер> (порт `NGINX_PORT` из deploy.conf при включённом nginx) |
| Логин | su |
| Пароль | 1234567890 (сменить после первого входа) |
