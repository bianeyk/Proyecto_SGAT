"use strict";

(function () {
    // Evita que la rueda del mouse o el gesto del touchpad cambien
    // accidentalmente los valores de los campos numéricos.
    document.addEventListener("wheel", function (evento) {
        if (document.activeElement?.matches('input[type="number"]')) {
            evento.preventDefault();
        }
    }, { passive: false });

    // Token antiforgery para peticiones fetch de la misma aplicación.
    window.sgatAntiForgeryToken = function () {
        const campo = document.querySelector('input[name="__RequestVerificationToken"]');
        return campo ? campo.value : "";
    };

    // Validación amigable de búsquedas antes de enviar.
    const formulariosBusqueda = document.querySelectorAll(
        'form.sg-buscador, form[data-validar-busqueda="true"]'
    );

    formulariosBusqueda.forEach(function (formulario) {
        formulario.addEventListener("submit", function (evento) {
            const entrada = formulario.querySelector('input[name="termino" i]');
            if (!entrada) return;

            const termino = entrada.value.trim();
            const minimo = entrada.minLength > 0 ? entrada.minLength : 2;
            const maximo = entrada.maxLength > 0 ? entrada.maxLength : 100;

            if (termino.length === 0 || (termino.length >= minimo && termino.length <= maximo)) {
                return;
            }

            evento.preventDefault();

            const mensaje = termino.length < minimo
                ? `El término de búsqueda debe tener al menos ${minimo} caracteres.`
                : `El término de búsqueda no puede superar los ${maximo} caracteres.`;
            mostrarAvisoBusqueda(mensaje);
            entrada.focus();
        });
    });

    function mostrarAvisoBusqueda(mensaje) {
        const avisoAnterior = document.getElementById("avisoBusqueda");
        avisoAnterior?.remove();

        const aviso = document.createElement("div");
        aviso.id = "avisoBusqueda";
        aviso.className =
            "alert alert-warning alert-dismissible fade show " +
            "position-fixed top-0 end-0 m-3 shadow sg-aviso-busqueda";
        aviso.setAttribute("role", "alert");

        const icono = document.createElement("i");
        icono.className = "bi bi-exclamation-triangle me-2";
        icono.setAttribute("aria-hidden", "true");

        const texto = document.createElement("span");
        texto.textContent = mensaje;

        const boton = document.createElement("button");
        boton.type = "button";
        boton.className = "btn-close";
        boton.setAttribute("aria-label", "Cerrar");
        boton.addEventListener("click", function () {
            aviso.remove();
        });

        aviso.append(icono, texto, boton);
        document.body.appendChild(aviso);

        window.setTimeout(function () {
            aviso.remove();
        }, 4000);
    }

    // Auto-envío para selectores de filtro marcados con data-auto-submit="true".
    document.addEventListener("change", function (evento) {
        const control = evento.target;
        if (!(control instanceof HTMLElement) || control.dataset.autoSubmit !== "true") {
            return;
        }
        const formulario = control.closest("form");
        if (formulario) {
            formulario.requestSubmit();
        }
    });

    // Alterna la visibilidad de campos de contraseña y mantiene el estado hasta nuevo clic.
    document.addEventListener("click", function (evento) {
        const boton = evento.target instanceof Element
            ? evento.target.closest("button[data-toggle-password]")
            : null;
        if (!boton) {
            return;
        }

        const campoId = boton.dataset.togglePassword;
        const campo = campoId
            ? document.getElementById(campoId)
            : boton.closest(".input-group")?.querySelector("input");

        if (!(campo instanceof HTMLInputElement)) {
            return;
        }

        const mostrar = campo.type === "password";
        campo.type = mostrar ? "text" : "password";
        boton.setAttribute("aria-pressed", mostrar ? "true" : "false");
        boton.setAttribute("aria-label", mostrar ? "Ocultar contraseña" : "Mostrar contraseña");
        boton.setAttribute("title", mostrar ? "Ocultar contraseña" : "Mostrar contraseña");

        const icono = boton.querySelector("i");
        if (icono) {
            icono.classList.toggle("bi-eye", !mostrar);
            icono.classList.toggle("bi-eye-slash", mostrar);
        }
    });

    // Evita recorte de menús desplegables dentro de tablas (.table-responsive / .sg-panel).
    document.addEventListener("DOMContentLoaded", function () {
        if (typeof bootstrap === "undefined" || !bootstrap.Dropdown) {
            return;
        }
        document.querySelectorAll('.sg-panel .dropdown-toggle, .table-responsive .dropdown-toggle').forEach(function (toggle) {
            bootstrap.Dropdown.getOrCreateInstance(toggle, {
                popperConfig: function (defaultConfig) {
                    return Object.assign({}, defaultConfig, { strategy: "fixed" });
                }
            });
        });
    });
})();

// Confirmación de operaciones mediante formularios (modal Bootstrap global).
(function () {
    let formularioPendiente = null;

    document.addEventListener("submit", function (evento) {
        const formulario = evento.target;
        if (!(formulario instanceof HTMLFormElement)) {
            return;
        }

        if (formulario.dataset.confirmado === "true") {
            delete formulario.dataset.confirmado;
            return;
        }

        let mensaje = formulario.dataset.confirmacion;

        // Confirmación condicional por valor seleccionado (ej. estado CANCELADO).
        if (!mensaje && formulario.dataset.confirmacionSiValor) {
            const selector = formulario.dataset.confirmacionCampo;
            const campo = selector ? formulario.querySelector(selector) : null;
            if (campo && campo.value === formulario.dataset.confirmacionSiValor) {
                mensaje = formulario.dataset.confirmacionMensaje || "¿Desea continuar con esta acción?";
            }
        }

        if (!mensaje) {
            return;
        }

        const modalEl = document.getElementById("modalConfirmacionGlobal");
        const mensajeEl = document.getElementById("modalConfirmacionGlobalMensaje");

        if (!modalEl || !mensajeEl || typeof bootstrap === "undefined") {
            if (!window.confirm(mensaje)) {
                evento.preventDefault();
            }
            return;
        }

        evento.preventDefault();
        formularioPendiente = formulario;
        mensajeEl.textContent = mensaje;

        const btnConfirmar = document.getElementById("btnConfirmarAccionGlobal");
        if (btnConfirmar) {
            const esPositiva = /activar|reactivar/i.test(mensaje) && !/inactivar|desactivar|cancelar|baja/i.test(mensaje);
            btnConfirmar.className = esPositiva ? "btn btn-success" : "btn btn-danger";
        }

        bootstrap.Modal.getOrCreateInstance(modalEl).show();
    });

    document.addEventListener("DOMContentLoaded", function () {
        const modalEl = document.getElementById("modalConfirmacionGlobal");
        const btnConfirmar = document.getElementById("btnConfirmarAccionGlobal");
        if (!modalEl || !btnConfirmar) {
            return;
        }

        btnConfirmar.addEventListener("click", function () {
            if (!formularioPendiente) {
                return;
            }
            const formulario = formularioPendiente;
            formularioPendiente = null;
            formulario.dataset.confirmado = "true";
            bootstrap.Modal.getOrCreateInstance(modalEl).hide();
            formulario.submit();
        });

        modalEl.addEventListener("hidden.bs.modal", function () {
            formularioPendiente = null;
        });
    });

    // Respaldo CSP-compatible: si jQuery Unobtrusive no cargó, habilita validación HTML5 nativa.
    document.addEventListener("DOMContentLoaded", function () {
        if (window.jQuery && window.jQuery.validator) {
            return;
        }
        document.querySelectorAll("form[novalidate]").forEach(function (formulario) {
            formulario.removeAttribute("novalidate");
        });
    });
})();
