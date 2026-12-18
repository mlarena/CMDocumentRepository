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
    setTimeout(function () { dismissAlert(toast); }, 10000);
}

function createToastContainer() {
    const container = document.createElement('div');
    container.id = 'toast-container';
    container.style.cssText = 'position:fixed;top:20px;right:20px;z-index:9999;max-width:350px;';
    document.body.appendChild(container);
    return container;
}

// Плавное скрытие информационного сообщения (затухание + удаление)
function dismissAlert(el) {
    if (!el || el.getAttribute('data-dismissing') === '1') return;
    el.setAttribute('data-dismissing', '1');
    el.style.transition = 'opacity 0.6s ease';
    el.style.opacity = '0';
    setTimeout(function () { el.remove(); }, 700);
}

// Автоскрытие временных сообщений через 10 секунд: dismissible-алерты
// (TempData, toast) и явно помеченные data-auto-dismiss
function initAutoDismissAlerts() {
    document.querySelectorAll('.alert.alert-dismissible, .alert[data-auto-dismiss]').forEach(function (el) {
        setTimeout(function () { dismissAlert(el); }, 10000);
    });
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

// Сброс фильтров: очищает все поля формы и отправляет её
function resetFilters(form) {
    if (!form) return;
    form.querySelectorAll('input[type="text"], input[type="search"]').forEach(function (i) { i.value = ''; });
    form.querySelectorAll('select').forEach(function (s) { s.selectedIndex = 0; });
    form.querySelectorAll('.date-datetime, .date-date').forEach(function (i) {
        if (i._flatpickr) i._flatpickr.clear(); else i.value = '';
    });
    form.submit();
}

// ---- Управление видимостью колонок таблицы проводника (Document/MyDocuments) ----
// Значения по умолчанию: true — колонка видна, false — скрыта (новые поля скрыты по умолчанию)
var COLUMN_DEFAULTS = {
    number: true,
    type: true,
    category: true,
    version: true,
    status: true,
    valid: true,
    date: true,
    description: false,
    author: false,
    filesize: false,
    filename: false,
    access: true
};

function getVisibleColumns() {
    var merged = {};
    for (var key in COLUMN_DEFAULTS) merged[key] = COLUMN_DEFAULTS[key];
    try {
        var raw = localStorage.getItem('documentTableColumns');
        if (raw) {
            var saved = JSON.parse(raw);
            for (var k in saved) {
                if (k in merged) merged[k] = !!saved[k];
            }
        }
    } catch (e) { /* повреждённые данные — используем значения по умолчанию */ }
    return merged;
}

function applyColumnVisibility(cols) {
    var table = document.querySelector('.documents-table.explorer-table');
    if (!table) return;
    for (var key in cols) {
        var show = !!cols[key];
        table.querySelectorAll('.field-' + key).forEach(function (el) {
            el.classList.toggle('d-none', !show);
        });
        var cb = document.querySelector('.col-toggle[data-field="' + key + '"]');
        if (cb) cb.checked = show;
    }
}

function toggleColumn(key, show) {
    var cols = getVisibleColumns();
    cols[key] = !!show;
    try { localStorage.setItem('documentTableColumns', JSON.stringify(cols)); } catch (e) { }
    applyColumnVisibility(cols);
}

function initColumnToggles() {
    applyColumnVisibility(getVisibleColumns());
}
