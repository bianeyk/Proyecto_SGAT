"use strict";

document.addEventListener("DOMContentLoaded", function () {

    document.getElementById("btnActualizarOrdenes")
        ?.addEventListener("click", function () {
            window.location.reload();
        });

    document.getElementById("filtroTexto")
        ?.addEventListener("input", filtrarTabla);

    document.getElementById("filtroEstadoSelect")
        ?.addEventListener("change", filtrarTabla);

    document.getElementById("diagRequiereRepuestos")
        ?.addEventListener("change", toggleRepuestosSugeridos);

    document.getElementById("btnGuardarDiagnostico")
        ?.addEventListener("click", guardarDiagnostico);

    document.getElementById("btnGuardarBitacora")
        ?.addEventListener("click", guardarBitacora);

    document.getElementById("btnGuardarFinalizacion")
        ?.addEventListener("click", guardarFinalizacion);

    const tabla = document.getElementById("tablaOrdenes");

    tabla?.addEventListener("click", function (evento) {

        const boton = evento.target.closest(
            "button[data-accion][data-orden-id]"
        );

        if (!boton) {
            return;
        }

        const id = Number(boton.dataset.ordenId);
        const numeroOrden = boton.dataset.numeroOrden;

        if (!Number.isSafeInteger(id) || id <= 0) {
            return;
        }

        switch (boton.dataset.accion) {

            case "diagnostico":
                abrirModalDiagnostico(id, numeroOrden);
                break;

            case "bitacora":
                abrirModalBitacora(id, numeroOrden);
                break;

            case "finalizar":
                abrirModalFinalizar(id, numeroOrden);
                break;
        }
    });
});
// Filtro en tiempo real de la tabla
function filtrarTabla() {

    const texto = document.getElementById("filtroTexto")
        .value.toLowerCase();

    const estado = document.getElementById(
        "filtroEstadoSelect"
    ).value;

    const filas = document.querySelectorAll(
        "#tablaOrdenes tbody tr.fila-orden"
    );

    filas.forEach(function (fila) {

        const contenido = fila.textContent.toLowerCase();
        const filaEstado = fila.dataset.estado;

        const coincideTexto =
            texto === "" || contenido.includes(texto);

        const coincideEstado =
            estado === "" || filaEstado === estado;

        fila.classList.toggle(
            "d-none",
            !(coincideTexto && coincideEstado)
        );
    });
}

function toggleRepuestosSugeridos() {
    const check = document.getElementById('diagRequiereRepuestos').checked;
    const div = document.getElementById('divRepuestosSugeridos');
    if (check) {
        div.classList.remove('d-none');
    } else {
        div.classList.add('d-none');
    }
}

// Modal Diagnostico
function abrirModalDiagnostico(id, numOrden) {

    document.getElementById("diagOrdenId").value = id;

    document.getElementById("diagNumOrden").value = numOrden;

    document.getElementById("diagDetallado").value = "";

    document.getElementById("diagManoObra").value = "0.00";

    document.getElementById("diagRequiereRepuestos")
        .checked = false;

    toggleRepuestosSugeridos();

    const modal = document.getElementById("modalDiagnostico");

    bootstrap.Modal.getOrCreateInstance(modal).show();
}

async function guardarDiagnostico() {
    const ordenId = parseInt(document.getElementById('diagOrdenId').value);
    const detallado = document.getElementById('diagDetallado').value.trim();
    const requiereRep = document.getElementById('diagRequiereRepuestos').checked;
    const repuestos = document.getElementById('diagRepuestosSugeridos').value.trim();
    const manoObra = parseFloat(document.getElementById('diagManoObra').value) || 0;
    const nuevoEstado = parseInt(document.getElementById('diagNuevoEstado').value);

    if (!detallado) {
        alert('Por favor, ingresa el diagnóstico detallado.');
        return;
    }

    try {
        const resp = await fetch('/api/tecnico/diagnostico', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                ordenId: ordenId,
                diagnosticoDetallado: detallado,
                requiereRepuestos: requiereRep,
                repuestosSugeridos: repuestos,
                costoManoDeObra: manoObra,
                nuevoEstado: nuevoEstado
            })
        });

        if (resp.ok) {
            location.reload();
        } else {
            const error = await extraerMensajeError(resp);
            alert('Error al registrar diagnóstico: ' + error);
        }
    } catch (e) {
        alert('Error de conexión: ' + e);
    }
}

// Modal Bitácora
function abrirModalBitacora(id, numOrden) {
    document.getElementById('bitacoraOrdenId').value = id;
    document.getElementById('bitacoraNumOrden').value = numOrden;
    document.getElementById('bitacoraNota').value = '';
    new bootstrap.Modal(document.getElementById('modalBitacora')).show();
}

async function guardarBitacora() {
    const ordenId = parseInt(document.getElementById('bitacoraOrdenId').value);
    const nota = document.getElementById('bitacoraNota').value.trim();

    if (!nota) {
        alert('Por favor, ingresa la nota de la bitácora.');
        return;
    }

    try {
        const resp = await fetch('/api/tecnico/bitacora', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                ordenId: ordenId,
                nota: nota
            })
        });

        if (resp.ok) {
            location.reload();
        } else {
            const error = await extraerMensajeError(resp);
            alert('Error al registrar nota: ' + error);
        }
    } catch (e) {
        alert('Error de conexión: ' + e);
    }
}

// Modal Finalizar
function abrirModalFinalizar(id, numOrden) {
    document.getElementById('finOrdenId').value = id;
    document.getElementById('finNumOrden').value = numOrden;
    document.getElementById('finSolucion').value = '';
    document.getElementById('finCosto').value = '';
    new bootstrap.Modal(document.getElementById('modalFinalizar')).show();
}

async function guardarFinalizacion() {
    const ordenId = parseInt(document.getElementById('finOrdenId').value);
    const solucion = document.getElementById('finSolucion').value.trim();
    const costo = parseFloat(document.getElementById('finCosto').value);

    if (!solucion) {
        alert('Por favor, describe la solución aplicada.');
        return;
    }
    if (isNaN(costo) || costo < 0) {
        alert('Por favor, ingresa un costo final válido.');
        return;
    }

    try {
        const resp = await fetch('/api/tecnico/finalizar', {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                ordenId: ordenId,
                solucionAplicada: solucion,
                costoFinal: costo
            })
        });

        if (resp.ok) {
            location.reload();
        } else {
            const error = await extraerMensajeError(resp);
            alert('Error al finalizar reparación: ' + error);
        }
    } catch (e) {
        alert('Error de conexión: ' + e);
    }
}

async function extraerMensajeError(resp) {
    const texto = await resp.text();
    try {
        const data = JSON.parse(texto);
        if (typeof data === 'string') {
            return data;
        }
        if (data && typeof data === 'object') {
            const mensajes = Object.values(data).flat().filter(Boolean);
            if (mensajes.length > 0) {
                return mensajes.join('\n');
            }
        }
    } catch {
        // Texto plano
    }
    return texto || 'Error inesperado al procesar la solicitud.';
}