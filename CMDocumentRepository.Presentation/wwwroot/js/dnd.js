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
        // Всегда разрешаем drop над таблицей — иначе браузер выполнит дефолтное
        // действие (перерисовка/навигация) и страница «уедет» без наших логов
        e.preventDefault();
        e.dataTransfer.dropEffect = 'move';
        var row = findFolderRow(e);
        if (!row) return;
        if (!row.classList.contains('drag-over')) {
            table.querySelectorAll('.drag-over').forEach(function (r) { r.classList.remove('drag-over'); });
            row.classList.add('drag-over');
            console.log('[DnD] цель: папка "' + folderRowName(row) + '"');
        }
    });

    table.addEventListener('dragleave', function (e) {
        var row = e.target.closest ? e.target.closest('.explorer-folder-row') : null;
        if (row && !row.contains(e.relatedTarget)) row.classList.remove('drag-over');
    });

    table.addEventListener('drop', function (e) {
        // Отменяем дефолт браузера ВСЕГДА — иначе при сбое определения цели
        // страница перерисовывается и логи консоли затираются
        e.preventDefault();
        table.querySelectorAll('.drag-over').forEach(function (r) { r.classList.remove('drag-over'); });

        var row = findFolderRow(e);
        if (!row) {
            console.warn('[DnD] drop отменён: цель не является папкой (элемент: ' + (e.target ? e.target.tagName : '?') + ')');
            return;
        }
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

// Строка папки под курсором: по элементу события, а при сбое — по координатам курсора
function findFolderRow(e) {
    var row = e.target && e.target.closest ? e.target.closest('.explorer-folder-row') : null;
    if (row) return row;
    if (typeof e.clientX === 'number' && typeof e.clientY === 'number') {
        var el = document.elementFromPoint(e.clientX, e.clientY);
        return el && el.closest ? el.closest('.explorer-folder-row') : null;
    }
    return null;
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
        .then(function (r) {
            console.log('[Move] HTTP-статус: ' + r.status);
            return r.text().then(function (text) {
                console.log('[Move] тело ответа: ' + (text || '(пусто)').slice(0, 500));
                var data = null;
                try { data = JSON.parse(text); } catch (ex) { /* ответ не JSON */ }
                return { status: r.status, data: data };
            });
        })
        .then(function (res) {
            if (res.data && res.data.ok) {
                var msg = 'Перемещено документов: ' + res.data.moved;
                console.log('[Move] успешно: ' + msg + '. Страница будет обновлена...');
                rememberMoveResult(msg, false);
                // Раскрываем целевую папку — чтобы перемещённый документ был виден после перезагрузки
                if (targetFolderId) saveFolderState(targetFolderId, true);
                showToast(msg);
                setTimeout(function () { window.location.reload(); }, 500);
            } else {
                var err = (res.data && res.data.message) || ('Сервер вернул ошибку (HTTP ' + res.status + '). Перемещение НЕ выполнено.');
                console.error('[Move] неудачно: ' + err);
                rememberMoveResult(err, true);
                showToast(err);
                // Без перезагрузки — чтобы логи остались в консоли
            }
        })
        .catch(function (err) {
            console.error('[Move] ошибка запроса:', err);
            rememberMoveResult('Ошибка запроса при перемещении: ' + err, true);
            showToast('Ошибка перемещения — подробности в консоли');
        });
}

// Результат операции запоминается и показывается после перезагрузки (логи консоли не теряются)
function rememberMoveResult(msg, isError) {
    try {
        sessionStorage.setItem('lastMoveResult', JSON.stringify({ msg: msg, isError: !!isError, at: new Date().toLocaleTimeString() }));
    } catch (ex) { /* приватный режим */ }
}

function showLastMoveResult() {
    try {
        var last = JSON.parse(sessionStorage.getItem('lastMoveResult') || 'null');
        if (last && last.msg) {
            console.log('[Move] предыдущая операция (' + last.at + '): ' + last.msg);
            showToast(last.msg);
            sessionStorage.removeItem('lastMoveResult');
        }
    } catch (ex) { /* приватный режим */ }
}
