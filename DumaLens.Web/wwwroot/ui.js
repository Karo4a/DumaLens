// Вспомогательные функции интерфейса (тема — в theme.js)
window.dlScrollIntoView = function (id) {
    const element = document.getElementById(id);
    if (element) {
        element.scrollIntoView({ block: 'nearest' });
    }
};

// Прокрутка к элементу с выравниванием по центру (раскрытие формы внутри карточки)
window.dlScrollIntoViewCentered = function (id) {
    const element = document.getElementById(id);
    if (element) {
        element.scrollIntoView({ block: 'center' });
    }
};

// Позиция прокрутки: возвращается к тому же месту после перерисовки выдачи
window.dlGetScrollY = function () {
    return window.scrollY;
};

window.dlSetScrollY = function (value) {
    window.scrollTo(0, value);
};

// Прокрутка к началу списка результатов (пагинация)
window.dlScrollToAnchor = function (id) {
    const element = document.getElementById(id);
    if (element) {
        element.scrollIntoView({ block: 'start' });
    }
};

// Замер блока перед свёртыванием: попал ли блок выше вьюпорта
window.dlBlockBottom = function (id) {
    const element = document.getElementById(id);
    return element ? element.getBoundingClientRect().bottom : 0;
};

window.dlBlockHeight = function (id) {
    const element = document.getElementById(id);
    return element ? element.offsetHeight : 0;
};

// Компенсация прыжка после свёртывания: контент выше стал ниже, прокручиваем на дельту
window.dlCollapseDelta = function (id, heightBefore, scrollBefore) {
    const element = document.getElementById(id);
    if (!element) {
        return;
    }
    const delta = heightBefore - element.offsetHeight;
    if (delta <= 0) {
        return;
    }
    // Целевая позиция, а не приращение: браузер мог сам скомпенсировать (scroll anchoring)
    const target = Math.max(0, scrollBefore - delta);
    if (Math.abs(window.scrollY - target) > 2) {
        window.scrollTo(0, target);
    }
};

// Выделение текста в поле при открытии списка: первый ввод заменяет подпись, а не дописывает её
window.dlSelectText = function (element) {
    if (element && typeof element.select === 'function') {
        element.select();
    }
};

// Закрытие выпадающих меню (шапка, «В коллекцию») по клику вне и Esc
var dlDismissables = 'details.nav-dropdown[open], details.collection-add[open], details.icon-menu[open]';

document.addEventListener('click', function (event) {
    document.querySelectorAll(dlDismissables).forEach(function (item) {
        if (!item.contains(event.target)) {
            item.open = false;
        }
    });
});

document.addEventListener('keydown', function (event) {
    if (event.key === 'Escape') {
        document.querySelectorAll(dlDismissables).forEach(function (item) {
            item.open = false;
        });
    }
});

// Закрытие меню «В коллекцию» после выбора (сообщение остаётся рядом с кнопкой)
window.dlCloseCollectionMenus = function () {
    document.querySelectorAll('details.collection-add[open]').forEach(function (item) {
        item.open = false;
    });
};

// После выбора пункта меню закрываем его (навигация Blazor без перезагрузки)
document.addEventListener('click', function (event) {
    const target = event.target;
    if (!target || !target.closest) {
        return;
    }
    const item = target.closest('.nav-dropdown-menu a, .nav-dropdown-menu button, .icon-menu-list button');
    if (item) {
        const details = item.closest('details');
        if (details) {
            details.open = false;
        }
    }
});

// Фокус на элемент по селектору (возврат фокуса после закрытия модального окна)
window.dlFocus = function (selector) {
    const element = document.querySelector(selector);
    if (element && typeof element.focus === 'function') {
        element.focus();
    }
};

// Обновление адреса без навигации (фильтры в URL)
window.dlReplaceUrl = function (url) {
    window.history.replaceState(null, '', url);
};

// Скачивание файла, полученного Blazor-сервером (экспорт CSV/JSON)
window.dlDownloadFile = function (fileName, contentType, base64) {
    const binary = atob(base64);
    const bytes = new Uint8Array(binary.length);
    for (let i = 0; i < binary.length; i++) {
        bytes[i] = binary.charCodeAt(i);
    }
    const blob = new Blob([bytes], { type: contentType || 'application/octet-stream' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName || 'export';
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
};