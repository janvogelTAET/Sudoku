// Kleine Helfer, die aus Blazor (C#) aufgerufen werden.
window.sudokuInterop = {
    // Lokales Datum des Geräts als JJJJ-MM-TT.
    localDate: function () {
        var d = new Date();
        var pad = function (n) { return (n < 10 ? '0' : '') + n; };
        return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate());
    },

    getTheme: function () {
        return document.documentElement.getAttribute('data-theme') || 'light';
    },

    // Setzt das Theme und merkt es sich. Das Anfangs-Theme setzt ein Skript in index.html.
    setTheme: function (theme) {
        document.documentElement.setAttribute('data-theme', theme);
        try { localStorage.setItem('sudoku.theme', theme); } catch (e) { }
        var meta = document.querySelector('meta[name="theme-color"]');
        if (meta) meta.setAttribute('content', theme === 'dark' ? '#1b1b30' : '#6d83f2');
    },

    // Teilen-Dialog des Systems (iPhone: WhatsApp & Co.). Ohne navigator.share wird in die Zwischenablage kopiert.
    // Ergebnis: 'shared' | 'copied' | 'cancelled' | 'failed'
    shareText: async function (title, text) {
        if (navigator.share) {
            try {
                await navigator.share({ title: title, text: text });
                return 'shared';
            } catch (e) {
                if (e && e.name === 'AbortError') return 'cancelled';
                // sonst: Zwischenablage versuchen
            }
        }
        return (await sudokuInterop.copyText(text)) ? 'copied' : 'failed';
    },

    copyText: async function (text) {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch (e) { }
        try {
            var area = document.createElement('textarea');
            area.value = text;
            area.style.position = 'fixed';
            area.style.opacity = '0';
            document.body.appendChild(area);
            area.select();
            var ok = document.execCommand('copy');
            document.body.removeChild(area);
            return ok;
        } catch (e) { return false; }
    },

    // Text aus der Zwischenablage (iPhone fragt kurz "Einfügen?"); null, wenn nicht erlaubt.
    readClipboard: async function () {
        try { return await navigator.clipboard.readText(); } catch (e) { return null; }
    },

    // iPhone: Die Bildschirmtastatur schiebt feste Leisten nicht mit nach oben, sondern liegt darüber.
    // Solange ein Textfeld Fokus hat, bekommt <body> die Klasse "kb-open" (Tab-Leiste weg), und
    // --vvh hält die sichtbare Höhe, damit Liste und Dialoge nicht unter der Tastatur verschwinden.
    watchKeyboard: function () {
        var body = document.body, root = document.documentElement, vv = window.visualViewport;
        var isField = function (el) {
            return !!el && (el.tagName === 'TEXTAREA' ||
                (el.tagName === 'INPUT' && !/^(checkbox|radio|button|submit|range|file|color)$/.test(el.type)));
        };
        var measure = function () {
            root.style.setProperty('--vvh', (vv ? vv.height : window.innerHeight) + 'px');
        };

        document.addEventListener('focusin', function (e) {
            if (!isField(e.target)) return;
            measure();
            body.classList.add('kb-open');
        });
        document.addEventListener('focusout', function () {
            // Wechselt der Fokus von einem Feld zum nächsten, soll die Leiste nicht aufblitzen.
            setTimeout(function () {
                if (!isField(document.activeElement)) body.classList.remove('kb-open');
            }, 60);
        });
        if (vv) vv.addEventListener('resize', measure);
    },

    // Wischen auf Listenzeilen (.shop-item > .row-front): nach links zeigt "Löschen", ganz durchwischen
    // löscht (ruft OnSwipeDelete(id) auf). Läuft komplett in JS, damit es flüssig bleibt; die Richtung
    // wird nach ca. 10 px festgelegt, senkrechtes Scrollen (touch-action: pan-y) bleibt dem Browser.
    initSwipe: function (dotNetRef) {
        var OPEN = 96, LOCK = 10, FULL = 0.5;
        var drag = null, opened = null;

        function slide(front, x, animate) {
            front.style.transition = animate ? 'transform .2s ease' : 'none';
            front.style.transform = x === 0 ? '' : 'translateX(' + x + 'px)';
        }
        function closeOpened() {
            if (opened) slide(opened, 0, true);
            opened = null;
        }

        document.addEventListener('pointerdown', function (e) {
            var front = e.target.closest ? e.target.closest('.row-front') : null;
            if (opened && opened !== front) closeOpened();
            if (!front || (e.pointerType === 'mouse' && e.button !== 0)) return;
            drag = {
                front: front, id: e.pointerId, x: e.clientX, y: e.clientY,
                base: front === opened ? -OPEN : 0, width: front.offsetWidth, mode: null, current: 0
            };
        });

        document.addEventListener('pointermove', function (e) {
            if (!drag || e.pointerId !== drag.id) return;
            var dx = e.clientX - drag.x, dy = e.clientY - drag.y;
            if (!drag.mode) {
                if (Math.abs(dx) < LOCK && Math.abs(dy) < LOCK) return;
                if (Math.abs(dy) > Math.abs(dx)) { drag = null; return; }     // senkrecht: Scrollen
                drag.mode = 'swipe';
                try { drag.front.setPointerCapture(e.pointerId); } catch (err) { }
            }
            drag.current = Math.max(-drag.width, Math.min(0, drag.base + dx));
            slide(drag.front, drag.current, false);
        });

        function finish(e) {
            if (!drag || e.pointerId !== drag.id) return;
            var d = drag;
            drag = null;
            if (d.mode !== 'swipe') return;

            // Das "click" nach dem Loslassen soll keine Zeile abhaken oder öffnen.
            var swallow = function (ev) { ev.stopPropagation(); ev.preventDefault(); };
            window.addEventListener('click', swallow, true);
            setTimeout(function () { window.removeEventListener('click', swallow, true); }, 80);

            if (e.type === 'pointercancel') { slide(d.front, d.base, true); return; }
            if (d.current < -d.width * FULL) {
                slide(d.front, -d.width, true);
                var id = d.front.parentNode.getAttribute('data-id');
                setTimeout(function () { dotNetRef.invokeMethodAsync('OnSwipeDelete', id); }, 180);
            } else if (d.current < -OPEN / 2) {
                slide(d.front, -OPEN, true);
                opened = d.front;
            } else {
                slide(d.front, 0, true);
                if (opened === d.front) opened = null;
            }
        }
        document.addEventListener('pointerup', finish);
        document.addEventListener('pointercancel', finish);
    },

    // Setzt den Text eines Eingabefelds und behält den Fokus (die Tastatur bleibt offen).
    setValue: function (el, value) {
        if (!el) return;
        el.value = value;
        el.focus();
    },

    // Scrollt das erste Element zum Selektor sanft ins Bild (z. B. der gerade hinzugefügte Artikel).
    scrollIntoView: function (selector) {
        var el = document.querySelector(selector);
        if (el) el.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
    },

    // Meldet an C#, wenn die App in den Hintergrund geht bzw. wieder sichtbar wird.
    onVisibilityChange: function (dotNetRef) {
        document.addEventListener('visibilitychange', function () {
            dotNetRef.invokeMethodAsync('OnVisibilityChanged', document.hidden);
        });
    },

    // iPhone/iPad im normalen Safari-Tab (also NICHT als installierte App)?
    // Nur dort ergibt der Hinweis "Zum Home-Bildschirm" Sinn.
    isIosBrowserTab: function () {
        var ua = navigator.userAgent;
        var ios = /iPad|iPhone|iPod/.test(ua) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
        var otherBrowser = /CriOS|FxiOS|EdgiOS|OPiOS/.test(ua);
        var standalone = navigator.standalone === true ||
            (window.matchMedia && window.matchMedia('(display-mode: standalone)').matches);
        return ios && !otherBrowser && !standalone;
    },

    // Registriert den Service Worker und blendet einen Hinweis ein, sobald eine neue Version
    // bereitsteht ("waiting"). Antippen -> SKIP_WAITING an den Worker -> Seite neu laden.
    registerServiceWorker: function (script) {
        if (!('serviceWorker' in navigator)) return;

        var requested = false, reloading = false;
        navigator.serviceWorker.addEventListener('controllerchange', function () {
            if (!requested || reloading) return;
            reloading = true;
            location.reload();
        });

        function offerUpdate(worker) {
            sudokuInterop.showBanner('update-banner', 'Neue Version verfügbar – tippen zum Aktualisieren', function () {
                requested = true;
                worker.postMessage('SKIP_WAITING');
            });
        }

        navigator.serviceWorker.register(script).then(function (reg) {
            // Es gibt nur ein Update, wenn die Seite schon von einem Worker kontrolliert wird.
            if (reg.waiting && navigator.serviceWorker.controller) offerUpdate(reg.waiting);

            reg.addEventListener('updatefound', function () {
                var installing = reg.installing;
                if (!installing) return;
                installing.addEventListener('statechange', function () {
                    if (installing.state === 'installed' && navigator.serviceWorker.controller)
                        offerUpdate(installing);
                });
            });

            // Eine offen gelassene App (iPhone) soll auch ohne Neustart nach Updates schauen.
            document.addEventListener('visibilitychange', function () {
                if (!document.hidden) reg.update().catch(function () { });
            });
        }).catch(function () { });
    },

    // Kleiner Hinweis-Balken oben (Update). Tippen ruft onTap auf.
    showBanner: function (id, text, onTap) {
        if (document.getElementById(id)) return;
        var banner = document.createElement('button');
        banner.id = id;
        banner.className = 'top-banner';
        banner.textContent = text;
        banner.addEventListener('click', function () {
            banner.disabled = true;
            onTap();
        });
        document.body.appendChild(banner);
    }
};

sudokuInterop.watchKeyboard();
