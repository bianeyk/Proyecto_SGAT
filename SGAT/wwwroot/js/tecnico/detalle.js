"use strict";

document.addEventListener("DOMContentLoaded", function () {
    mostrarMensajePendienteDetalle();

    const botonNota = document.getElementById("btnGuardarNota");
    const inputNota = document.getElementById("nuevaNotaInput");

    if (botonNota && inputNota) {
        const ejecutarNota = function () {
            const ordenId = Number(botonNota.dataset.ordenId);
            if (!Number.isSafeInteger(ordenId) || ordenId <= 0) {
                mostrarErrorDetalle("notaError", "El identificador de la orden no es válido.");
                return;
            }
            agregarNotaRapida(ordenId);
        };

        botonNota.addEventListener("click", ejecutarNota);
        inputNota.addEventListener("keydown", function (evento) {
            if (evento.key === "Enter") {
                evento.preventDefault();
                if (!botonNota.disabled) ejecutarNota();
            }
        });
    }

    const checkRepuestos = document.getElementById("diagDetalleRequiereRepuestos");
    checkRepuestos?.addEventListener("change", function () {
        document.getElementById("divDetalleRepuestos")
            ?.classList.toggle("d-none", !checkRepuestos.checked);
    });

    const formDiagnostico = document.getElementById("formDiagnosticoDetalle");
    formDiagnostico?.addEventListener("submit", function (evento) {
        evento.preventDefault();
        guardarDiagnosticoDesdeDetalle(formDiagnostico);
    });
});

function mostrarMensajePendienteDetalle() {
    const mensaje = window.sessionStorage.getItem("sgat_tecnico_detalle_exito");
    if (!mensaje) return;
    window.sessionStorage.removeItem("sgat_tecnico_detalle_exito");

    const alerta = document.getElementById("alertaDetalleExito");
    const texto = document.getElementById("alertaDetalleExitoTexto");
    if (alerta && texto) {
        texto.textContent = mensaje;
        alerta.classList.remove("d-none");
    }
}

function mostrarErrorDetalle(idElemento, mensaje) {
    const el = document.getElementById(idElemento);
    if (!el) return;
    el.textContent = mensaje;
    el.classList.remove("d-none");
}

function limpiarErrorDetalle(idElemento) {
    const el = document.getElementById(idElemento);
    if (!el) return;
    el.textContent = "";
    el.classList.add("d-none");
}

async function agregarNotaRapida(ordenId) {
    limpiarErrorDetalle("notaError");

    const input = document.getElementById("nuevaNotaInput");
    const boton = document.getElementById("btnGuardarNota");
    if (!input || !boton) return;

    const nota = input.value.trim();
    input.classList.remove("is-invalid");

    if (nota.length < 2 || nota.length > 1000) {
        input.classList.add("is-invalid");
        mostrarErrorDetalle("notaError", "La nota debe tener entre 2 y 1000 caracteres.");
        input.focus();
        return;
    }

    const textoOriginal = boton.innerHTML;
    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        const respuesta = await fetch("/api/tecnico/bitacora", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ ordenId: ordenId, nota: nota })
        });

        if (respuesta.ok) {
            window.sessionStorage.setItem("sgat_tecnico_detalle_exito", "Nota registrada en la bitácora correctamente.");
            window.location.reload();
        } else {
            const error = await extraerMensajeError(respuesta);
            mostrarErrorDetalle("notaError", error);
        }
    } catch {
        mostrarErrorDetalle("notaError", "No fue posible conectar con el servidor. Inténtalo nuevamente.");
    } finally {
        boton.disabled = false;
        boton.innerHTML = textoOriginal;
    }
}

async function guardarDiagnosticoDesdeDetalle(formulario) {
    limpiarErrorDetalle("diagDetalleError");

    const ordenId = Number(formulario.dataset.ordenId);
    const campoTexto = document.getElementById("diagDetalleTexto");
    const campoManoObra = document.getElementById("diagDetalleManoObra");
    const detallado = campoTexto.value.trim();
    const requiereRep = document.getElementById("diagDetalleRequiereRepuestos").checked;
    const repuestos = document.getElementById("diagDetalleRepuestos").value.trim();
    const manoObra = Number(campoManoObra.value || 0);
    const nuevoEstado = parseInt(document.getElementById("diagDetalleEstado").value, 10);

    campoTexto.classList.remove("is-invalid");
    campoManoObra.classList.remove("is-invalid");

    if (detallado.length < 3 || detallado.length > 2000) {
        campoTexto.classList.add("is-invalid");
        campoTexto.focus();
        return;
    }

    if (Number.isNaN(manoObra) || manoObra < 0 || manoObra > 99999999.99) {
        campoManoObra.classList.add("is-invalid");
        campoManoObra.focus();
        return;
    }

    const boton = document.getElementById("btnGuardarDiagnosticoDetalle");
    const textoOriginal = boton.textContent;
    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        const respuesta = await fetch("/api/tecnico/diagnostico", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
                ordenId: ordenId,
                diagnosticoDetallado: detallado,
                requiereRepuestos: requiereRep,
                repuestosSugeridos: repuestos,
                costoManoDeObra: manoObra,
                nuevoEstado: nuevoEstado
            })
        });

        if (respuesta.ok) {
            window.sessionStorage.setItem("sgat_tecnico_detalle_exito", "Diagnóstico técnico guardado correctamente.");
            window.location.reload();
        } else {
            const error = await extraerMensajeError(respuesta);
            mostrarErrorDetalle("diagDetalleError", error);
        }
    } catch {
        mostrarErrorDetalle("diagDetalleError", "No fue posible conectar con el servidor. Inténtalo nuevamente.");
    } finally {
        boton.disabled = false;
        boton.textContent = textoOriginal;
    }
}

async function extraerMensajeError(respuesta) {
    const texto = await respuesta.text();
    try {
        const data = JSON.parse(texto);
        if (typeof data === "string") {
            return data;
        }
        if (data && typeof data === "object") {
            const mensajes = Object.values(data).flat().filter(Boolean);
            if (mensajes.length > 0) {
                return mensajes.join(" ");
            }
        }
    } catch {
        // Texto plano
    }
    return texto || "Error inesperado al procesar la solicitud.";
}
