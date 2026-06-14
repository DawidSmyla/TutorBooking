(function () {
    const sidebar = document.getElementById('sidebar');

    function isDesktop() {
        return window.matchMedia('(min-width: 861px)').matches;
    }

    const sidebarStorageKey = 'tutorBookingSidebarClosed';

    function syncSidebarDefault() {
        if (!sidebar) return;
        if (isDesktop()) {
            sidebar.classList.remove('open');
            const shouldBeClosed = localStorage.getItem(sidebarStorageKey) === 'true';
            sidebar.classList.toggle('closed', shouldBeClosed);
            document.body.classList.toggle('sidebar-closed', shouldBeClosed);
        } else {
            sidebar.classList.remove('closed');
            sidebar.classList.remove('open');
            document.body.classList.remove('sidebar-closed');
        }
    }

    document.querySelectorAll('[data-sidebar-toggle]').forEach(button => {
        button.addEventListener('click', () => {
            if (!sidebar) return;

            if (isDesktop()) {
                const nextClosed = !sidebar.classList.contains('closed');
                sidebar.classList.toggle('closed', nextClosed);
                document.body.classList.toggle('sidebar-closed', nextClosed);
                localStorage.setItem(sidebarStorageKey, String(nextClosed));
            } else {
                sidebar.classList.toggle('open');
            }
        });
    });

    syncSidebarDefault();
    window.addEventListener('resize', syncSidebarDefault);

    function initializeCalendarPersistence() {
        const calendarBoard = document.querySelector('[data-current-week]');
        if (calendarBoard?.dataset.currentWeek) {
            localStorage.setItem('tutorBookingCalendarWeek', calendarBoard.dataset.currentWeek);
        }

        document.querySelectorAll('.js-calendar-mode').forEach(link => {
            const savedWeek = localStorage.getItem('tutorBookingCalendarWeek');
            if (!savedWeek) return;
            const url = new URL(link.href, window.location.origin);
            url.searchParams.set('weekStart', savedWeek);
            link.href = url.toString();
        });
    }

    initializeCalendarPersistence();

    const modal = document.getElementById('app-modal');
    const modalContent = document.getElementById('modal-content');

    function closeModal() {
        if (!modal) return;
        modal.classList.remove('open');
        modal.setAttribute('aria-hidden', 'true');
        if (modalContent) modalContent.innerHTML = '';
    }

    async function openModal(url) {
        if (!modal || !modalContent || !url) return;
        modalContent.innerHTML = '<p class="muted">Ładowanie...</p>';
        modal.classList.add('open');
        modal.setAttribute('aria-hidden', 'false');

        const response = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
        if (!response.ok) {
            modalContent.innerHTML = '<p>Nie udało się pobrać szczegółów.</p>';
            return;
        }

        modalContent.innerHTML = await response.text();
        initializeSlotLoaders(modalContent);
        enableSimpleFormValidation(modalContent);
        initializeLiveMaxLength(modalContent);
        initializeSymbolUpload(modalContent);
        initializeTutorPhotoUpload(modalContent);
    }

    document.addEventListener('click', event => {


        const exportCsv = event.target.closest('[data-export-csv]');
        if (exportCsv) {
            const baseUrl = exportCsv.dataset.exportCsv || exportCsv.getAttribute('href');
            const current = new URL(window.location.href);
            const exportUrl = new URL(baseUrl, window.location.origin);
            ['search', 'status', 'dateFrom', 'dateTo'].forEach(key => {
                const value = current.searchParams.get(key);
                if (value) exportUrl.searchParams.set(key, value);
            });
            exportCsv.href = exportUrl.toString();
        }

        const sidebarToggle = event.target.closest('[data-sidebar-toggle]');
        if (!isDesktop() && sidebar?.classList.contains('open') && !event.target.closest('#sidebar') && !sidebarToggle) {
            sidebar.classList.remove('open');
        }

        const actionToggle = event.target.closest('[data-action-menu-toggle]');
        if (actionToggle) {
            event.preventDefault();
            const menu = actionToggle.closest('.table-actions')?.querySelector('.action-menu');
            if (menu) {
                showActionMenu(menu);
            }
        } else if (!event.target.closest('.action-menu')) {
            document.querySelectorAll('.action-menu.open').forEach(menu => {
                menu.classList.remove('open', 'floating');
                menu.removeAttribute('style');
            });
        }

        const deleteButton = event.target.closest('[data-confirm-delete]');
        if (deleteButton) {
            event.preventDefault();
            const form = deleteButton.closest('form');
            showConfirm('Czy na pewno chcesz trwale usunąć ten wpis?', 'Tak, usuń', () => {
                if (form) form.submit();
            });
        }

        const calendarWeekLink = event.target.closest('[data-calendar-week]');
        if (calendarWeekLink) {
            localStorage.setItem('tutorBookingCalendarWeek', calendarWeekLink.dataset.calendarWeek);
        }
        const opener = event.target.closest('[data-modal-url]');
        if (opener) {
            event.preventDefault();
            openModal(opener.dataset.modalUrl);
        }

        if (event.target.closest('[data-modal-close]')) {
            closeModal();
        }

        const cancelButton = event.target.closest('[data-confirm-cancel]');
        if (cancelButton) {
            const formId = cancelButton.dataset.formId;
            showConfirm('Czy na pewno chcesz anulować tę rezerwację?<br><strong class="danger-text">Tej operacji nie można cofnąć!</strong>', 'Tak, anuluj', () => {
                const form = document.getElementById(formId);
                if (form) form.submit();
            });
        }

        const noteButton = event.target.closest('[data-note-full]');
        if (noteButton) {
            event.preventDefault();
            showInfoModal('Notatka', `<p class="note-full">${escapeHtml(noteButton.dataset.noteFull || '')}</p>`);
        }

        const rejectButton = event.target.closest('[data-confirm-reject]');
        if (rejectButton) {
            event.preventDefault();
            const form = rejectButton.closest('form');
            showTextConfirm(
                'Odrzucenie rezerwacji',
                'Podaj uzasadnienie odrzucenia. Będzie ono widoczne dla użytkownika jako notatka.',
                'Uzasadnienie odrzucenia',
                'Odrzuć',
                value => {
                    const input = document.createElement('input');
                    input.type = 'hidden';
                    input.name = 'rejectionReason';
                    input.value = value;
                    form.appendChild(input);
                    form.submit();
                });
        }

        const calendarEvent = event.target.closest('[data-calendar-event]');
        if (calendarEvent) {
            const reserveUrl = calendarEvent.dataset.reserveUrl;
            const editUrl = calendarEvent.dataset.editUrl;
            const deleteUrl = calendarEvent.dataset.deleteUrl;
            const isUserCalendar = calendarEvent.dataset.userCalendar === 'true';

            let actions;
            if (isUserCalendar) {
                const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value || '';
                actions = reserveUrl
                    ? `<form method="post" action="/Services/CreateReservation" class="compact-form">
                            <input type="hidden" name="__RequestVerificationToken" value="${escapeHtml(token)}" />
                            <input type="hidden" name="ServiceId" value="${escapeHtml(calendarEvent.dataset.serviceId || '')}" />
                            <input type="hidden" name="SelectedAvailabilityId" value="${escapeHtml(calendarEvent.dataset.availabilityId || '')}" />
                            <button class="btn-primary" type="submit">Zarezerwuj termin</button>
                       </form>`
                    : '<span class="muted">Ten termin nie jest dostępny do rezerwacji.</span>';
            } else {
                actions = `
                    ${reserveUrl ? `<a class="btn-primary" href="${reserveUrl}">Zarezerwuj termin</a>` : '<span class="muted">Tego terminu nie można zarezerwować.</span>'}
                    <a class="btn-secondary" href="${editUrl}">Edytuj termin</a>
                    <a class="btn-danger" href="${deleteUrl}">Usuń termin</a>
                `;
            }

            showInfoModal(
                calendarEvent.dataset.title,
                `<p><strong>${calendarEvent.dataset.service}</strong></p>
                 <p>${calendarEvent.dataset.time}</p>
                 <p>Status: ${calendarEvent.dataset.status}</p>
                 <div class="button-row" style="justify-content:center">${actions}</div>`
            );
        }

        const logoutToggle = event.target.closest('[data-logout-toggle]');
        if (logoutToggle) {
            const popover = logoutToggle.closest('.logout-menu')?.querySelector('[data-logout-popover]');
            if (popover) popover.classList.toggle('open');
        } else if (!event.target.closest('.logout-menu')) {
            document.querySelectorAll('[data-logout-popover].open').forEach(p => p.classList.remove('open'));
            document.querySelectorAll('.action-menu.open').forEach(menu => { menu.classList.remove('open', 'floating'); menu.removeAttribute('style'); });
        }

        if (event.target.closest('[data-logout-close]')) {
            event.target.closest('[data-logout-popover]')?.classList.remove('open');
        }
    });

    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') {
            closeModal();
            document.querySelectorAll('[data-logout-popover].open').forEach(p => p.classList.remove('open'));
            document.querySelectorAll('.action-menu.open').forEach(menu => { menu.classList.remove('open', 'floating'); menu.removeAttribute('style'); });
        }
    });

    function initializeAutoFilters(root) {
        const scope = root || document;
        scope.querySelectorAll('form[data-auto-filter]').forEach(form => {
            const submitFilter = debounce(async () => {
                const url = new URL(form.action || window.location.href, window.location.origin);
                const data = new FormData(form);

                for (const [key, value] of data.entries()) {
                    if (value) {
                        url.searchParams.set(key, value);
                    } else {
                        url.searchParams.delete(key);
                    }
                }

                const results = form.parentElement?.querySelector('[data-filter-results]');
                if (!results) {
                    form.submit();
                    return;
                }

                results.style.opacity = '.55';
                const response = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
                const html = await response.text();
                const doc = new DOMParser().parseFromString(html, 'text/html');
                const nextResults = doc.querySelector('[data-filter-results]');

                if (nextResults) {
                    results.innerHTML = nextResults.innerHTML;
                    history.replaceState(null, '', url);
                    initializeAutoFilters(results);
                } else {
                    form.submit();
                }

                results.style.opacity = '1';
            }, 250);

            form.querySelectorAll('select').forEach(select => select.addEventListener('change', submitFilter));
            form.querySelectorAll('input[type="search"], input[name="search"]').forEach(input => input.addEventListener('input', submitFilter));
            form.querySelectorAll('input[type="date"]').forEach(input => input.addEventListener('change', submitFilter));
        });
    }

    function initializeAdminReservationCreator(root) {
        const scope = root || document;
        const serviceSelect = scope.querySelector('[data-admin-service-select]');
        const slotSelect = scope.querySelector('[data-admin-slot-select]');
        if (!serviceSelect || !slotSelect) return;

        async function loadAdminSlots() {
            const serviceId = serviceSelect.value;
            slotSelect.innerHTML = '<option value="">Ładowanie terminów...</option>';

            if (!serviceId) {
                slotSelect.innerHTML = '<option value="">Najpierw wybierz usługę</option>';
                return;
            }

            const response = await fetch(`/Services/AvailableSlots?serviceId=${encodeURIComponent(serviceId)}`);
            const slots = await response.json();

            if (!slots.length) {
                slotSelect.innerHTML = '<option value="">Brak wolnych terminów dla tej usługi</option>';
                return;
            }

            slotSelect.innerHTML = '<option value="">Wybierz termin</option>' + slots
                .map(slot => `<option value="${slot.id}">${slot.label}</option>`)
                .join('');
        }

        serviceSelect.addEventListener('change', loadAdminSlots);
    }

    function initializeCalendar() {
        document.querySelectorAll('[data-calendar-url]').forEach(async board => {
            board.innerHTML = '<p class="muted">Ładowanie kalendarza...</p>';

            try {
                const response = await fetch(board.dataset.calendarUrl, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
                if (!response.ok) {
                    board.innerHTML = '<p class="empty-state">Nie udało się pobrać terminów do kalendarza.</p>';
                    return;
                }

                const events = await response.json();
                const params = new URL(board.dataset.calendarUrl, window.location.origin).searchParams;
                const mode = (params.get('calendarMode') || board.dataset.calendarMode || 'workweek').toLowerCase();
                const startRaw = params.get('weekStart') || new Date().toISOString().slice(0, 10);
                const periodStart = new Date(`${startRaw}T00:00:00`);

                if (mode === 'day') {
                    renderAdminDayCalendar(board, events, periodStart);
                    return;
                }

                const length = mode === 'weekend' ? 2 : mode === 'week' ? 7 : 5;
                const offset = mode === 'weekend' ? 5 : 0;
                const days = Array.from({ length }, (_, index) => {
                    const date = new Date(periodStart);
                    date.setDate(periodStart.getDate() + offset + index);
                    return date;
                });

                const gridClass = length === 7 ? 'week-calendar-grid days-7' : length === 2 ? 'week-calendar-grid days-2' : 'week-calendar-grid';
                const dayHtml = days.map(day => {
                    const sameDayEvents = events.filter(event => {
                        const start = new Date(event.startAt || event.StartAt);
                        return start.toDateString() === day.toDateString();
                    });

                    const bodyHtml = sameDayEvents.length
                        ? renderCalendarDayEvents(sameDayEvents, mode === 'weekend')
                        : '<p class="muted small">Brak terminów</p>';

                    return `
                        <section class="calendar-day">
                            <div class="calendar-day-head">
                                <strong>${day.toLocaleDateString('pl-PL', { weekday: 'long' })}</strong>
                                <span>${day.toLocaleDateString('pl-PL', { day: '2-digit', month: '2-digit' })}</span>
                            </div>
                            <div class="calendar-day-body ${mode === 'weekend' ? 'weekend-parallel-body' : ''}">
                                ${bodyHtml}
                            </div>
                        </section>`;
                }).join('');

                board.innerHTML = `<div class="${gridClass}">${dayHtml}</div>`;

                if (!events.length) {
                    board.insertAdjacentHTML('afterbegin', '<p class="empty-state">Nie ma żadnych terminów do wyświetlenia w tym zakresie.</p>');
                }
            } catch {
                board.innerHTML = '<p class="empty-state">Nie udało się załadować kalendarza. Spróbuj ponownie później.</p>';
            }
        });
    }


    function renderCalendarDayEvents(events, groupParallel) {
        const sorted = [...events].sort((a, b) => new Date(a.startAt || a.StartAt) - new Date(b.startAt || b.StartAt));

        if (!groupParallel) {
            return sorted.map(renderCalendarEvent).join('');
        }

        const groups = new Map();
        sorted.forEach(event => {
            const start = new Date(event.startAt || event.StartAt);
            const key = start.toTimeString().slice(0, 5);
            if (!groups.has(key)) groups.set(key, []);
            groups.get(key).push(event);
        });

        return Array.from(groups.values()).map(group => {
            if (group.length === 1) {
                return renderCalendarEvent(group[0]);
            }

            return `<div class="calendar-parallel-row" style="--parallel-count:${group.length}">
                ${group.map(renderCalendarEvent).join('')}
            </div>`;
        }).join('');
    }

    function renderAdminDayCalendar(board, events, day) {
        const hours = Array.from({ length: 9 }, (_, index) => 12 + index);
        const groups = new Map();

        events.forEach(event => {
            const start = new Date(event.startAt || event.StartAt);
            const key = start.toTimeString().slice(0, 5);
            if (!groups.has(key)) groups.set(key, []);
            groups.get(key).push(event);
        });

        const rows = hours.map(hour => {
            const timeKey = `${String(hour).padStart(2, '0')}:00`;
            const rowEvents = [...events]
                .filter(event => {
                    const start = new Date(event.startAt || event.StartAt);
                    return start.getHours() === hour;
                })
                .sort((a, b) => new Date(a.startAt || a.StartAt) - new Date(b.startAt || b.StartAt));

            return `
                <section class="admin-day-row">
                    <div class="admin-day-hour">${timeKey}</div>
                    <div class="admin-day-events ${rowEvents.length > 1 ? 'parallel' : ''}">
                        ${rowEvents.length ? rowEvents.map(renderCalendarEvent).join('') : '<span class="muted small">Brak terminów</span>'}
                    </div>
                </section>`;
        }).join('');

        board.innerHTML = `
            <div class="admin-day-calendar">
                <div class="admin-day-title">${day.toLocaleDateString('pl-PL', { weekday: 'long' })}</div>
                ${rows}
            </div>`;

        if (!events.length) {
            board.insertAdjacentHTML('afterbegin', '<p class="empty-state">Nie ma żadnych terminów do wyświetlenia w tym dniu.</p>');
        }
    }

    function renderCalendarEvent(event) {
        const start = new Date(event.startAt || event.StartAt);
        const end = new Date(event.endAt || event.EndAt);
        const booked = event.isBooked ?? event.IsBooked;
        const active = event.isActive ?? event.IsActive;
        const canReserve = event.canReserve ?? event.CanReserve;
        const isMine = event.isMine ?? event.IsMine;
        const isUserCalendar = event.isUserCalendar ?? event.IsUserCalendar;
        const title = event.title || event.Title;
        const serviceName = event.serviceName || event.ServiceName;
        const reserveUrl = event.reserveUrl || event.ReserveUrl || (canReserve ? '/Services/CreateReservation' : '');
        const editUrl = event.editUrl || event.EditUrl || '';
        const deleteUrl = event.deleteUrl || event.DeleteUrl || '';
        const serviceId = event.serviceId || event.ServiceId || '';
        const availabilityId = event.availabilityId || event.AvailabilityId || event.id || event.Id || '';
        const status = isUserCalendar
            ? (isMine ? 'Mój termin' : canReserve ? 'Wolny' : 'Niedostępny')
            : (!active ? 'Nieaktywny' : booked ? 'Zarezerwowany' : 'Wolny');

        const statusClass = isUserCalendar
            ? (isMine ? 'is-mine' : canReserve ? 'is-free' : 'is-inactive')
            : (!active ? 'is-inactive' : booked ? 'is-booked' : 'is-free');

        return `
            <article class="calendar-event ${statusClass}" data-calendar-event
                data-title="${escapeHtml(title)}"
                data-service="${escapeHtml(serviceName || '')}"
                data-status="${status}"
                data-time="${start.toLocaleTimeString('pl-PL', { hour: '2-digit', minute: '2-digit' })}–${end.toLocaleTimeString('pl-PL', { hour: '2-digit', minute: '2-digit' })}"
                data-reserve-url="${canReserve ? reserveUrl : ''}"
                data-edit-url="${editUrl}"
                data-delete-url="${deleteUrl}"
                data-service-id="${escapeHtml(String(serviceId))}"
                data-availability-id="${escapeHtml(String(availabilityId))}"
                data-user-calendar="${isUserCalendar ? 'true' : 'false'}">
                <span class="badge">${status}</span>
                <strong>${escapeHtml(title)}</strong>
                <span>${start.toLocaleTimeString('pl-PL', { hour: '2-digit', minute: '2-digit' })}–${end.toLocaleTimeString('pl-PL', { hour: '2-digit', minute: '2-digit' })}</span>
            </article>`;
    }


function initializeSlotLoaders(root) {
        root.querySelectorAll('.js-slots').forEach(async container => {
            const dateInput = root.querySelector('.js-slot-date');
            const baseUrl = container.dataset.url;
            const pageSize = parseInt(container.dataset.pageSize || '5', 10);
            let visibleCount = pageSize;
            let currentSlots = [];

            function renderSlots() {
                if (!currentSlots.length) {
                    container.innerHTML = '<p class="muted">Brak wolnych terminów dla wybranej daty.</p>';
                    return;
                }

                const visible = currentSlots.slice(0, visibleCount);
                container.innerHTML = visible.map(slot => `
                    <label class="slot-option">
                        <input type="radio" name="SelectedAvailabilityId" value="${slot.id}" required />
                        <span>${slot.label}</span>
                    </label>
                `).join('');

                if (visibleCount < currentSlots.length) {
                    const more = document.createElement('button');
                    more.type = 'button';
                    more.className = 'show-more-slots';
                    more.textContent = '↓ Pokaż więcej terminów';
                    more.addEventListener('click', () => {
                        visibleCount += pageSize;
                        renderSlots();
                    });
                    container.appendChild(more);
                }
            }

            async function loadSlots() {
                const url = new URL(baseUrl, window.location.origin);
                if (dateInput && dateInput.value) {
                    url.searchParams.set('date', dateInput.value);
                }

                visibleCount = pageSize;
                container.innerHTML = '<p class="muted">Ładowanie terminów...</p>';
                const response = await fetch(url);
                currentSlots = await response.json();
                renderSlots();
            }

            if (dateInput) dateInput.addEventListener('change', loadSlots);
            await loadSlots();
        });
    }

    function showConfirm(message, yesLabel, onConfirm) {
        const layer = document.createElement('div');
        layer.className = 'modal-layer open';
        layer.innerHTML = `
            <div class="modal-backdrop"></div>
            <section class="modal-card narrow center">
                <h2>Potwierdzenie</h2>
                <p>${message}</p>
                <div class="button-row" style="justify-content:center">
                    <button class="btn-danger" type="button" data-yes>${yesLabel}</button>
                    <button class="btn-secondary" type="button" data-no>Nie</button>
                </div>
            </section>`;
        document.body.appendChild(layer);
        layer.querySelector('[data-no]').addEventListener('click', () => layer.remove());
        layer.querySelector('[data-yes]').addEventListener('click', () => {
            layer.remove();
            onConfirm();
        });
    }

    function showTextConfirm(title, message, placeholder, yesLabel, onConfirm) {
        const layer = document.createElement('div');
        layer.className = 'modal-layer open';
        layer.innerHTML = `
            <div class="modal-backdrop"></div>
            <section class="modal-card narrow center">
                <h2>${escapeHtml(title)}</h2>
                <p>${escapeHtml(message)}</p>
                <textarea class="reject-reason-input" maxlength="500" placeholder="${escapeHtml(placeholder)}"></textarea>
                <p class="field-validation" data-error style="display:none">Uzasadnienie jest wymagane.</p>
                <div class="button-row" style="justify-content:center">
                    <button class="btn-danger" type="button" data-yes>${escapeHtml(yesLabel)}</button>
                    <button class="btn-secondary" type="button" data-no>Anuluj</button>
                </div>
            </section>`;
        document.body.appendChild(layer);
        const textarea = layer.querySelector('textarea');
        const error = layer.querySelector('[data-error]');
        layer.querySelector('[data-no]').addEventListener('click', () => layer.remove());
        layer.querySelector('[data-yes]').addEventListener('click', () => {
            const value = textarea.value.trim();
            if (!value) {
                error.style.display = 'block';
                textarea.focus();
                return;
            }
            layer.remove();
            onConfirm(value);
        });
    }

    function debounce(fn, delay) {
        let timeoutId;
        return function () {
            clearTimeout(timeoutId);
            timeoutId = setTimeout(fn, delay);
        };
    }

    window.showToast = function (message) {
        const container = document.getElementById('toast-container');
        if (!container) return;
        const toast = document.createElement('div');
        toast.className = 'toast';
        toast.textContent = message;
        container.appendChild(toast);
        setTimeout(() => toast.remove(), 5000);
    };

    function showInfoModal(title, html) {
        const layer = document.createElement('div');
        layer.className = 'modal-layer open';
        layer.innerHTML = `
            <div class="modal-backdrop" data-close-info></div>
            <section class="modal-card narrow center">
                <button class="modal-close" type="button" data-close-info>×</button>
                <h2>${escapeHtml(title || 'Szczegóły')}</h2>
                ${html}
            </section>`;
        document.body.appendChild(layer);
        layer.querySelectorAll('[data-close-info]').forEach(el => el.addEventListener('click', () => layer.remove()));
        return layer;
    }

    function showActionMenu(sourceMenu) {
        const layer = document.createElement('div');
        layer.className = 'modal-layer open action-modal-layer';
        layer.innerHTML = `
            <div class="modal-backdrop" data-close-action-menu></div>
            <section class="modal-card narrow action-modal-card" role="dialog" aria-modal="true" aria-label="Akcje">
                <button class="modal-close" type="button" data-close-action-menu>×</button>
                <h2>Akcje</h2>
                <div class="action-modal-list"></div>
            </section>`;

        const list = layer.querySelector('.action-modal-list');
        sourceMenu.querySelectorAll('a, button').forEach(item => {
            const clone = item.cloneNode(true);
            clone.classList.add('action-modal-item');
            list.appendChild(clone);
        });

        document.body.appendChild(layer);

        layer.querySelectorAll('[data-close-action-menu]').forEach(el => {
            el.addEventListener('click', () => layer.remove());
        });

        list.addEventListener('click', event => {
            const clicked = event.target.closest('a, button');
            if (!clicked) return;
            if (clicked.tagName === 'A' && clicked.getAttribute('href')) {
                return;
            }
            setTimeout(() => {
                if (document.body.contains(layer)) {
                    layer.remove();
                }
            }, 0);
        });
    }

    function escapeHtml(value) {
        return String(value || '')
            .replaceAll('&', '&amp;')
            .replaceAll('<', '&lt;')
            .replaceAll('>', '&gt;')
            .replaceAll('"', '&quot;')
            .replaceAll("'", '&#039;');
    }

    function initializeLiveMaxLength(root) {
        const scope = root || document;
        const maxMessage = 'Osiągnięto maksymalną liczbę znaków w danym polu';

        scope.querySelectorAll('[data-maxlength-live]').forEach(field => {
            const limit = parseInt(field.dataset.maxlengthLive, 10);
            if (!Number.isFinite(limit) || limit <= 0) return;

            field.setAttribute('maxlength', String(limit));

            let message = field.parentElement.querySelector(`[data-maxlength-message-for="${field.id}"]`);
            if (!message) {
                message = document.createElement('span');
                message.className = 'field-validation live-length-message';
                message.dataset.maxlengthMessageFor = field.id;
                field.insertAdjacentElement('afterend', message);
            }

            let reachedVisible = false;

            const showReached = () => {
                reachedVisible = true;
                field.classList.add('input-invalid-live');
                message.textContent = maxMessage;
            };

            const clearReached = () => {
                reachedVisible = false;
                field.classList.remove('input-invalid-live');
                message.textContent = '';
            };

            const selectedCharacters = () => {
                if (typeof field.selectionStart !== 'number' || typeof field.selectionEnd !== 'number') {
                    return 0;
                }
                return Math.max(0, field.selectionEnd - field.selectionStart);
            };

            field.addEventListener('keydown', event => {
                const isCharacterKey = event.key && event.key.length === 1;
                const isPasteShortcut = (event.ctrlKey || event.metaKey) && event.key?.toLowerCase() === 'v';
                const hasRoom = field.value.length - selectedCharacters() < limit;

                if ((isCharacterKey || isPasteShortcut) && !hasRoom) {
                    showReached();
                }
            });

            field.addEventListener('paste', event => {
                const pasted = event.clipboardData?.getData('text') || '';
                const newLength = field.value.length - selectedCharacters() + pasted.length;
                if (newLength > limit) {
                    showReached();
                }
            });

            field.addEventListener('input', () => {
                if (field.value.length < limit) {
                    clearReached();
                } else if (reachedVisible) {
                    showReached();
                }
            });

            field.addEventListener('blur', () => {
                if (field.value.length < limit) {
                    clearReached();
                }
            });
        });
    }

    function initializeLiveEmailValidation(root) {
        const scope = root || document;

        function setError(field, message) {
            field.classList.add('input-invalid-live');
            let span = field.nextElementSibling;
            if (!span || !span.classList.contains('field-validation')) {
                span = document.createElement('span');
                span.className = 'field-validation';
                field.insertAdjacentElement('afterend', span);
            }
            span.textContent = message;
        }

        function clearError(field) {
            field.classList.remove('input-invalid-live');
            const span = field.nextElementSibling;
            if (span && span.classList.contains('field-validation')) {
                span.textContent = '';
            }
        }

        scope.querySelectorAll('[data-email-live]').forEach(field => {
            if (field.dataset.emailValidationInitialized === 'true') return;
            field.dataset.emailValidationInitialized = 'true';

            const validate = () => {
                const value = field.value.trim();
                if (!value) {
                    clearError(field);
                    return true;
                }

                const ok = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
                if (!ok) {
                    setError(field, 'Błędny format adresu e-mail');
                } else {
                    clearError(field);
                }

                return ok;
            };

            field.addEventListener('input', validate);
            field.addEventListener('blur', validate);

            field.form?.addEventListener('submit', event => {
                if (!validate()) {
                    event.preventDefault();
                    field.focus();
                }
            });
        });
    }

    window.enableSimpleFormValidation = function (root) {
        const scope = root || document;
        scope.querySelectorAll('form[data-validate]').forEach(form => {
            form.addEventListener('submit', event => {
                const overLimit = [...form.querySelectorAll('[data-maxlength-live]')].find(field => field.classList.contains('input-invalid-live'));
                if (overLimit) {
                    event.preventDefault();
                    overLimit.focus();
                    return;
                }

                if (!form.matches('[data-register-form]')) {
                    const invalid = [...form.querySelectorAll('input, select, textarea')].find(field => !field.checkValidity());
                    if (invalid) {
                        event.preventDefault();
                        invalid.reportValidity();
                        return;
                    }
                }

                const hiddenCheckbox = form.querySelector('[data-hidden-checkbox]');
                if (hiddenCheckbox && hiddenCheckbox.checked && !form.dataset.hiddenConfirmed) {
                    event.preventDefault();
                    const nameSource = form.querySelector(form.dataset.hiddenNameSource || '');
                    const name = nameSource?.value || 'ten wpis';
                    const kind = form.dataset.hiddenConfirm || 'wpis';
                    showConfirm(`Czy na pewno chcesz pozostawić ${name} jako "Ukryty"? Ukryty ${kind} nie będzie widoczny dla użytkowników, a także nie będzie możliwe dodanie dla niego usługi.`, 'Tak', () => {
                        form.dataset.hiddenConfirmed = 'true';
                        form.submit();
                    });
                }
            });
        });
    };

    function initializeRegisterValidation(scope = document) {
        scope.querySelectorAll('[data-register-form]').forEach(form => {
            if (form.dataset.registerValidationInitialized === 'true') return;
            form.dataset.registerValidationInitialized = 'true';

            const email = form.querySelector('[data-register-email]');
            const password = form.querySelector('[data-register-password]');
            const confirm = form.querySelector('[data-register-confirm]');

            const passwordMessage = 'Hasło powinno:<br>- mieć co najmniej 8 znaków<br>- zawierać małą literę<br>- zawierać wielką literę<br>- zawierać cyfrę<br>- zawierać znak specjalny';

            function setError(field, message) {
                if (!field) return;
                field.classList.add('input-invalid-live');
                let span = field.nextElementSibling;
                if (!span || !span.classList.contains('field-validation')) {
                    span = document.createElement('span');
                    span.className = 'field-validation';
                    field.insertAdjacentElement('afterend', span);
                }
                span.innerHTML = message;
            }

            function clearError(field) {
                if (!field) return;
                field.classList.remove('input-invalid-live');
                const span = field.nextElementSibling;
                if (span && span.classList.contains('field-validation')) {
                    span.innerHTML = '';
                }
            }

            function validateEmail() {
                if (!email) return true;
                const ok = /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.value.trim());
                if (!ok) setError(email, 'Błędny format adresu e-mail');
                else clearError(email);
                return ok;
            }

            function validatePassword() {
                if (!password) return true;
                const value = password.value;
                const ok = value.length >= 8 &&
                    /[a-z]/.test(value) &&
                    /[A-Z]/.test(value) &&
                    /\d/.test(value) &&
                    /[^A-Za-z0-9]/.test(value);
                if (!ok) setError(password, passwordMessage);
                else clearError(password);
                return ok;
            }

            function validateConfirm() {
                if (!confirm || !password) return true;
                const ok = confirm.value === password.value;
                if (!ok) setError(confirm, 'Podane hasła nie są identyczne');
                else clearError(confirm);
                return ok;
            }

            email?.addEventListener('input', validateEmail);
            password?.addEventListener('input', () => {
                validatePassword();
                if (confirm?.value) validateConfirm();
            });
            confirm?.addEventListener('input', validateConfirm);

            form.addEventListener('submit', event => {
                const ok = validateEmail() & validatePassword() & validateConfirm();
                if (!ok) {
                    event.preventDefault();
                    const firstInvalid = form.querySelector('.input-invalid-live');
                    firstInvalid?.focus();
                }
            });
        });
    }

    window.enableSimpleFormValidation();
    initializeRegisterValidation(document);
    initializeLiveMaxLength(document);
    initializeLiveEmailValidation(document);
    initializeSlotLoaders(document);
    initializeAutoFilters(document);
    initializeAdminReservationCreator(document);
    initializeCalendar();

    
    async function getResponseMessage(response, fallback) {
        const text = await response.text();
        if (!text) return fallback;

        try {
            const data = JSON.parse(text);
            if (typeof data === 'string') return data;
            if (data && typeof data.message === 'string') return data.message;
            if (data && typeof data.error === 'string') return data.error;
        } catch {
            return text;
        }

        return fallback;
    }

function initializeTutorPhotoUpload(scope = document) {
        scope.querySelectorAll('[data-tutor-photo-editor]').forEach(editor => {
            if (editor.dataset.tutorPhotoInitialized === 'true') return;
            editor.dataset.tutorPhotoInitialized = 'true';

            const uploadButton = editor.querySelector('[data-tutor-photo-upload]');
            const fileInput = editor.querySelector('[data-tutor-photo-file]');
            const fileName = editor.querySelector('[data-file-name]');
            const photoUrlInput = editor.querySelector('input[name="PhotoUrl"]');
            const token = editor.closest('form')?.querySelector('input[name="__RequestVerificationToken"]')?.value;

            fileInput?.addEventListener('change', () => {
                if (fileName) fileName.textContent = fileInput.files?.[0]?.name || 'Nie wybrano pliku';
            });

            uploadButton?.addEventListener('click', () => {
                const file = fileInput?.files?.[0];
                if (!file) {
                    showInfoModal('Brak pliku', '<p>Najpierw wybierz plik zdjęcia.</p>');
                    return;
                }

                const allowedExtensions = ['png', 'jpg', 'jpeg', 'svg', 'webp'];
                const extension = (file.name.split('.').pop() || '').toLowerCase();
                if (!allowedExtensions.includes(extension)) {
                    showInfoModal('Nieprawidłowy format', '<p>Dozwolone formaty to PNG, JPG, JPEG, SVG i WEBP.</p>');
                    return;
                }

                if (file.size > 20 * 1024 * 1024) {
                    showInfoModal('Plik jest zbyt duży', '<p>Zdjęcie może mieć maksymalnie 20 MB.</p>');
                    return;
                }

                const previewUrl = URL.createObjectURL(file);
                const isSvg = extension === 'svg';
                const modalHtml = isSvg
                    ? `<img class="upload-preview-img tutor-photo-preview" src="${previewUrl}" alt="Podgląd zdjęcia" />
                       <p class="muted">Plik SVG zostanie przesłany bez przycinania.</p>`
                    : `<div class="cropper-box">
                            <canvas width="320" height="320" data-crop-canvas></canvas>
                       </div>
                       <label class="sub-label">Powiększenie</label>
                       <input type="range" min="1" max="3" step="0.01" value="1" data-crop-zoom />
                       <div class="crop-grid">
                            <label><span>Przesunięcie X</span><input type="range" min="-100" max="100" step="1" value="0" data-crop-x /></label>
                            <label><span>Przesunięcie Y</span><input type="range" min="-100" max="100" step="1" value="0" data-crop-y /></label>
                       </div>
                       <p class="muted">Podgląd pokazuje kwadratowy fragment, który zostanie zapisany jako zdjęcie korepetytora.</p>`;

                const previewLayer = showInfoModal(
                    'Podgląd zdjęcia',
                    `${modalHtml}
                     <div class="button-row" style="justify-content:center">
                        <button class="btn-primary" type="button" data-confirm-tutor-photo-upload>Zatwierdź</button>
                        <button class="btn-secondary" type="button" data-close-info>Anuluj</button>
                     </div>`
                );

                const canvas = previewLayer.querySelector('[data-crop-canvas]');
                const zoom = previewLayer.querySelector('[data-crop-zoom]');
                const offsetX = previewLayer.querySelector('[data-crop-x]');
                const offsetY = previewLayer.querySelector('[data-crop-y]');
                const image = new Image();

                function drawCrop() {
                    if (!canvas || !image.complete) return;
                    const context = canvas.getContext('2d');
                    const size = canvas.width;
                    context.clearRect(0, 0, size, size);

                    const coverScale = Math.max(size / image.naturalWidth, size / image.naturalHeight);
                    const scale = coverScale * parseFloat(zoom?.value || '1');
                    const width = image.naturalWidth * scale;
                    const height = image.naturalHeight * scale;
                    const maxMoveX = Math.max(0, (width - size) / 2);
                    const maxMoveY = Math.max(0, (height - size) / 2);
                    const dx = (size - width) / 2 + (parseFloat(offsetX?.value || '0') / 100) * maxMoveX;
                    const dy = (size - height) / 2 + (parseFloat(offsetY?.value || '0') / 100) * maxMoveY;

                    context.drawImage(image, dx, dy, width, height);
                }

                if (!isSvg) {
                    image.onload = drawCrop;
                    image.src = previewUrl;
                    [zoom, offsetX, offsetY].forEach(input => input?.addEventListener('input', drawCrop));
                }

                const confirmButton = previewLayer.querySelector('[data-confirm-tutor-photo-upload]');
                confirmButton?.addEventListener('click', async () => {
                    const formData = new FormData();

                    if (!isSvg && canvas) {
                        const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/webp', 0.92));
                        if (!blob) {
                            showInfoModal('Błąd przycinania', '<p>Nie udało się przygotować przyciętego zdjęcia.</p>');
                            return;
                        }
                        const baseName = file.name.replace(/\.[^.]+$/, '') || 'tutor';
                        formData.append('file', blob, `${baseName}.webp`);
                    } else {
                        formData.append('file', file);
                    }

                    if (token) formData.append('__RequestVerificationToken', token);

                    const response = await fetch(editor.dataset.uploadUrl, {
                        method: 'POST',
                        body: formData
                    });

                    if (!response.ok) {
                        const message = await getResponseMessage(response, 'Sprawdź format i rozmiar pliku.');
                        showInfoModal('Nie udało się przesłać zdjęcia', `<p>${escapeHtml(message)}</p>`);
                        return;
                    }

                    const data = await response.json();
                    if (photoUrlInput) photoUrlInput.value = data.path;
                    previewLayer.remove();
                    URL.revokeObjectURL(previewUrl);
                    showInfoModal('Gotowe', `<p>Zdjęcie zostało przesłane. Ścieżka: <strong>${escapeHtml(data.path)}</strong></p>`);
                }, { once: true });
            });
        });
    }

    function initializeSymbolUpload(scope = document) {
        scope.querySelectorAll('[data-symbol-editor]').forEach(editor => {
            if (editor.dataset.symbolInitialized === 'true') return;
            editor.dataset.symbolInitialized = 'true';

            const uploadButton = editor.querySelector('[data-symbol-upload]');
            const fileInput = editor.querySelector('[data-symbol-file]');
            const fileName = editor.querySelector('[data-file-name]');
            const pathInput = editor.querySelector('input[name="SymbolImagePath"]');
            const imageRadio = editor.querySelector('input[name="SymbolType"][value="image"]');
            const token = editor.closest('form')?.querySelector('input[name="__RequestVerificationToken"]')?.value;

            fileInput?.addEventListener('change', () => {
                if (fileName) fileName.textContent = fileInput.files?.[0]?.name || 'Nie wybrano pliku';
            });

            uploadButton?.addEventListener('click', async () => {
                const file = fileInput?.files?.[0];
                if (!file) {
                    showInfoModal('Brak pliku', '<p>Najpierw wybierz plik symbolu.</p>');
                    return;
                }

                const previewUrl = URL.createObjectURL(file);
                const previewLayer = showInfoModal(
                    'Podgląd symbolu',
                    `<img class="upload-preview-img" src="${previewUrl}" alt="Podgląd symbolu" />
                     <p class="muted">Zatwierdź, aby wgrać plik i użyć go jako symbolu przedmiotu.</p>
                     <div class="button-row" style="justify-content:center">
                        <button class="btn-primary" type="button" data-confirm-symbol-upload>Zatwierdź</button>
                        <button class="btn-secondary" type="button" data-close-info>Anuluj</button>
                     </div>`
                );

                const confirmButton = document.querySelector('[data-confirm-symbol-upload]');
                confirmButton?.addEventListener('click', async () => {
                    const formData = new FormData();
                    formData.append('file', file);
                    if (token) formData.append('__RequestVerificationToken', token);

                    const response = await fetch(editor.dataset.uploadUrl, {
                        method: 'POST',
                        body: formData
                    });

                    if (!response.ok) {
                        const message = await getResponseMessage(response, 'Sprawdź format i rozmiar pliku.');
                        showInfoModal('Nie udało się wgrać pliku', `<p>${escapeHtml(message)}</p>`);
                        return;
                    }

                    const data = await response.json();
                    if (pathInput) pathInput.value = data.path;
                    if (imageRadio) imageRadio.checked = true;
                    previewLayer?.remove();
                    showInfoModal('Gotowe', `<p>Symbol został wgrany. Ścieżka: <strong>${escapeHtml(data.path)}</strong></p>`);
                }, { once: true });
            });
        });
    }

    document.addEventListener('change', event => {
        const rejectedRadio = event.target.closest('input[name="DesiredStatus"][value="Rejected"]');
        if (rejectedRadio) {
            const form = rejectedRadio.closest('form');
            const note = form?.querySelector('[data-admin-reservation-note]');
            if (note && !note.value.trim()) {
                note.classList.add('input-invalid-live');
                let msg = note.parentElement?.querySelector('[data-reject-note-message]');
                if (!msg) {
                    msg = document.createElement('span');
                    msg.className = 'live-length-message';
                    msg.dataset.rejectNoteMessage = 'true';
                    note.insertAdjacentElement('afterend', msg);
                }
                msg.textContent = 'Podaj uzasadnienie odrzucenia. Będzie ono widoczne dla użytkownika jako notatka.';
                note.focus();
            }
        }
    });

    document.addEventListener('submit', event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)) return;
        const rejected = form.querySelector('input[name="DesiredStatus"][value="Rejected"]:checked');
        const note = form.querySelector('[data-admin-reservation-note]');
        if (rejected && note && !note.value.trim()) {
            event.preventDefault();
            note.classList.add('input-invalid-live');
            let msg = note.parentElement?.querySelector('[data-reject-note-message]');
            if (!msg) {
                msg = document.createElement('span');
                msg.className = 'live-length-message';
                msg.dataset.rejectNoteMessage = 'true';
                note.insertAdjacentElement('afterend', msg);
            }
            msg.textContent = 'Podaj uzasadnienie odrzucenia. Będzie ono widoczne dla użytkownika jako notatka.';
            note.focus();
        }
    }, true);


    function clearRejectNoteValidation(form) {
        const note = form.querySelector('[data-admin-reservation-note]');
        if (!note) return;
        const rejected = form.querySelector('input[name="DesiredStatus"][value="Rejected"]:checked');
        const msg = note.parentElement?.querySelector('[data-reject-note-message]');
        if (!rejected || note.value.trim()) {
            note.classList.remove('input-invalid-live');
            if (msg) msg.remove();
        }
    }

    document.addEventListener('change', event => {
        const statusInput = event.target.closest('input[name="DesiredStatus"]');
        if (!statusInput) return;
        const form = statusInput.closest('form');
        if (form) clearRejectNoteValidation(form);
    });

    document.addEventListener('input', event => {
        const note = event.target.closest('[data-admin-reservation-note]');
        if (!note) return;
        const form = note.closest('form');
        if (form) clearRejectNoteValidation(form);
    });


    window.initializeUserFullCalendar = function initializeUserFullCalendar() {
        const calendarEl = document.getElementById('user-fullcalendar');
        if (!calendarEl || !window.FullCalendar || !window.tutorBookingUserCalendar || calendarEl.dataset.initialized === 'true') return;
        calendarEl.dataset.initialized = 'true';

        const config = window.tutorBookingUserCalendar;
        const filters = document.querySelector('[data-user-calendar-filters]');
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;

        const calendar = new FullCalendar.Calendar(calendarEl, {
            initialView: 'dayGridMonth',
            locale: 'pl',
            firstDay: 1,
            height: 'auto',
            allDaySlot: false,
            slotMinTime: '12:00:00',
            slotMaxTime: '21:00:00',
            slotDuration: '01:00:00',
            slotLabelInterval: '01:00:00',
            expandRows: true,
            eventOverlap: false,
            slotEventOverlap: false,
            nowIndicator: true,
            eventTimeFormat: { hour: '2-digit', minute: '2-digit' },
            headerToolbar: {
                left: 'prev,next today',
                center: 'title',
                right: 'dayGridMonth,timeGridDay'
            },
            buttonText: {
                today: 'Dzisiaj',
                month: 'Miesiąc',
                day: 'Dzień'
            },
            events: (info, success, failure) => {
                const params = new URLSearchParams({
                    start: info.startStr,
                    end: info.endStr
                });
                const subject = filters?.querySelector('[name="subjectId"]')?.value || '';
                const tutor = filters?.querySelector('[name="tutorId"]')?.value || '';
                if (subject) params.set('subjectId', subject);
                if (tutor) params.set('tutorId', tutor);

                fetch(`${config.eventsUrl}?${params.toString()}`)
                    .then(response => response.ok ? response.json() : Promise.reject(response))
                    .then(success)
                    .catch(failure);
            },
            eventClick: info => {
                const p = info.event.extendedProps;
                const canReserve = p.isBookable === true || p.isBookable === 'true';
                const isMine = p.isMine === true || p.isMine === 'true';

                const reservationForm = canReserve ? `
                    <form method="post" action="${config.createReservationUrl}" class="form compact-form">
                        <input type="hidden" name="__RequestVerificationToken" value="${escapeHtml(token || '')}" />
                        <input type="hidden" name="ServiceId" value="${escapeHtml(p.serviceId)}" />
                        <input type="hidden" name="SelectedAvailabilityId" value="${escapeHtml(p.availabilityId)}" />
                        <label class="sub-label">Notatka do rezerwacji</label>
                        <textarea name="Notes" maxlength="500" placeholder="Opcjonalnie wpisz, co chcesz omówić na zajęciach."></textarea>
                        <div class="button-row" style="justify-content:center">
                            <button class="btn-primary" type="submit">Zarezerwuj termin</button>
                        </div>
                    </form>` : '';

                showInfoModal('Szczegóły terminu', `
                    <p><strong>${escapeHtml(p.subjectName)} — ${escapeHtml(p.tutorName)}</strong></p>
                    <p>${escapeHtml(p.serviceName)}</p>
                    <p>${escapeHtml(p.startLabel)}–${escapeHtml(p.endLabel)}</p>
                    <p>Status: <strong>${escapeHtml(p.statusText)}</strong></p>
                    <p>Cena: ${escapeHtml(p.price)} zł</p>
                    ${isMine ? '<p class="success-text">To jest Twój zarezerwowany termin.</p>' : ''}
                    ${!canReserve && !isMine ? '<p class="muted">Tego terminu nie można zarezerwować.</p>' : ''}
                    ${reservationForm}
                `);
            }
        });

        calendar.render();

        filters?.querySelectorAll('select').forEach(select => {
            select.addEventListener('change', () => calendar.refetchEvents());
        });
    }

    if (document.getElementById('user-fullcalendar')) {
        document.addEventListener('DOMContentLoaded', () => {
            if (window.FullCalendar && window.tutorBookingUserCalendar) {
                window.initializeUserFullCalendar();
            }
        });
        window.addEventListener('load', () => {
            if (window.FullCalendar && window.tutorBookingUserCalendar) {
                window.initializeUserFullCalendar();
            }
        });
    }

    initializeSymbolUpload(document);
    initializeTutorPhotoUpload(document);

})();
