// ---------- Дерево папок: состояние раскрытия (localStorage) ----------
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

function isFolderExpanded(folderId) {
    return getExpandedFolders().indexOf(folderId) !== -1;
}

// ---------- Проводник: раскрытие папок ----------
function toggleExplorerFolder(folderId) {
    // Состояние берём из localStorage — оно переживает перезагрузку страницы
    var expanded = !isFolderExpanded(folderId);
    saveFolderState(folderId, expanded);
    applyExplorerState();
}

// Видимость строк проводника: строка видна, если раскрыты все её папки-предки
function applyExplorerState() {
    var expanded = getExpandedFolders();
    document.querySelectorAll('.explorer-row').forEach(function (row) {
        var path = row.getAttribute('data-path') || '';
        var isFolder = row.classList.contains('explorer-folder-row');

        // Видимость строки
        if (!path) {
            row.style.display = '';
        } else {
            var segs = path.split('/').filter(Boolean);
            // строка папки: видна, если виден её родитель (все предки пути);
            // её содержимое (дети с более длинным путём) — только когда папка раскрыта
            var visible = segs.every(function (id) {
                return isFolder && id === segs[segs.length - 1] ? true : expanded.indexOf(id) !== -1;
            });
            row.style.display = visible ? '' : 'none';
        }

        // Иконка caret: раскрыта/свёрнута — по состоянию из localStorage
        if (isFolder) {
            var folderId = row.getAttribute('data-folder-id');
            var icon = row.querySelector('.folder-toggle i');
            if (icon) icon.className = expanded.indexOf(folderId) !== -1
                ? 'bi bi-caret-down-fill'
                : 'bi bi-caret-right-fill';
        }
    });
}

// ---------- Операции с папками ----------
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

// ---------- Права доступа к папке ----------
function openFolderPermissions(folderId) {
    var modalEl = document.getElementById('folderPermissionsModal');
    var content = document.getElementById('folderPermissionsContent');
    if (!modalEl || !content) return;
    var returnUrl = window.location.pathname + window.location.search;
    var url = '/Folder/Permissions?id=' + encodeURIComponent(folderId)
        + '&returnUrl=' + encodeURIComponent(returnUrl);
    fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
        .then(function (r) {
            if (!r.ok) throw new Error('load failed');
            return r.text();
        })
        .then(function (html) {
            content.innerHTML = html;
            if (window.bootstrap) bootstrap.Modal.getOrCreateInstance(modalEl).show();
        })
        .catch(function () {
            window.alert('Не удалось загрузить права доступа к папке');
        });
}

// Кнопка «Изменить» в таблице прав папки: заполняет форму в модальном окне
document.addEventListener('click', function (e) {
    var btn = e.target.closest('.folder-perm-edit');
    if (!btn) return;
    var container = document.getElementById('folderPermissionsContent');
    if (!container) return;
    var form = container.querySelector('#folderPermForm');
    if (!form) return;
    form.querySelector('[name="userId"]').value = btn.getAttribute('data-user-id');
    form.querySelector('#folderPermRead').checked = btn.getAttribute('data-can-read') === 'true';
    form.querySelector('#folderPermEdit').checked = btn.getAttribute('data-can-edit') === 'true';
    form.querySelector('#folderPermApprove').checked = btn.getAttribute('data-can-approve') === 'true';
    form.querySelector('#folderPermDelete').checked = btn.getAttribute('data-can-delete') === 'true';
    var submit = form.querySelector('#folderPermSubmitText');
    if (submit) submit.textContent = 'Сохранить';
});

// ---------- Выбор документов для массового перемещения ----------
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
    // Кнопка перемещения активна только при выборе хотя бы одного документа
    var btn = document.getElementById('move-selected-btn');
    if (btn) btn.disabled = count === 0;
}
