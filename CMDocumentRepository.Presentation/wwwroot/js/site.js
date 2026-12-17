// Переключение темы
function initTheme() {
    const saved = localStorage.getItem('theme') || 'light';
    document.documentElement.setAttribute('data-bs-theme', saved);
}

function toggleTheme() {
    const current = document.documentElement.getAttribute('data-bs-theme');
    const next = current === 'dark' ? 'light' : 'dark';
    document.documentElement.setAttribute('data-bs-theme', next);
    localStorage.setItem('theme', next);
}

// Размер интерфейса: обычный / компактный (sm / extra-sm)
function initSize() {
    const saved = localStorage.getItem('uiSize') || 'normal';
    applySize(saved);
}

function applySize(size) {
    document.documentElement.setAttribute('data-ui-size', size);
    const icon = document.getElementById('sizeIcon');
    if (icon) icon.className = size === 'compact' ? 'bi bi-arrows-angle-expand' : 'bi bi-arrows-angle-contract';
}

function toggleSize() {
    const current = document.documentElement.getAttribute('data-ui-size') === 'compact' ? 'normal' : 'compact';
    applySize(current);
    localStorage.setItem('uiSize', current);
}

// Горячие клавиши
document.addEventListener('keydown', function(e) {
    // Ctrl+S - сохранить форму
    if (e.ctrlKey && e.key === 's') {
        e.preventDefault();
        const form = document.querySelector('form[method="post"]');
        if (form) form.submit();
    }
    // Ctrl+F - фокус на поиск
    if (e.ctrlKey && e.key === 'f') {
        e.preventDefault();
        const search = document.querySelector('input[name="keyword"]');
        if (search) search.focus();
    }
});

// Toast уведомления
function showToast(message, type = 'success') {
    const container = document.getElementById('toast-container') || createToastContainer();
    const toast = document.createElement('div');
    toast.className = `alert alert-${type} alert-dismissible fade show`;
    toast.innerHTML = `${message}<button type="button" class="btn-close" data-bs-dismiss="alert"></button>`;
    container.appendChild(toast);
    setTimeout(() => toast.remove(), 5000);
}

function createToastContainer() {
    const container = document.createElement('div');
    container.id = 'toast-container';
    container.style.cssText = 'position:fixed;top:20px;right:20px;z-index:9999;max-width:350px;';
    document.body.appendChild(container);
    return container;
}

// Массовый выбор
function toggleAll(source) {
    const checkboxes = document.querySelectorAll('.select-item');
    checkboxes.forEach(cb => cb.checked = source.checked);
}

function getSelectedIds() {
    return Array.from(document.querySelectorAll('.select-item:checked')).map(cb => cb.value);
}

// Модальное окно подтверждения (замена confirm())
function showConfirm(title, message, onConfirm) {
    const modalEl = document.getElementById('confirmModal');
    if (!modalEl || typeof bootstrap === 'undefined') {
        if (window.confirm(message)) onConfirm();
        return;
    }
    document.getElementById('confirmModalTitle').textContent = title || 'Подтверждение';
    document.getElementById('confirmModalMessage').textContent = message || '';
    const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
    const okBtn = document.getElementById('confirmModalOk');
    const newOk = okBtn.cloneNode(true);
    okBtn.parentNode.replaceChild(newOk, okBtn);
    newOk.addEventListener('click', function () {
        modal.hide();
        onConfirm();
    });
    modal.show();
}

// Делегирование: кнопки с data-confirm="Сообщение" вместо onclick="return confirm(...)"
document.addEventListener('click', function (e) {
    const btn = e.target.closest('[data-confirm]');
    if (!btn) return;
    e.preventDefault();
    const message = btn.getAttribute('data-confirm');
    showConfirm('Подтверждение', message, function () {
        const form = btn.closest('form');
        if (form) form.submit();
    });
});

// ========================================
// Flatpickr: единая русская локаль для всех контролов даты/времени
// ========================================
function initDatePickers() {
    if (typeof flatpickr === 'undefined') return;
    const config = {
        locale: 'ru',
        enableTime: true,
        time_24hr: true,
        dateFormat: 'Y-m-d H:i',
        altInput: true,
        altFormat: 'd.m.Y H:i',
        allowInput: true,
        disableMobile: true
    };
    // Поля с датой и временем (input.date-datetime)
    document.querySelectorAll('input.date-datetime').forEach(function (el) {
        flatpickr(el, config);
    });
    // Поля только с датой (input.date-date)
    document.querySelectorAll('input.date-date').forEach(function (el) {
        flatpickr(el, Object.assign({}, config, {
            enableTime: false,
            dateFormat: 'Y-m-d',
            altFormat: 'd.m.Y'
        }));
    });
}

// ========================================
// Автокомплит по названию документа (>2 символов, последние 10)
// Работает для всех input с data-autocomplete-url (Search, Document/Index, MyDocuments и т.д.)
// ========================================
function initSearchAutocomplete() {
    var inputs = document.querySelectorAll('input[data-autocomplete-url]');
    if (!inputs.length) return;

    inputs.forEach(function (input) {
        var url = input.getAttribute('data-autocomplete-url');
        if (!url) return;

        // Контейнер подсказок создаётся динамически рядом с полем
        var wrap = input.closest('.autocomplete-wrap') || input.parentElement;
        wrap.classList.add('position-relative');
        var box = document.createElement('div');
        box.className = 'list-group position-absolute w-100 d-none autocomplete-list';
        box.style.top = '100%';
        box.style.zIndex = '1050';
        wrap.appendChild(box);

        var timer = null;

        function hideBox() {
            box.innerHTML = '';
            box.classList.add('d-none');
        }

        function renderList(list) {
            box.innerHTML = '';
            list.forEach(function (d) {
                var btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'list-group-item list-group-item-action small';
                var strong = document.createElement('strong');
                strong.textContent = d.title;
                btn.appendChild(strong);
                var span = document.createElement('span');
                span.className = 'text-muted ms-2 small';
                span.textContent = d.number || '';
                btn.appendChild(span);
                // Не даём полю потерять фокус при клике на подсказку,
                // иначе onchange отправит форму до выбора значения
                btn.addEventListener('mousedown', function (e) {
                    e.preventDefault();
                });
                btn.addEventListener('click', function () {
                    input.value = d.title;
                    hideBox();
                    input.focus();
                });
                box.appendChild(btn);
            });
            box.classList.toggle('d-none', list.length === 0);
        }

        input.addEventListener('input', function () {
            clearTimeout(timer);
            var term = input.value.trim();
            if (term.length < 3) {
                hideBox();
                return;
            }
            timer = setTimeout(function () {
                fetch(url + (url.indexOf('?') >= 0 ? '&' : '?') + 'term=' + encodeURIComponent(term))
                    .then(function (r) { return r.ok ? r.json() : []; })
                    .then(function (data) { renderList(Array.isArray(data) ? data.slice(0, 10) : []); })
                    .catch(function () { hideBox(); });
            }, 300);
        });

        // Скрытие по клику вне списка и по Escape
        document.addEventListener('click', function (e) {
            if (!box.contains(e.target) && e.target !== input) hideBox();
        });
        input.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') hideBox();
        });
    });
}

// Переключатель колонки «Доступы» в таблицах результатов (по умолчанию отображается)
function applyAccessColumn(show) {
    document.querySelectorAll('.documents-table').forEach(function (t) {
        t.classList.toggle('hide-access-col', !show);
    });
    document.querySelectorAll('.toggle-access-btn').forEach(function (b) {
        b.innerHTML = show
            ? '<i class="bi bi-eye-slash"></i> Скрыть доступы'
            : '<i class="bi bi-eye"></i> Показать доступы';
    });
}

function toggleAccessColumn() {
    var show = localStorage.getItem('showAccessColumns') !== 'false';
    localStorage.setItem('showAccessColumns', show ? 'false' : 'true');
    applyAccessColumn(!show);
}

// ---------- Дерево папок (каталоги) ----------
function getExpandedFolders() {
    try {
        return JSON.parse(localStorage.getItem('expandedFolders') || '[]');
    } catch (e) {
        return [];
    }
}

function saveFolderState(id, expanded) {
    var list = getExpandedFolders().filter(function (x) { return x !== id; });
    if (expanded) list.push(id);
    localStorage.setItem('expandedFolders', JSON.stringify(list));
}

// ---------- Проводник: раскрытие папок ----------
function toggleExplorerFolder(folderId) {
    var node = document.querySelector('.explorer-folder-row[data-folder-id="' + folderId + '"]');
    if (!node) return;
    var expanded = node.getAttribute('data-expanded') !== 'true';
    node.setAttribute('data-expanded', expanded ? 'true' : 'false');
    var icon = node.querySelector('.folder-toggle i');
    if (icon) icon.className = expanded ? 'bi bi-caret-down-fill' : 'bi bi-caret-right-fill';
    saveFolderState(folderId, expanded);
    applyExplorerState();
}

// Видимость строк проводника: строка видна, если раскрыты все её папки-предки
function applyExplorerState() {
    var expanded = getExpandedFolders();
    document.querySelectorAll('.explorer-row').forEach(function (row) {
        var path = row.getAttribute('data-path') || '';
        if (!path) {
            row.style.display = '';
            return;
        }
        var segs = path.split('/').filter(Boolean);
        // строка папки: сама по себе видна, если виден её родитель (все предки пути);
        // её содержимое (дети с более длинным путём) — только когда папка раскрыта
        var isFolder = row.classList.contains('explorer-folder-row');
        var visible = segs.every(function (id) {
            return isFolder && id === segs[segs.length - 1] ? true : expanded.indexOf(id) !== -1;
        });
        row.style.display = visible ? '' : 'none';
    });
}

function openCreateFolder(parentId) {
    var select = document.getElementById('folder-parent-select');
    if (select) select.value = parentId || '';
    var input = document.getElementById('folder-name-input');
    if (input) input.value = '';
    var modalEl = document.getElementById('createFolderModal');
    if (modalEl && window.bootstrap) new bootstrap.Modal(modalEl).show();
}

function renameFolder(id, name) {
    var newName = window.prompt('Название папки:', name);
    if (newName === null) return;
    newName = newName.trim();
    if (!newName) return;
    document.getElementById('folder-rename-id').value = id;
    document.getElementById('folder-rename-name').value = newName;
    document.getElementById('folder-rename-form').submit();
}

function deleteFolder(id) {
    if (!window.confirm('Удалить папку? Документы и подпапки переместятся в родительскую папку.')) return;
    document.getElementById('folder-delete-id').value = id;
    document.getElementById('folder-delete-form').submit();
}

function toggleAllDocs(cb) {
    document.querySelectorAll('.doc-check').forEach(function (c) {
        c.checked = cb.checked;
    });
    updateMoveBar();
}

function updateMoveBar() {
    var count = document.querySelectorAll('.doc-check:checked').length;
    var label = document.getElementById('move-count');
    if (label) label.textContent = count > 0 ? 'выбрано: ' + count : 'не выбрано';
}

// ---------- Drag-and-drop: перемещение документов между папками ----------
// Перетаскиваемые id храним в переменной: dataTransfer ненадёжен, т.к. при
// перетаскивании за ссылку браузер перезаписывает его дефолтными данными ссылки
var draggedDocIds = [];

function initExplorerDnd() {
    var table = document.querySelector('.explorer-table');
    if (!table) return;

    // Логирование массового перемещения через панель (select + «Переместить выбранные»)
    var moveForm = document.getElementById('move-form');
    if (moveForm) {
        moveForm.addEventListener('submit', function () {
            var sel = moveForm.querySelector('select[name="targetFolderId"]');
            var checked = document.querySelectorAll('.doc-check:checked').length;
            var targetName = (sel && sel.value) ? sel.options[sel.selectedIndex].textContent.trim() : '(корень)';
            console.log('[Move] форма: ' + checked + ' документ(ов) -> папка "' + targetName + '"');
        });
    }

    table.addEventListener('dragstart', function (e) {
        var row = e.target.closest ? e.target.closest('.explorer-doc-row') : null;
        if (!row) return;
        var id = row.getAttribute('data-doc-id');
        // Если документ входит в выделение — перетаскиваем все выбранные
        var checked = Array.prototype.map.call(document.querySelectorAll('.doc-check:checked'), function (c) { return c.value; });
        var ids = (checked.indexOf(id) !== -1 && checked.length > 1) ? checked.slice() : [id];
        draggedDocIds = ids;
        try { e.dataTransfer.setData('text/plain', ids.join(',')); } catch (ex) { /* данные могут быть перезаписаны браузером */ }
        e.dataTransfer.effectAllowed = 'move';
        row.classList.add('dragging');
        console.log('[DnD] dragstart: перетаскиваем документ(ы) [' + ids.join(', ') + ']');
    });

    table.addEventListener('dragend', function (e) {
        var row = e.target.closest ? e.target.closest('.explorer-doc-row') : null;
        if (row) row.classList.remove('dragging');
        table.querySelectorAll('.drag-over').forEach(function (r) { r.classList.remove('drag-over'); });
        draggedDocIds = [];
    });

    table.addEventListener('dragover', function (e) {
        var row = e.target.closest ? e.target.closest('.explorer-folder-row') : null;
        if (!row) return;
        e.preventDefault();
        e.dataTransfer.dropEffect = 'move';
        if (!row.classList.contains('drag-over')) {
            row.classList.add('drag-over');
            console.log('[DnD] цель: папка "' + folderRowName(row) + '"');
        }
    });

    table.addEventListener('dragleave', function (e) {
        var row = e.target.closest ? e.target.closest('.explorer-folder-row') : null;
        if (row) row.classList.remove('drag-over');
    });

    table.addEventListener('drop', function (e) {
        var row = e.target.closest ? e.target.closest('.explorer-folder-row') : null;
        if (!row) return;
        e.preventDefault();
        row.classList.remove('drag-over');
        // Id берём из переменной (dataTransfer может быть перезаписан при перетаскивании за ссылку)
        var ids = draggedDocIds.length
            ? draggedDocIds.slice()
            : (e.dataTransfer.getData('text/plain') || '').split(',').filter(Boolean);
        if (!ids.length) {
            console.warn('[DnD] drop: не удалось определить документы для перемещения');
            return;
        }
        var targetFolderId = row.getAttribute('data-folder-id');
        console.log('[DnD] drop: ' + ids.length + ' документ(ов) [' + ids.join(', ') + '] -> папка "' + folderRowName(row) + '" (' + targetFolderId + ')');
        moveDocumentsTo(ids, targetFolderId);
    });
}

function folderRowName(row) {
    var link = row.querySelector('.folder-link');
    return link ? link.textContent.trim() : row.getAttribute('data-folder-id');
}

// Перемещение документов в папку (AJAX): POST + перезагрузка дерева
function moveDocumentsTo(ids, targetFolderId) {
    var tokenInput = document.querySelector('#move-form input[name="__RequestVerificationToken"]');
    var form = new FormData();
    ids.forEach(function (id) { form.append('documentIds', id); });
    if (targetFolderId) form.append('targetFolderId', targetFolderId);
    form.append('returnUrl', window.location.pathname + window.location.search);
    if (tokenInput) form.append('__RequestVerificationToken', tokenInput.value);

    console.log('[Move] отправка: документы=[' + ids.join(', ') + '], targetFolderId=' + (targetFolderId || '(корень)'));
    fetch('/Folder/MoveDocuments', {
        method: 'POST',
        body: form,
        headers: { 'X-Requested-With': 'XMLHttpRequest' }
    })
        .then(function (r) { return r.json(); })
        .then(function (data) {
            console.log('[Move] ответ сервера:', JSON.stringify(data));
            if (data && data.ok) {
                showToast('Перемещено документов: ' + data.moved);
                setTimeout(function () { window.location.reload(); }, 500);
            } else {
                showToast((data && data.message) || 'Не удалось переместить документы');
            }
        })
        .catch(function (err) {
            console.error('[Move] ошибка перемещения:', err);
            window.location.reload();
        });
}

// Инициализация
document.addEventListener('DOMContentLoaded', function() {
    initTheme();
    initSize();
    initDatePickers();
    initSearchAutocomplete();
    applyAccessColumn(localStorage.getItem('showAccessColumns') !== 'false');
    applyExplorerState();
    initExplorerDnd();
    updateMoveBar();
    // Автоскрытие ошибок из query string
    var errContainer = document.getElementById('error-toast-container');
    if (errContainer) {
        // Удалить параметр error из URL без перезагрузки
        var url = new URL(window.location);
        url.searchParams.delete('error');
        window.history.replaceState({}, '', url);
        // Автоскрытие через 5 секунд
        setTimeout(function() { errContainer.remove(); }, 5000);
    }
});
