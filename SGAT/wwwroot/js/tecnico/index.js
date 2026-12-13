"use strict";

document.addEventListener("DOMContentLoaded", function () {
    mostrarMensajePendiente();

    document.getElementById("btnActualizarOrdenes")
        ?.addEventListener("click", function () {
            window.location.reload();
        });

    document.getElementById("filtroTexto")
        ?.addEventListener("input", filtrarTabla);

    document.getElementById("filtroEstadoSelect")
        ?.addEventListener("change", filtrarTabla);

    document.getElementById("btnLimpiarFiltrosTecnico")
        ?.addEventListener("click", function () {
            const texto = document.getElementById("filtroTexto");
            const estado = document.getElementById("filtroEstadoSelect");
            if (texto) texto.value = "";
            if (estado) estado.value = "";
            filtrarTabla();
            texto?.focus();
        });

    document.getElementById("diagRequiereRepuestos")
        ?.addEventListener("change", toggleRepuestosSugeridos);

    document.getElementById("formDiagnostico")
        ?.addEventListener("submit", function (evento) {
            evento.preventDefault();
            guardarDiagnostico();
        });

    document.getElementById("formBitacora")
        ?.addEventListener("submit", function (evento) {
            evento.preventDefault();
            guardarBitacora();
        });

    document.getElementById("formFinalizar")
        ?.addEventListener("submit", function (evento) {
            evento.preventDefault();
            guardarFinalizacion();
        });

    document.getElementById("finCosto")
        ?.addEventListener("input", actualizarConfirmacionCosto);

    const tabla = document.getElementById("tablaOrdenes");
    tabla?.addEventListener("click", function (evento) {
        const boton = evento.target.closest("button[data-accion][data-orden-id]");
        if (!boton) return;

        const id = Number(boton.dataset.ordenId);
        const numeroOrden = boton.dataset.numeroOrden;
        if (!Number.isSafeInteger(id) || id <= 0) return;

        switch (boton.dataset.accion) {
            case "tomar":
                tomarOrden(id, numeroOrden, boton);
                break;
            case "diagnostico":
                abrirModalDiagnostico(id, numeroOrden, boton);
                break;
            case "bitacora":
                abrirModalBitacora(id, numeroOrden);
                break;
            case "finalizar":
                abrirModalFinalizar(id, numeroOrden, boton);
                break;
        }
    });
});

function mostrarMensajePendiente() {
    const mensaje = window.sessionStorage.getItem("sgat_tecnico_exito");
    if (!mensaje) return;
    window.sessionStorage.removeItem("sgat_tecnico_exito");

    const alerta = document.getElementById("alertaTecnicoExito");
    const texto = document.getElementById("alertaTecnicoExitoTexto");
    if (alerta && texto) {
        texto.textContent = mensaje;
        alerta.classList.remove("d-none");
    }
}

function mostrarErrorEn(idElemento, mensaje) {
    const el = document.getElementById(idElemento);
    if (!el) return;
    el.textContent = mensaje;
    el.classList.remove("d-none");
}

function limpiarErrorEn(idElemento) {
    const el = document.getElementById(idElemento);
    if (!el) return;
    el.textContent = "";
    el.classList.add("d-none");
}

function filtrarTabla() {
    const texto = (document.getElementById("filtroTexto")?.value || "").toLowerCase();
    const estado = document.getElementById("filtroEstadoSelect")?.value || "";
    const filas = document.querySelectorAll("#tablaOrdenes tbody tr.fila-orden");

    let visibles = 0;
    filas.forEach(function (fila) {
        const contenido = fila.textContent.toLowerCase();
        const filaEstado = fila.dataset.estado;
        const coincide = (texto === "" || contenido.includes(texto))
            && (estado === "" || filaEstado === estado);

        fila.classList.toggle("d-none", !coincide);
        if (coincide) visibles++;
    });

    const sinFiltro = document.getElementById("sinFiltro");
    if (sinFiltro) {
        sinFiltro.classList.toggle("d-none", !(filas.length > 0 && visibles === 0));
    }

    const contador = document.getElementById("visiblesOrdenes");
    if (contador) {
        contador.textContent = String(visibles);
    }
}

function toggleRepuestosSugeridos() {
    const check = document.getElementById("diagRequiereRepuestos")?.checked;
    const div = document.getElementById("divRepuestosSugeridos");
    div?.classList.toggle("d-none", !check);
}

// Deja elegir solo los valores permitidos de una lista.
function limitarOpciones(select, permitidos) {
    for (const opcion of select.options) {
        const visible = opcion.value === "" || permitidos.includes(Number(opcion.value));
        opcion.hidden = !visible;
        opcion.disabled = !visible;
    }
}

// Parte de lo que ya está guardado, para que actualizar no borre el diagnóstico anterior.
async function abrirModalDiagnostico(id, numOrden, boton) {
    limpiarErrorEn("diagError");
    const orden = await consultarOrden(id, boton);
    if (!orden) return;
    llenarModalDiagnostico(id, numOrden, orden);
    bootstrap.Modal.getOrCreateInstance(document.getElementById("modalDiagnostico")).show();
}

// Devuelve la orden como está guardada, o null si no se pudo consultar.
async function consultarOrden(id, boton) {
    limpiarErrorEn("alertaTecnicoError");
    boton.disabled = true;

    try {
        const resp = await fetch(`/api/tecnico/ordenes/${id}`, { headers: { Accept: "application/json" } });
        if (resp.ok) return await resp.json();
        mostrarErrorEn("alertaTecnicoError", await extraerMensajeError(resp));
    } catch {
        mostrarErrorEn("alertaTecnicoError", "No fue posible conectar con el servidor. Inténtalo nuevamente.");
    } finally {
        boton.disabled = false;
    }
    return null;
}

function llenarModalDiagnostico(id, numOrden, orden) {
    const actual = orden.diagnosticoActual;
    const campoDetallado = document.getElementById("diagDetallado");
    const campoManoObra = document.getElementById("diagManoObra");

    document.getElementById("diagOrdenId").value = id;
    document.getElementById("diagNumOrden").value = numOrden;
    campoDetallado.value = actual.esInicial ? "" : actual.diagnosticoDetallado;
    campoDetallado.classList.remove("is-invalid");
    document.getElementById("diagCausa").value = actual.causa ?? "";
    document.getElementById("diagRecomendacion").value = actual.recomendacion ?? "";
    document.getElementById("diagRepuestosSugeridos").value = actual.repuestosSugeridos ?? "";
    campoManoObra.value = actual.costoManoDeObra.toFixed(2);
    campoManoObra.classList.remove("is-invalid");
    const progreso = document.getElementById("diagProgreso");
    limitarOpciones(progreso, orden.avancesPermitidos);
    progreso.value = String(orden.avancesPermitidos.includes(orden.progreso) ? orden.progreso : orden.avancesPermitidos[0]);
    document.getElementById("diagRequiereRepuestos").checked = actual.requiereRepuestos;
    toggleRepuestosSugeridos();
}

async function tomarOrden(id, numOrden, boton) {
    limpiarErrorEn("alertaTecnicoError");
    boton.disabled = true;

    try {
        const resp = await enviarAlTaller("/api/tecnico/iniciar-diagnostico", "POST", { ordenId: id });

        if (resp.ok) {
            window.sessionStorage.setItem("sgat_tecnico_exito", `Tomaste la orden ${numOrden}. Ya puedes registrar el diagnóstico.`);
            window.location.reload();
            return;
        }

        mostrarErrorEn("alertaTecnicoError", await extraerMensajeError(resp));
    } catch {
        mostrarErrorEn("alertaTecnicoError", "No fue posible conectar con el servidor. Inténtalo nuevamente.");
    }

    boton.disabled = false;
}

async function guardarDiagnostico() {
    limpiarErrorEn("diagError");

    const ordenId = parseInt(document.getElementById("diagOrdenId").value, 10);
    const campoDetallado = document.getElementById("diagDetallado");
    const campoManoObra = document.getElementById("diagManoObra");
    const detallado = campoDetallado.value.trim();
    const requiereRep = document.getElementById("diagRequiereRepuestos").checked;
    const repuestos = document.getElementById("diagRepuestosSugeridos").value.trim();
    const manoObra = Number(campoManoObra.value || 0);
    const progreso = parseInt(document.getElementById("diagProgreso").value, 10);

    campoDetallado.classList.remove("is-invalid");
    campoManoObra.classList.remove("is-invalid");

    if (detallado.length < 3 || detallado.length > 2000) {
        campoDetallado.classList.add("is-invalid");
        campoDetallado.focus();
        return;
    }

    if (campoManoObra.validity.badInput || !esImporte(campoManoObra.value || "0")) {
        campoManoObra.classList.add("is-invalid");
        campoManoObra.focus();
        return;
    }

    const boton = document.getElementById("btnGuardarDiagnostico");
    const textoOriginal = boton.textContent;
    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        const resp = await enviarAlTaller("/api/tecnico/diagnostico", "POST", {
            ordenId: ordenId,
            diagnosticoDetallado: detallado,
            causa: document.getElementById("diagCausa").value.trim(),
            recomendacion: document.getElementById("diagRecomendacion").value.trim(),
            requiereRepuestos: requiereRep,
            repuestosSugeridos: repuestos,
            costoManoDeObra: manoObra,
            progreso: progreso
        });

        if (resp.ok) {
            window.sessionStorage.setItem("sgat_tecnico_exito", "Diagnóstico técnico registrado correctamente.");
            window.location.reload();
        } else {
            const error = await extraerMensajeError(resp);
            mostrarErrorEn("diagError", error);
        }
    } catch {
        mostrarErrorEn("diagError", "No fue posible conectar con el servidor. Inténtalo nuevamente.");
    } finally {
        boton.disabled = false;
        boton.textContent = textoOriginal;
    }
}

function abrirModalBitacora(id, numOrden) {
    limpiarErrorEn("bitacoraError");
    const campoNota = document.getElementById("bitacoraNota");
    document.getElementById("bitacoraOrdenId").value = id;
    document.getElementById("bitacoraNumOrden").value = numOrden;
    campoNota.value = "";
    campoNota.classList.remove("is-invalid");
    bootstrap.Modal.getOrCreateInstance(document.getElementById("modalBitacora")).show();
}

async function guardarBitacora() {
    limpiarErrorEn("bitacoraError");

    const ordenId = parseInt(document.getElementById("bitacoraOrdenId").value, 10);
    const campoNota = document.getElementById("bitacoraNota");
    const nota = campoNota.value.trim();

    campoNota.classList.remove("is-invalid");
    if (nota.length < 2 || nota.length > 1000) {
        campoNota.classList.add("is-invalid");
        campoNota.focus();
        return;
    }

    const boton = document.getElementById("btnGuardarBitacora");
    const textoOriginal = boton.textContent;
    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        const resp = await enviarAlTaller("/api/tecnico/bitacora", "POST", { ordenId: ordenId, nota: nota });

        if (resp.ok) {
            window.sessionStorage.setItem("sgat_tecnico_exito", "Nota agregada a la bitácora correctamente.");
            window.location.reload();
        } else {
            const error = await extraerMensajeError(resp);
            mostrarErrorEn("bitacoraError", error);
        }
    } catch {
        mostrarErrorEn("bitacoraError", "No fue posible conectar con el servidor. Inténtalo nuevamente.");
    } finally {
        boton.disabled = false;
        boton.textContent = textoOriginal;
    }
}

async function abrirModalFinalizar(id, numOrden, boton) {
    limpiarErrorEn("finError");
    const orden = await consultarOrden(id, boton);
    if (!orden) return;
    const campoResultado = document.getElementById("finResultado");
    const campoSolucion = document.getElementById("finSolucion");
    const campoCosto = document.getElementById("finCosto");

    document.getElementById("finOrdenId").value = id;
    document.getElementById("finNumOrden").value = numOrden;
    limitarOpciones(campoResultado, boton.dataset.resultados.split(",").map(Number));
    campoResultado.value = "";
    campoResultado.classList.remove("is-invalid");
    campoSolucion.value = "";
    campoSolucion.classList.remove("is-invalid");
    campoCosto.classList.remove("is-invalid");
    campoCosto.dataset.version = orden.version;
    prepararCostoAnterior(campoCosto, orden.costoPorConfirmar, orden.admiteCambiarCosto);
    bootstrap.Modal.getOrCreateInstance(document.getElementById("modalFinalizar")).show();
}

// Tras una reevaluación se propone el costo anterior. Sin cambios, hay que confirmarlo.
function prepararCostoAnterior(campoCosto, anterior, admiteCambiar) {
    const hayAnterior = anterior !== null;
    campoCosto.value = hayAnterior ? anterior.toFixed(2) : "";
    campoCosto.dataset.anterior = hayAnterior ? String(anterior) : "";
    campoCosto.readOnly = hayAnterior && !admiteCambiar;
    document.getElementById("finCostoAyuda").textContent = admiteCambiar
        ? "Confírmalo o escribe el nuevo valor."
        : "Hay una factura vigente o pagos: solo puedes confirmarlo.";
    document.getElementById("finCostoAnteriorValor").textContent = hayAnterior
        ? `$ ${anterior.toLocaleString("es-CO", { minimumFractionDigits: 2 })}` : "";
    document.getElementById("finCostoAnterior").classList.toggle("d-none", !hayAnterior);
    const confirmado = document.getElementById("finCostoConfirmado");
    confirmado.checked = false;
    confirmado.classList.remove("is-invalid");
    actualizarConfirmacionCosto();
}

function costoSinCambios() {
    const campo = document.getElementById("finCosto");
    return Boolean(campo.dataset.anterior) && campo.value !== "" && Number(campo.value) === Number(campo.dataset.anterior);
}

function actualizarConfirmacionCosto() {
    document.getElementById("finConfirmarCosto").classList.toggle("d-none", !costoSinCambios());
}

async function guardarFinalizacion() {
    limpiarErrorEn("finError");

    const ordenId = parseInt(document.getElementById("finOrdenId").value, 10);
    const campoResultado = document.getElementById("finResultado");
    const campoSolucion = document.getElementById("finSolucion");
    const campoCosto = document.getElementById("finCosto");
    const solucion = campoSolucion.value.trim();
    const costo = Number(campoCosto.value);

    campoResultado.classList.remove("is-invalid");
    campoSolucion.classList.remove("is-invalid");
    campoCosto.classList.remove("is-invalid");

    if (campoResultado.value === "") {
        campoResultado.classList.add("is-invalid");
        campoResultado.focus();
        return;
    }

    if (solucion.length < 3 || solucion.length > 2000) {
        campoSolucion.classList.add("is-invalid");
        campoSolucion.focus();
        return;
    }

    if (!esImporte(campoCosto.value)) {
        campoCosto.classList.add("is-invalid");
        campoCosto.focus();
        return;
    }

    const confirmado = document.getElementById("finCostoConfirmado");
    const faltaConfirmar = costoSinCambios() && !confirmado.checked;
    confirmado.classList.toggle("is-invalid", faltaConfirmar);
    if (faltaConfirmar) {
        confirmado.focus();
        return;
    }

    const boton = document.getElementById("btnGuardarFinalizacion");
    const textoOriginal = boton.textContent;
    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
        const resp = await enviarAlTaller("/api/tecnico/finalizar", "PUT", {
            ordenId: ordenId,
            resultado: Number(campoResultado.value),
            solucionAplicada: solucion,
            costoFinal: costo,
            costoAnterior: campoCosto.dataset.anterior ? Number(campoCosto.dataset.anterior) : null,
            costoConfirmado: costoSinCambios() && confirmado.checked,
            version: campoCosto.dataset.version
        });

        if (resp.ok) {
            window.sessionStorage.setItem("sgat_tecnico_exito", "Resultado técnico registrado. La orden quedó lista para entregar.");
            window.location.reload();
        } else {
            const error = await extraerMensajeError(resp);
            mostrarErrorEn("finError", error);
        }
    } catch {
        mostrarErrorEn("finError", "No fue posible conectar con el servidor. Inténtalo nuevamente.");
    } finally {
        boton.disabled = false;
        boton.textContent = textoOriginal;
    }
}

async function extraerMensajeError(resp) {
    const texto = await resp.text();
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
