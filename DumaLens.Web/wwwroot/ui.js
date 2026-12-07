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
    var header = document.getElementById('app-header');
    var panelOpen = !!(header && header.classList.contains('nav-open'));
    document.querySelectorAll(dlDismissables).forEach(function (item) {
        // В открытой бургер-панели разделы стоят раскрытыми: клик по соседнему заголовку их не закрывает
        if (panelOpen && item.classList.contains('nav-group')) {
            return;
        }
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

// Бургер-панель шапки: приоритетное переполнение.
// Разделы есть и в строке, и в панели; при нехватке места скрипт по одному убирает их
// из строки с конца (Администрирование → … → слово бренда → Справочники) и показывает в панели.
// Бургер виден, только когда панель не пуста, — резкого переключения по ширине нет.
(function () {
    var observed = null;

    function header() { return document.getElementById('app-header'); }

    function groups(container) {
        return container
            ? Array.prototype.filter.call(container.children, function (el) {
                return el.classList && el.classList.contains('nav-group');
            })
            : [];
    }

    function parts() {
        var h = header();
        if (!h) {
            return null;
        }
        return {
            header: h,
            burger: h.querySelector('.nav-burger'),
            row: document.getElementById('nav-row'),
            panel: document.getElementById('nav-menu')
        };
    }

    function close() {
        var p = parts();
        if (!p || !p.burger) {
            return;
        }
        p.header.classList.remove('nav-open');
        p.burger.setAttribute('aria-expanded', 'false');
        p.burger.setAttribute('aria-label', 'Открыть меню');
        p.panel.querySelectorAll(':scope > details').forEach(function (group) {
            group.open = false;
        });
    }

    function setOpen(open, focus) {
        var p = parts();
        if (!p || !p.burger || p.burger.hidden) {
            return;
        }
        p.header.classList.toggle('nav-open', open);
        p.burger.setAttribute('aria-expanded', open ? 'true' : 'false');
        p.burger.setAttribute('aria-label', open ? 'Закрыть меню' : 'Открыть меню');
        p.panel.querySelectorAll(':scope > details').forEach(function (group) {
            group.open = open;
        });
        if (open && focus) {
            p.burger.focus();
        }
    }

    function fit() {
        var p = parts();
        if (!p || !p.burger || !p.row || !p.panel) {
            return;
        }
        var rowGroups = groups(p.row);
        var panelGroups = groups(p.panel);
        if (!rowGroups.length || rowGroups.length !== panelGroups.length) {
            return;
        }

        var hidden = 0;
        var compact = false;
        function apply() {
            rowGroups.forEach(function (group, i) {
                var moved = i >= rowGroups.length - hidden;
                group.hidden = moved;
                if (moved) {
                    group.open = false;
                }
            });
            panelGroups.forEach(function (group, i) {
                group.hidden = i < rowGroups.length - hidden;
            });
            p.burger.hidden = hidden === 0;
        }

        function needed() {
            var gap = parseFloat(window.getComputedStyle(p.row).columnGap) || 0;
            return rowGroups.filter(function (group) { return !group.hidden; }).reduce(function (sum, group, i) {
                return sum + group.getBoundingClientRect().width + (i ? gap : 0);
            }, 0);
        }

        // Полная строка — и постепенно убираем разделы, пока она не поместится.
        // Считаем сумму ширин: scrollWidth у flex-контейнера без overflow не видит переполнения.
        // Перед тем как убрать «Справочники» (последний раздел), прячем слово в бренде —
        // знак остаётся, и раздел держится в строке дольше.
        p.header.classList.remove('brand-compact');
        p.burger.hidden = true;
        rowGroups.forEach(function (group) { group.hidden = false; });
        apply();
        while (needed() > p.row.clientWidth + 1) {
            if (hidden < rowGroups.length - 1) {
                hidden++;
                apply();
                continue;
            }
            if (!compact) {
                compact = true;
                p.header.classList.add('brand-compact');
                apply();
                continue;
            }
            if (hidden < rowGroups.length) {
                hidden++;
                apply();
                continue;
            }
            break;
        }

        p.panel.hidden = hidden === 0;
        if (hidden === 0 && p.header.classList.contains('nav-open')) {
            close();
        }

        if (!observed && p.header) {
            observed = p.header;
            new MutationObserver(schedule).observe(p.header, { childList: true, subtree: true });
        }
    }

    function schedule() {
        fit();
    }

    // Вызывается из Blazor после перехода: панель не должна оставаться открытой
    window.dlNavClose = function () {
        setOpen(false, false);
    };

    document.addEventListener('click', function (event) {
        var p = parts();
        if (!p || !p.burger) {
            return;
        }
        if (p.burger.contains(event.target)) {
            setOpen(!p.header.classList.contains('nav-open'), true);
            return;
        }
        if (!p.header.contains(event.target)) {
            setOpen(false, false);
            return;
        }
        if (event.target.closest && event.target.closest('#app-header a')) {
            setOpen(false, false);
        }
    });

    document.addEventListener('keydown', function (event) {
        var p = parts();
        if (event.key === 'Escape' && p && p.header.classList.contains('nav-open')) {
            setOpen(false, false);
            p.burger.focus();
        }
    });

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', schedule);
    } else {
        schedule();
    }
    window.addEventListener('resize', schedule);
})();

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