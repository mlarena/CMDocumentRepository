-- ============================================================================
-- Document Storage / Access Control schema (PostgreSQL 14+)
-- ============================================================================
-- Принципы:
--   * UUID v4 для публичных сущностей (id), BIGINT/SERIAL для справочников.
--   * Soft delete (deleted_at) вместо физического удаления для users/documents/folders.
--   * Оптимистичные блокировки (row_version) для конкурентного редактирования.
--   * Аудит: created_at/updated_at/created_by/updated_by на изменяемых сущностях.
--   * ACL — отдельные таблицы на документы и папки; наследование через флаг
--     inherit_permissions и рекурсивный обход parent_id.
--   * Все FK-колонки проиндексированы (PostgreSQL не создаёт индексы на FK).
--   * Partial-индексы там, где 99% запросов идут по «живым» строкам.
--   * В схеме НЕТ триггеров, хранимых функций и правил на уровне БД. Вся
--     бизнес-логика (включая неизменяемость версий и инкремент row_version)
--     живёт в BLL. Схема — только таблицы, колонки, ограничения и индексы.
-- ============================================================================

-- gen_random_uuid() встроен в сервер начиная с PostgreSQL 13, расширение
-- pgcrypto для этого не нужен. Целевая версия — 14+, зависимостей нет.


-- ============================================================================
-- 1. users
-- ============================================================================
CREATE TABLE users (
    id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    username        TEXT        NOT NULL,
    email           TEXT        NOT NULL,
    full_name       TEXT,
    password_hash   TEXT        NOT NULL,                   -- PBKDF2/argon2, никогда не пустой
    is_active       BOOLEAN     NOT NULL DEFAULT true,
    last_login_at   TIMESTAMPTZ,
    row_version     INTEGER     NOT NULL DEFAULT 1,   -- optimistic locking
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    deleted_at      TIMESTAMPTZ                       -- soft delete
);

-- Уникальны без учёта регистра и только среди живых: после soft delete имя
-- и почта освобождаются. Отдельного индекса «активные пользователи» нет —
-- он шёл бы по id, который уже покрыт первичным ключом.
CREATE UNIQUE INDEX ux_users_username_alive ON users (lower(username)) WHERE deleted_at IS NULL;
CREATE UNIQUE INDEX ux_users_email_alive    ON users (lower(email))    WHERE deleted_at IS NULL;

COMMENT ON TABLE  users IS 'Учётные записи. Удаление мягкое: строку помечают в deleted_at, физически вычищает только фоновый GC.';
COMMENT ON COLUMN users.username IS 'Логин для входа. Уникален среди живых записей без учёта регистра (ux_users_username_alive); после soft delete имя освобождается.';
COMMENT ON COLUMN users.password_hash IS 'Хэш пароля (PBKDF2/argon2). Аутентификация только по локальному логину/паролю.';
COMMENT ON COLUMN users.row_version   IS 'Optimistic concurrency: UPDATE ... WHERE row_version = :expected.';
COMMENT ON COLUMN users.deleted_at    IS 'Момент soft delete. NULL = активная запись.';

-- ============================================================================
-- 2. roles / user_roles
-- ============================================================================
CREATE TABLE roles (
    id              SMALLSERIAL PRIMARY KEY,
    name            TEXT        NOT NULL UNIQUE,
    description     TEXT,
    is_system       BOOLEAN     NOT NULL DEFAULT false,   -- встроенные роли, нельзя удалять
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE user_roles (
    user_id         UUID        NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role_id         SMALLINT    NOT NULL REFERENCES roles(id) ON DELETE CASCADE,
    granted_by      UUID        REFERENCES users(id) ON DELETE SET NULL,
    granted_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    expires_at      TIMESTAMPTZ,                          -- временные роли
    PRIMARY KEY (user_id, role_id)
);

CREATE INDEX ix_user_roles_role_id ON user_roles (role_id);   -- «кто в роли X»
CREATE INDEX ix_user_roles_expires ON user_roles (expires_at) WHERE expires_at IS NOT NULL;

COMMENT ON TABLE  roles            IS 'Справочник ролей. is_system=true защищает встроенные роли от удаления.';
COMMENT ON TABLE  user_roles       IS 'Членство пользователя в роли. expires_at позволяет выдавать роль на срок.';
COMMENT ON COLUMN user_roles.granted_by IS 'Кто выдал роль (аудит).';

-- ----------------------------------------------------------------------------
-- Предопределённые роли. name — машиночитаемый код (меняется только миграцией),
-- description — имя для UI. Ролей ровно три, все is_system = true.
--   administrator — администрирование: пользователи, роли, весь доступ;
--   editor        — работа с содержимым: создавать, править, удалять своё;
--   viewer        — только чтение выданных документов.
-- id НЕ задаём: он из SMALLSERIAL, первая вставка сама даст 1, 2, 3, и
-- последовательность остаётся корректной. Ссылаться на эти роли в коде
-- принято по name, а не по id — id не является контрактным значением.
-- ON CONFLICT (name) опирается на уникальное ограничение roles_name_key,
-- которое создаётся автоматически вместе с колонкой — миграция идемпотентна.
-- ----------------------------------------------------------------------------
INSERT INTO roles (name, description, is_system) VALUES
    ('administrator', 'Администратор',  true),
    ('editor',        'Редактор',       true),
    ('viewer',        'Только чтение',  true)
ON CONFLICT (name) DO NOTHING;

-- ============================================================================
-- 3. access_subjects — полиморфный principal для ACL
-- ============================================================================
CREATE TABLE access_subjects (
    id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    subject_type    TEXT        NOT NULL CHECK (subject_type IN ('user', 'role')),
    user_id         UUID        REFERENCES users(id) ON DELETE CASCADE,
    role_id         SMALLINT    REFERENCES roles(id) ON DELETE CASCADE,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT ck_access_subject_exactly_one CHECK (
        (subject_type = 'user' AND user_id IS NOT NULL AND role_id IS NULL) OR
        (subject_type = 'role' AND role_id IS NOT NULL AND user_id IS NULL)
    )
);

-- Один субъект на пользователя и один на роль — без дублей
CREATE UNIQUE INDEX ux_access_subjects_user ON access_subjects (user_id) WHERE user_id IS NOT NULL;
CREATE UNIQUE INDEX ux_access_subjects_role ON access_subjects (role_id) WHERE role_id IS NOT NULL;

-- ----------------------------------------------------------------------------
-- Субъекты доступа для предопределённых ролей. Без этой строки роль нельзя
-- поставить в ACL: document_acl/folder_acl ссылаются только на subject_id.
-- id субъекта не фиксируем (генерит default), привязка идёт по role_id
-- через ux_access_subjects_role.
-- Пользовательские субъекты создаёт приложение при заведении учётной записи.
-- ----------------------------------------------------------------------------
INSERT INTO access_subjects (subject_type, role_id)
SELECT 'role', r.id FROM roles r
WHERE r.name IN ('administrator', 'editor', 'viewer')
ON CONFLICT (role_id) WHERE role_id IS NOT NULL DO NOTHING;

COMMENT ON TABLE  access_subjects            IS 'Principal для ACL: обёртка над users/roles, чтобы ACL ссылался на одну колонку subject_id.';
COMMENT ON COLUMN access_subjects.subject_type IS 'Дискриминатор: user | role.';

-- ============================================================================
-- 4. folders
-- ============================================================================
CREATE TABLE folders (
    id                  UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    parent_id           UUID        REFERENCES folders(id) ON DELETE RESTRICT,
    owner_id            UUID        NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    name                TEXT        NOT NULL,
    metadata            JSONB       NOT NULL DEFAULT '{}'::jsonb,   -- произвольные метаданные
    inherit_permissions BOOLEAN     NOT NULL DEFAULT true,
    row_version         INTEGER     NOT NULL DEFAULT 1,
    created_by          UUID        REFERENCES users(id) ON DELETE SET NULL,
    updated_by          UUID        REFERENCES users(id) ON DELETE SET NULL,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    deleted_at          TIMESTAMPTZ,
    CONSTRAINT ck_folders_no_self_parent CHECK (parent_id IS NULL OR parent_id <> id)
);

-- Навигация по дереву
CREATE INDEX ix_folders_parent        ON folders (parent_id) WHERE deleted_at IS NULL;
CREATE INDEX ix_folders_owner         ON folders (owner_id);
-- Поиск по произвольным метаданным: WHERE metadata @> '{"project":"Nord"}'
CREATE INDEX ix_folders_metadata      ON folders USING GIN (metadata) WHERE deleted_at IS NULL;
-- Имя папки уникально среди «живых» соседей (в одной родительской папке)
CREATE UNIQUE INDEX ux_folders_sibling_name
    ON folders (COALESCE(parent_id, '00000000-0000-0000-0000-000000000000'::uuid), lower(name))
    WHERE deleted_at IS NULL;

COMMENT ON TABLE  folders                     IS 'Иерархия папок. Удаление папки запрещено (RESTRICT), пока в ней есть содержимое — контент переносится/удаляется явно.';
COMMENT ON COLUMN folders.metadata            IS 'Произвольные метаданные в JSONB, например проект или теги. Схема ключей не фиксируется — это зона ответственности приложения. Ищите через оператор @> (попадает в GIN-индекс), а не через ->> (по нему индекс не работает).';
COMMENT ON COLUMN folders.inherit_permissions IS 'false = «сломали» наследование: ACL этой папки действует, но ACL её родителей — уже нет.';
COMMENT ON COLUMN folders.deleted_at          IS 'Soft delete; физически удаляет только фоновый GC.';

-- ============================================================================
-- 5. document_types — справочник типов документа
-- ============================================================================
-- Классификация «что это за документ»: договор, приказ, акт.
-- code — стабильный машиночитаемый код (меняется только миграцией),
-- name — то, что видит пользователь. Ссылаться в коде на code, не на id.
-- ============================================================================
CREATE TABLE document_types (
    id              SMALLSERIAL PRIMARY KEY,
    code            TEXT        NOT NULL UNIQUE,
    name            TEXT        NOT NULL,
    description     TEXT,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now()
);

COMMENT ON TABLE  document_types       IS 'Справочник типов документа. Наполняется миграцией, документы ссылаются на него через documents.type_id.';
COMMENT ON COLUMN document_types.code  IS 'Стабильный код: contract, order, act… Меняется только вместе с миграцией.';
COMMENT ON COLUMN document_types.name  IS 'Отображаемое имя для UI: «Договоры», «Приказы».';

INSERT INTO document_types (code, name, description) VALUES
    ('contract',                 'Договоры',          'Договоры и соглашения с контрагентами'),
    ('order',                    'Приказы',           'Приказы и распоряжения'),
    ('act',                      'Акты',              'Акты выполненных работ, приёма-передачи'),
    ('invoice',                  'Счета',             'Счета на оплату'),
    ('waybill',                  'Накладные',         'Товарные и транспортные накладные'),
    ('technical_documentation',  'Тех. документация', 'Чертежи, схемы, паспорта изделий'),
    ('protocol',                 'Протоколы',         'Протоколы совещаний и заседаний'),
    ('report',                   'Отчеты',            'Отчёты и аналитические справки')
ON CONFLICT (code) DO NOTHING;

-- ============================================================================
-- 5.1. document_categories — справочник категорий документа
-- ============================================================================
-- Второе, независимое измерение классификации: к какой области относится
-- документ (финансы, юристы, кадры). Тип и категория не связаны между собой —
-- «Договор» может быть и юридическим, и финансовым.
-- ============================================================================
CREATE TABLE document_categories (
    id              SMALLSERIAL PRIMARY KEY,
    code            TEXT        NOT NULL UNIQUE,
    name            TEXT        NOT NULL,
    description     TEXT,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now()
);

COMMENT ON TABLE  document_categories       IS 'Справочник категорий документа. Независимое измерение от document_types.';
COMMENT ON COLUMN document_categories.code  IS 'Стабильный код: financial, legal, hr…';
COMMENT ON COLUMN document_categories.name  IS 'Отображаемое имя для UI: «Финансовые», «Юридические».';

INSERT INTO document_categories (code, name, description) VALUES
    ('financial',      'Финансовые',      'Счета, платежи, бюджеты'),
    ('legal',          'Юридические',     'Договоры, доверенности, судебные документы'),
    ('hr',             'Кадровые',        'Приказы по персоналу, трудовые договоры'),
    ('technical',      'Технические',     'Проектная и эксплуатационная документация'),
    ('administrative', 'Административные', 'Организационные и распорядительные документы'),
    ('marketing',      'Маркетинговые',   'Материалы кампаний, исследования рынка')
ON CONFLICT (code) DO NOTHING;

-- ============================================================================
-- 6. documents
-- ============================================================================
-- Версионность: содержимое и его метаданные (storage_key / checksum / size /
-- mime) живут в document_versions — по одной строке на версию, и строка
-- версии после записи не меняется (это держит BLL, не база).
-- Колонки documents.storage_key / checksum_sha256 / size_bytes / mime_type —
-- денормализованное ЗЕРКАЛО текущей версии (для списков и скачивания без join).
-- Указатель на версию — documents.version: строка истории находится по
-- уникальному ключу (document_id, version). Отдельного current_version_id
-- нет: два указателя на одну версию неизбежно разъезжаются.
-- Имя файла на диске: {document_id}_{version_id}.{extension} — оба GUID
-- лежат в БД, файл вне БД (storage_key = только имя файла, каталог — настройка).
-- ============================================================================
CREATE TABLE documents (
    id                  UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    owner_id            UUID        NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    folder_id           UUID        REFERENCES folders(id) ON DELETE RESTRICT,
    type_id             SMALLINT    REFERENCES document_types(id)      ON DELETE RESTRICT,
    category_id         SMALLINT    REFERENCES document_categories(id) ON DELETE RESTRICT,
    title               TEXT        NOT NULL,
    description         TEXT,
    metadata            JSONB       NOT NULL DEFAULT '{}'::jsonb,   -- произвольные метаданные
    mime_type           TEXT,
    size_bytes          BIGINT      CHECK (size_bytes IS NULL OR size_bytes >= 0),
    checksum_sha256     BYTEA,                       -- хэш содержимого текущей версии; НЕ UNIQUE (одинаковый хэш у нескольких документов — норма)
    storage_key         TEXT,                        -- имя файла во внешнем хранилище (без каталога)
    version             INTEGER     NOT NULL DEFAULT 1 CHECK (version >= 1),
    inherit_permissions BOOLEAN     NOT NULL DEFAULT true,
    row_version         INTEGER     NOT NULL DEFAULT 1,
    created_by          UUID        REFERENCES users(id) ON DELETE SET NULL,
    updated_by          UUID        REFERENCES users(id) ON DELETE SET NULL,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    deleted_at          TIMESTAMPTZ
);

CREATE INDEX ix_documents_owner         ON documents (owner_id)             WHERE deleted_at IS NULL;
CREATE INDEX ix_documents_folder        ON documents (folder_id)            WHERE deleted_at IS NULL;
CREATE INDEX ix_documents_type          ON documents (type_id)              WHERE deleted_at IS NULL;
CREATE INDEX ix_documents_category      ON documents (category_id)          WHERE deleted_at IS NULL;
CREATE INDEX ix_documents_folder_title  ON documents (folder_id, lower(title)) WHERE deleted_at IS NULL;
CREATE INDEX ix_documents_mime          ON documents (mime_type)            WHERE deleted_at IS NULL;
CREATE INDEX ix_documents_checksum      ON documents (checksum_sha256)      WHERE checksum_sha256 IS NOT NULL;
-- Поиск по произвольным метаданным: WHERE metadata @> '{"project":"Nord"}'
CREATE INDEX ix_documents_metadata      ON documents USING GIN (metadata)   WHERE deleted_at IS NULL;

COMMENT ON TABLE  documents                     IS 'Метаданные документа. Содержимое — во внешнем хранилище (FS/S3), метаданные каждой версии в document_versions. storage_key/checksum/size/mime здесь — зеркало текущей версии.';
COMMENT ON COLUMN documents.storage_key         IS 'Имя файла во внешнем хранилище по правилу {document_id}_{version_id}.{extension}. Каталог задаётся настройкой приложения, не в БД. Зеркало document_versions.storage_key текущей версии.';
COMMENT ON COLUMN documents.metadata            IS 'Произвольные метаданные в JSONB — ключи не фиксируются схемой, это зона ответственности приложения. Отдельно от description: описание читают люди, metadata читает код (фильтры, интеграции). Ищите через @> (попадает в GIN-индекс), не через ->>.';
COMMENT ON COLUMN documents.type_id             IS 'Тип документа из справочника document_types. NULL = не классифицирован. RESTRICT: тип, на который ссылаются документы, удалить нельзя.';
COMMENT ON COLUMN documents.category_id         IS 'Категория из справочника document_categories. Независима от type_id: «Договор» + «Финансовые» — валидная пара. NULL = не классифицирован.';
COMMENT ON COLUMN documents.checksum_sha256     IS 'Хэш содержимого текущей версии: целостность, дедупликация, ETag. Зеркало document_versions.checksum_sha256.';
COMMENT ON COLUMN documents.version             IS 'Номер текущей версии содержимого. Указатель на историю: версия находится по уникальному ключу document_versions (document_id, version). Растёт на 1 при каждой загрузке нового файла.';
COMMENT ON COLUMN documents.updated_at          IS 'Время последнего изменения. Ставит приложение в том же UPDATE, что и row_version — триггера на автообновление в схеме нет.';
COMMENT ON COLUMN documents.inherit_permissions IS 'false = документ не наследует ACL папок; действует только document_acl.';
COMMENT ON COLUMN documents.deleted_at          IS 'Soft delete: строку не удаляем физически, а помечаем timestamp. Физически вычищает фоновый GC. После пометки все partial-индексы её исключают.';

-- ============================================================================
-- 6.1. document_versions — история содержимого
-- ============================================================================
-- Каждая загрузка/изменение файла создаёт НОВУЮ строку. Старая остаётся.
-- Имя файла на диске: {documents.id}_{document_versions.id}.{document_versions.extension}
-- Хранится во внешнем хранилище (FS/S3). storage_key = только имя файла.
-- Неизменяемость строк обеспечивает BLL: у DocumentService есть только
-- CreateVersionAsync, методов Update/Delete для версии нет, а UnitOfWork
-- не даёт репозиторию тронуть DbSet<DocumentVersion> кроме Add().
-- В базе защиты нет намеренно — в схеме не должно быть триггеров.
-- ============================================================================
CREATE TABLE document_versions (
    id                  UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    document_id         UUID        NOT NULL REFERENCES documents(id) ON DELETE CASCADE,
    version             INTEGER     NOT NULL CHECK (version >= 1),
    extension           TEXT        NOT NULL,                   -- расширение без точки: .pdf → 'pdf'
    mime_type           TEXT,
    size_bytes          BIGINT      NOT NULL CHECK (size_bytes >= 0),
    checksum_sha256     BYTEA       NOT NULL,                   -- SHA-256 содержимого
    storage_key         TEXT        NOT NULL,                   -- имя файла: {document_id}_{id}.{extension}
    created_by          UUID        REFERENCES users(id) ON DELETE SET NULL,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT uk_document_version UNIQUE (document_id, version)
);

CREATE INDEX ix_document_versions_document ON document_versions (document_id);
CREATE INDEX ix_document_versions_checksum ON document_versions (checksum_sha256);

COMMENT ON TABLE  document_versions   IS 'История содержимого документа. Каждая загрузка — новая строка. Правку и удаление строк запрещает BLL, не база.';
COMMENT ON COLUMN document_versions.version    IS 'Порядковый номер версии (1, 2, 3…). Уникален в пределах document_id — по (document_id, version) документ находит свою текущую версию.';
COMMENT ON COLUMN document_versions.extension  IS 'Расширение файла без точки: «pdf», «docx», «png».';
COMMENT ON COLUMN document_versions.storage_key IS 'Имя файла на диске: {document_id}_{id}.{extension}. Каталог задаётся настройкой приложения.';
COMMENT ON COLUMN document_versions.document_id IS 'Ссылка на родительский документ. ON DELETE CASCADE — вместе с документом физически удаляются все версии (это делает только фоновый GC).';

-- ============================================================================
-- 7. permissions — справочник прав
-- ============================================================================
CREATE TABLE permissions (
    id          SMALLINT    PRIMARY KEY,
    code        TEXT        NOT NULL UNIQUE,          -- 'document.read', 'document.write', ...
    description TEXT,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

COMMENT ON TABLE  permissions      IS 'Справочник атомарных прав. Наполняется миграцией/seed, не приложением.';
COMMENT ON COLUMN permissions.code IS 'Стабильный машиночитаемый код; меняется только вместе с миграцией.';

-- id здесь SMALLINT без SERIAL, поэтому задаётся явно (сдвигать последовательность не нужно).
INSERT INTO permissions (id, code, description) VALUES
    (1, 'document.read',  'Чтение метаданных и содержимого'),
    (2, 'document.write', 'Изменение метаданных и содержимого'),
    (3, 'document.admin', 'Управление ACL документа')
ON CONFLICT (id) DO NOTHING;

-- ============================================================================
-- 8. document_acl
-- ============================================================================
CREATE TABLE document_acl (
    document_id     UUID        NOT NULL REFERENCES documents(id)       ON DELETE CASCADE,
    subject_id      UUID        NOT NULL REFERENCES access_subjects(id) ON DELETE CASCADE,
    permission_id   SMALLINT    NOT NULL REFERENCES permissions(id)     ON DELETE CASCADE,
    granted_by      UUID        REFERENCES users(id) ON DELETE SET NULL,
    granted_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    expires_at      TIMESTAMPTZ,
    PRIMARY KEY (document_id, subject_id, permission_id)
);

-- «Какие права у субъекта S на документ D» (RLS, проверка прав)
CREATE INDEX ix_document_acl_subject  ON document_acl (subject_id, document_id, permission_id);
-- «Кто имеет доступ к документу D» (UI «Управление доступом»)
CREATE INDEX ix_document_acl_document ON document_acl (document_id);
-- Действующие гранты (для фоновой очистки просроченных)
CREATE INDEX ix_document_acl_expires  ON document_acl (expires_at) WHERE expires_at IS NOT NULL;

COMMENT ON TABLE  document_acl             IS 'ACL документа: тройка (документ, субъект, право). Права объединяются по OR.';
COMMENT ON COLUMN document_acl.expires_at  IS 'NULL = бессрочно. Просроченные гранты игнорируются при проверке и чистятся фоном.';

-- ============================================================================
-- 9. folder_acl
-- ============================================================================
CREATE TABLE folder_acl (
    folder_id       UUID        NOT NULL REFERENCES folders(id)         ON DELETE CASCADE,
    subject_id      UUID        NOT NULL REFERENCES access_subjects(id) ON DELETE CASCADE,
    permission_id   SMALLINT    NOT NULL REFERENCES permissions(id)     ON DELETE CASCADE,
    granted_by      UUID        REFERENCES users(id) ON DELETE SET NULL,
    granted_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    expires_at      TIMESTAMPTZ,
    PRIMARY KEY (folder_id, subject_id, permission_id)
);

CREATE INDEX ix_folder_acl_subject  ON folder_acl (subject_id, folder_id, permission_id);
CREATE INDEX ix_folder_acl_folder   ON folder_acl (folder_id);
CREATE INDEX ix_folder_acl_expires  ON folder_acl (expires_at) WHERE expires_at IS NOT NULL;

COMMENT ON TABLE  folder_acl IS 'ACL папки. Участвует в вычислении эффективных прав документа, пока не встретится inherit_permissions=false.';
COMMENT ON COLUMN folder_acl.expires_at IS 'NULL = бессрочно.';

-- ============================================================================
-- 10. approval_routes — шаблоны маршрутов согласования
-- ============================================================================
-- Переиспользуемый шаблон цепочки: «Договор: юрист → финдир → гендир».
-- Не привязан к документу — один маршрут применяется к сотням документов.
-- Запуск маршрута на документе создаёт строку в document_approvals, которая
-- СНИМАЕТ копию шагов в approval_steps: шаблон можно править, идущие
-- процессы не меняются.
-- ============================================================================
CREATE TABLE approval_routes (
    id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    name            TEXT        NOT NULL,
    description     TEXT,
    type_id         SMALLINT    REFERENCES document_types(id)      ON DELETE SET NULL,
    category_id     SMALLINT    REFERENCES document_categories(id) ON DELETE SET NULL,
    is_active       BOOLEAN     NOT NULL DEFAULT true,
    row_version     INTEGER     NOT NULL DEFAULT 1,
    created_by      UUID        REFERENCES users(id) ON DELETE SET NULL,
    updated_by      UUID        REFERENCES users(id) ON DELETE SET NULL,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    deleted_at      TIMESTAMPTZ
);

CREATE INDEX ix_approval_routes_type     ON approval_routes (type_id)     WHERE deleted_at IS NULL;
CREATE INDEX ix_approval_routes_category ON approval_routes (category_id) WHERE deleted_at IS NULL;
CREATE UNIQUE INDEX ux_approval_routes_name_alive ON approval_routes (lower(name)) WHERE deleted_at IS NULL;

COMMENT ON TABLE  approval_routes            IS 'Шаблоны маршрутов согласования. Правка шаблона не влияет на запущенные процессы — те работают по снимку в approval_steps.';
COMMENT ON COLUMN approval_routes.type_id    IS 'Подсказка UI: для документов этого типа маршрут предлагается первым. Не ограничение — запустить можно на любом документе.';
COMMENT ON COLUMN approval_routes.deleted_at IS 'Soft delete; физически удаляет фоновый GC.';

-- ============================================================================
-- 11. approval_route_steps — шаги шаблона
-- ============================================================================
-- step_order задаёт порядок; шаги с одинаковым step_order выполняются
-- одновременно. Следующий step_order стартует, когда все шаги предыдущего
-- завершены (approved/rejected/skipped).
-- Согласующий — полиморфно через access_subjects (пользователь или роль).
-- ============================================================================
CREATE TABLE approval_route_steps (
    id                  UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    route_id            UUID        NOT NULL REFERENCES approval_routes(id) ON DELETE CASCADE,
    step_order          INTEGER     NOT NULL CHECK (step_order >= 1),
    name                TEXT        NOT NULL,               -- «Юридическая проверка»
    subject_id          UUID        NOT NULL REFERENCES access_subjects(id) ON DELETE RESTRICT,
    -- assignee_mode: как трактовать subject_id при активации шага.
    --   'any' — достаточно одного согласующего из субъекта;
    --   'all' — нужны все (для роли — fan-out по пользователям).
    assignee_mode       TEXT        NOT NULL DEFAULT 'any'
                        CHECK (assignee_mode IN ('any', 'all')),
    is_parallel         BOOLEAN     NOT NULL DEFAULT false,
    -- Что делать при отказе: stop — процесс останавливается; restart — возврат
    -- на шаг 1; to_step — на on_reject_step_order.
    on_reject           TEXT        NOT NULL DEFAULT 'stop'
                        CHECK (on_reject IN ('stop', 'restart', 'to_step')),
    on_reject_step_order INTEGER    CHECK (on_reject_step_order IS NULL OR on_reject_step_order >= 1),
    is_optional         BOOLEAN     NOT NULL DEFAULT false,  -- можно пропустить
    due_hours           INTEGER     CHECK (due_hours IS NULL OR due_hours > 0),  -- SLA шага
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    -- Параллельные шаги делят step_order, поэтому уникальность — по субъекту.
    CONSTRAINT uk_route_step_subject UNIQUE (route_id, step_order, subject_id),
    CONSTRAINT ck_route_step_reject_target CHECK (
        (on_reject =  'to_step' AND on_reject_step_order IS NOT NULL) OR
        (on_reject <> 'to_step' AND on_reject_step_order IS NULL)
    )
);

CREATE INDEX ix_approval_route_steps_route   ON approval_route_steps (route_id);
CREATE INDEX ix_approval_route_steps_subject ON approval_route_steps (subject_id);

COMMENT ON TABLE  approval_route_steps                  IS 'Шаги шаблона маршрута. Согласующий — access_subjects (пользователь или роль).';
COMMENT ON COLUMN approval_route_steps.step_order       IS 'Порядок шага. Одинаковый step_order у нескольких строк = параллельная группа.';
COMMENT ON COLUMN approval_route_steps.assignee_mode    IS 'any = достаточно одного согласующего из субъекта; all = нужны все (fan-out по пользователям роли).';
COMMENT ON COLUMN approval_route_steps.on_reject        IS 'Поведение при отказе: stop | restart | to_step. Для to_step обязателен on_reject_step_order.';
COMMENT ON COLUMN approval_route_steps.is_optional      IS 'true = шаг можно пропустить без отказа процесса.';
COMMENT ON COLUMN approval_route_steps.due_hours        IS 'SLA шага в часах. При активации превращается в approval_steps.due_at и в сроки задач.';

-- ============================================================================
-- 12. tasks — задачи пользователям
-- ============================================================================
-- Задачи шире согласования: ознакомиться, загрузить файл, исправить
-- замечания. Согласование — task_type='approval', связь с шагом процесса
-- идёт через мост approval_step_tasks. Отдельная таблица нужна потому, что
-- задачи живут и вне workflow.
-- ============================================================================
CREATE TABLE tasks (
    id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    task_type       TEXT        NOT NULL DEFAULT 'custom'
                    CHECK (task_type IN ('approval', 'review', 'acknowledgement', 'upload', 'custom')),
    title           TEXT        NOT NULL,
    description     TEXT,
    assignee_id     UUID        NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    created_by      UUID        REFERENCES users(id) ON DELETE SET NULL,
    document_id     UUID        REFERENCES documents(id) ON DELETE CASCADE,
    status          TEXT        NOT NULL DEFAULT 'open'
                    CHECK (status IN ('open', 'in_progress', 'done', 'cancelled', 'expired')),
    priority        SMALLINT    NOT NULL DEFAULT 3 CHECK (priority BETWEEN 1 AND 5),
    due_at          TIMESTAMPTZ,
    completed_at    TIMESTAMPTZ,
    row_version     INTEGER     NOT NULL DEFAULT 1,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    deleted_at      TIMESTAMPTZ,
    CONSTRAINT ck_tasks_completed_at CHECK (
        (status IN ('done', 'cancelled', 'expired') AND completed_at IS NOT NULL) OR
        (status IN ('open', 'in_progress')          AND completed_at IS NULL)
    )
);

CREATE INDEX ix_tasks_assignee_status ON tasks (assignee_id, status) WHERE deleted_at IS NULL;
CREATE INDEX ix_tasks_document        ON tasks (document_id)         WHERE deleted_at IS NULL;
CREATE INDEX ix_tasks_created_by      ON tasks (created_by)          WHERE deleted_at IS NULL;
CREATE INDEX ix_tasks_due             ON tasks (due_at)              WHERE deleted_at IS NULL AND status IN ('open', 'in_progress');
CREATE INDEX ix_tasks_type            ON tasks (task_type)           WHERE deleted_at IS NULL;

COMMENT ON TABLE  tasks              IS 'Задачи пользователям. Согласование — частный случай (task_type=approval), задачи живут и вне workflow.';
COMMENT ON COLUMN tasks.assignee_id  IS 'Исполнитель. Для согласования — конкретный пользователь: роль разворачивается в задачи при активации шага. Следствие: вошедший в роль позже задачу не увидит.';
COMMENT ON COLUMN tasks.document_id  IS 'Документ, к которому относится задача. ON DELETE CASCADE — при физическом удалении документа (GC) задачи уходят.';
COMMENT ON COLUMN tasks.status       IS 'open | in_progress | done | cancelled | expired.';
COMMENT ON COLUMN tasks.priority     IS '1 = высший, 5 = низший.';

-- ============================================================================
-- 13. document_approvals — запущенный процесс согласования
-- ============================================================================
-- Экземпляр маршрута на конкретном документе и КОНКРЕТНОЙ версии.
-- Составной FK (document_id, document_version) гарантирует, что согласуется
-- реально существующая редакция: иначе можно согласовать v1, а работать с v2.
-- Один активный процесс на документ — partial unique index, а не договорённость.
-- Отдельного флага is_stale нет: «загружена новая версия» — это статус stale.
-- Два признака одного состояния неизбежно разъезжаются.
-- ============================================================================
CREATE TABLE document_approvals (
    id                  UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    document_id         UUID        NOT NULL,
    document_version    INTEGER     NOT NULL CHECK (document_version >= 1),
    route_id            UUID        REFERENCES approval_routes(id) ON DELETE SET NULL,  -- источник (аудит)
    route_name          TEXT        NOT NULL,               -- снимок имени маршрута на момент старта
    status              TEXT        NOT NULL DEFAULT 'in_progress'
                        CHECK (status IN ('in_progress', 'approved', 'rejected', 'cancelled', 'stale')),
    current_step_order  INTEGER,                            -- денормализация: где процесс сейчас
    comment             TEXT,                               -- сообщение инициатора согласующим
    started_by          UUID        REFERENCES users(id) ON DELETE SET NULL,
    started_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    finished_at         TIMESTAMPTZ,
    row_version         INTEGER     NOT NULL DEFAULT 1,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    deleted_at          TIMESTAMPTZ,
    CONSTRAINT fk_document_approvals_version
        FOREIGN KEY (document_id, document_version)
        REFERENCES document_versions (document_id, version) ON DELETE CASCADE,
    CONSTRAINT ck_document_approvals_finished CHECK (
        (status =  'in_progress' AND finished_at IS NULL) OR
        (status <> 'in_progress' AND finished_at IS NOT NULL)
    )
);

-- Один активный процесс на документ. Повторный запуск той же версии после
-- отказа разрешён: старый процесс уже не in_progress.
CREATE UNIQUE INDEX ux_document_approvals_active
    ON document_approvals (document_id) WHERE status = 'in_progress' AND deleted_at IS NULL;
CREATE INDEX ix_document_approvals_document ON document_approvals (document_id, started_at DESC) WHERE deleted_at IS NULL;
CREATE INDEX ix_document_approvals_status   ON document_approvals (status)       WHERE deleted_at IS NULL;
CREATE INDEX ix_document_approvals_route    ON document_approvals (route_id)     WHERE route_id IS NOT NULL;
CREATE INDEX ix_document_approvals_started  ON document_approvals (started_by)   WHERE started_by IS NOT NULL;

COMMENT ON TABLE  document_approvals                  IS 'Запущенный процесс согласования документа на конкретной версии. Шаги — снимок маршрута в approval_steps.';
COMMENT ON COLUMN document_approvals.document_version IS 'Согласуемая версия. Составной FK гарантирует её существование. Новая загрузка во время процесса → status = stale.';
COMMENT ON COLUMN document_approvals.route_name       IS 'Снимок имени маршрута: шаблон могли переименовать или удалить, история должна читаться.';
COMMENT ON COLUMN document_approvals.status           IS 'in_progress | approved | rejected | cancelled | stale. stale = во время согласования загружена новая версия, решение по старой не считается.';
COMMENT ON COLUMN document_approvals.finished_at      IS 'Момент выхода из in_progress. Для in_progress обязателен NULL — это проверяет ck_document_approvals_finished.';
COMMENT ON COLUMN document_approvals.current_step_order IS 'Денормализация: активный шаг. Источник истины — approval_steps, поле нужно для быстрых списков.';

-- ============================================================================
-- 14. approval_steps — шаги запущенного процесса (снимок маршрута)
-- ============================================================================
-- Копия approval_route_steps на момент старта. Правка шаблона идущий процесс
-- не меняет. source_route_step_id — ссылка на исходный шаг для аудита.
-- Один шаг может породить несколько задач (assignee_mode='all'), поэтому связь
-- с tasks идёт через мост approval_step_tasks, а не колонкой task_id.
-- ============================================================================
CREATE TABLE approval_steps (
    id                  UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    approval_id         UUID        NOT NULL REFERENCES document_approvals(id) ON DELETE CASCADE,
    step_order          INTEGER     NOT NULL CHECK (step_order >= 1),
    name                TEXT        NOT NULL,
    subject_id          UUID        NOT NULL REFERENCES access_subjects(id) ON DELETE RESTRICT,
    assignee_mode       TEXT        NOT NULL DEFAULT 'any'
                        CHECK (assignee_mode IN ('any', 'all')),
    is_parallel         BOOLEAN     NOT NULL DEFAULT false,
    on_reject           TEXT        NOT NULL DEFAULT 'stop'
                        CHECK (on_reject IN ('stop', 'restart', 'to_step')),
    on_reject_step_order INTEGER    CHECK (on_reject_step_order IS NULL OR on_reject_step_order >= 1),
    is_optional         BOOLEAN     NOT NULL DEFAULT false,
    source_route_step_id UUID       REFERENCES approval_route_steps(id) ON DELETE SET NULL,
    status              TEXT        NOT NULL DEFAULT 'pending'
                        CHECK (status IN ('pending', 'active', 'approved', 'rejected', 'skipped', 'cancelled')),
    due_at              TIMESTAMPTZ,                -- срок шага: due_hours шаблона от момента активации
    activated_at        TIMESTAMPTZ,
    finished_at         TIMESTAMPTZ,
    created_at          TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT uk_approval_step_subject UNIQUE (approval_id, step_order, subject_id),
    CONSTRAINT ck_approval_step_reject_target CHECK (
        (on_reject =  'to_step' AND on_reject_step_order IS NOT NULL) OR
        (on_reject <> 'to_step' AND on_reject_step_order IS NULL)
    ),
    CONSTRAINT ck_approval_steps_finished CHECK (
        (status IN ('pending', 'active') AND finished_at IS NULL) OR
        (status IN ('approved', 'rejected', 'skipped', 'cancelled') AND finished_at IS NOT NULL)
    )
);

CREATE INDEX ix_approval_steps_approval ON approval_steps (approval_id, step_order);
CREATE INDEX ix_approval_steps_subject  ON approval_steps (subject_id);
CREATE INDEX ix_approval_steps_active   ON approval_steps (approval_id, step_order) WHERE status IN ('pending', 'active');
CREATE INDEX ix_approval_steps_due      ON approval_steps (due_at) WHERE status = 'active' AND due_at IS NOT NULL;
CREATE INDEX ix_approval_steps_source   ON approval_steps (source_route_step_id) WHERE source_route_step_id IS NOT NULL;

COMMENT ON TABLE  approval_steps                    IS 'Шаги запущенного процесса — снимок approval_route_steps. Правка шаблона идущий процесс не меняет.';
COMMENT ON COLUMN approval_steps.source_route_step_id IS 'Исходный шаг шаблона (аудит). NULL, если шаг добавлен вручную или шаблон удалён физически.';
COMMENT ON COLUMN approval_steps.status             IS 'pending → active → approved | rejected | skipped | cancelled. Переводит BLL.';
COMMENT ON COLUMN approval_steps.assignee_mode      IS 'any = достаточно одного решения по шагу; all = нужны все задачи шага.';
COMMENT ON COLUMN approval_steps.due_at             IS 'Срок шага. Вычисляется при активации из due_hours шаблона, дальше копируется в tasks.due_at.';

-- ============================================================================
-- 15. approval_step_tasks — мост «шаг ↔ задачи»
-- ============================================================================
-- Один шаг порождает N задач: fan-out по пользователям роли при
-- assignee_mode='all', либо одна задача на каждого претендента при 'any'.
-- Мост позволяет не дублировать шаг на каждого исполнителя.
-- ============================================================================
CREATE TABLE approval_step_tasks (
    step_id         UUID        NOT NULL REFERENCES approval_steps(id) ON DELETE CASCADE,
    task_id         UUID        NOT NULL REFERENCES tasks(id)         ON DELETE CASCADE,
    PRIMARY KEY (step_id, task_id)
);

CREATE INDEX ix_approval_step_tasks_task ON approval_step_tasks (task_id);

COMMENT ON TABLE approval_step_tasks IS 'Связь шага согласования с задачами в tasks. Один шаг → N задач при fan-out по роли.';

-- ============================================================================
-- 16. approval_decisions — решения по шагам (история)
-- ============================================================================
-- Одна строка = один факт голосования. Переголосование после «на доработку» —
-- новая строка; актуальное решение — последнее по decided_at для
-- (step_id, decided_by). Неизменяемость держит BLL: у репозитория нет
-- Update/Delete для этой таблицы (как с document_versions).
-- ============================================================================
CREATE TABLE approval_decisions (
    id          UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    step_id     UUID        NOT NULL REFERENCES approval_steps(id) ON DELETE CASCADE,
    decided_by  UUID        NOT NULL REFERENCES users(id) ON DELETE RESTRICT,
    decision    TEXT        NOT NULL
                CHECK (decision IN ('approved', 'rejected', 'revise', 'skipped')),
    comment     TEXT,
    decided_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX ix_approval_decisions_step     ON approval_decisions (step_id, decided_at DESC);
CREATE INDEX ix_approval_decisions_decider  ON approval_decisions (decided_by);
CREATE INDEX ix_approval_decisions_decision ON approval_decisions (step_id, decision);

COMMENT ON TABLE  approval_decisions            IS 'История решений по шагам. Неизменяема (BLL): переголосование = новая строка, актуальное — последнее по decided_at.';
COMMENT ON COLUMN approval_decisions.decision   IS 'approved | rejected | revise (на доработку) | skipped.';
COMMENT ON COLUMN approval_decisions.decided_by IS 'Кто принял решение. RESTRICT: пользователя с решениями физически не удалить, только soft delete.';

-- ============================================================================
-- 17. approval_events — журнал событий процесса
-- ============================================================================
-- Даёт таймлайн в UI и аудит без реконструкции из decisions/steps:
-- «кто запустил», «шаг активирован», «загружена новая версия → stale»,
-- «процесс отменён». Только вставка, без правок.
-- ============================================================================
CREATE TABLE approval_events (
    id          BIGSERIAL   PRIMARY KEY,
    approval_id UUID        NOT NULL REFERENCES document_approvals(id) ON DELETE CASCADE,
    event_type  TEXT        NOT NULL
                CHECK (event_type IN ('started', 'step_activated', 'step_finished',
                                      'decision_made', 'version_uploaded', 'marked_stale',
                                      'cancelled', 'finished', 'commented')),
    actor_id    UUID        REFERENCES users(id) ON DELETE SET NULL,
    payload     JSONB       NOT NULL DEFAULT '{}'::jsonb,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT ck_approval_events_payload_object CHECK (jsonb_typeof(payload) = 'object')
);

CREATE INDEX ix_approval_events_approval ON approval_events (approval_id, created_at);
CREATE INDEX ix_approval_events_actor    ON approval_events (actor_id) WHERE actor_id IS NOT NULL;
CREATE INDEX ix_approval_events_payload  ON approval_events USING GIN (payload);

COMMENT ON TABLE  approval_events         IS 'Журнал событий процесса согласования для аудита и таймлайна в UI.';
COMMENT ON COLUMN approval_events.payload IS 'Данные события (JSONB, всегда объект): step_id, decision_id, version и т.п. Ищите через @> — попадает в GIN-индекс.';