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
