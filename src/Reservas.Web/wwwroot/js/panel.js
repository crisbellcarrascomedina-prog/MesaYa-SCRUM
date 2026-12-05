// Panel en tiempo real: SignalR avisa cuando llega o cambia una reserva y el panel vuelve a pedir su contenido.
// Además se actualiza cada 30 s por si la conexión en tiempo real no está disponible.
(function () {
    const contenedor = document.getElementById('panel-contenido');
    if (!contenedor) return;

    const indicador = document.getElementById('estado-conexion');
    const url = contenedor.dataset.url;

    function marcar(conectado) {
        if (!indicador) return;
        indicador.className = 'badge ' + (conectado ? 'text-bg-success' : 'text-bg-secondary');
        indicador.textContent = conectado ? 'En vivo' : 'Sin conexión en vivo';
    }

    let recargando = false;
    async function recargar() {
        if (recargando) return;
        // No se pisa un formulario "Rechazar" abierto para no perder lo que el usuario está escribiendo.
        if (contenedor.querySelector('details[open]')) return;
        recargando = true;
        try {
            const respuesta = await fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' }, credentials: 'same-origin' });
            if (respuesta.ok) contenedor.innerHTML = await respuesta.text();
        } catch (e) { /* se reintenta en el próximo aviso o ciclo */ }
        recargando = false;
    }

    if (window.signalR) {
        const conexion = new signalR.HubConnectionBuilder()
            .withUrl('/hubs/reservas')
            .withAutomaticReconnect()
            .build();
        conexion.on('NuevaReserva', recargar);
        conexion.on('EstadoCambiado', recargar);
        conexion.onreconnected(() => { marcar(true); recargar(); });
        conexion.onreconnecting(() => marcar(false));
        conexion.onclose(() => marcar(false));
        conexion.start().then(() => marcar(true)).catch(() => marcar(false));
    } else {
        marcar(false);
    }

    setInterval(recargar, 30000);
})();
