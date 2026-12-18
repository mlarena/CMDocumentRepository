// Инициализация (общие модули: theme.js, ui.js, explorer.js, dnd.js)
document.addEventListener('DOMContentLoaded', function() {
    initTheme();
    initSize();
    initDatePickers();
    initSearchAutocomplete();
    initAutoDismissAlerts();
    applyAccessColumn(localStorage.getItem('showAccessColumns') !== 'false');
    initColumnToggles();
    applyExplorerState();
    initExplorerDnd();
    showLastMoveResult();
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
