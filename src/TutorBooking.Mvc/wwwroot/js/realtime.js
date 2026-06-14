(function () {
    if (!window.signalR) {
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/reservations')
        .withAutomaticReconnect()
        .build();

    connection.on('ReservationChanged', payload => {
        const message = payload && payload.message ? payload.message : 'Zmieniono rezerwację.';
        window.showToast && window.showToast(message);

        if (document.body.dataset.liveRefresh === 'true') {
            window.setTimeout(() => window.location.reload(), 900);
        }
    });

    connection.start().catch(error => console.warn('SignalR connection failed', error));
})();
