"use strict";

// Al elegir Cancelado, el comentario pasa a ser el motivo y es obligatorio. El servidor también lo exige.
(() => {
    const estado = document.getElementById("IdEstadoServicio");
    const comentario = document.getElementById("Comentario");
    if (!estado || !comentario) return;

    function actualizar() {
        const obligatorio = estado.value === comentario.dataset.obligatorioSiValor;
        comentario.required = obligatorio;
        document.getElementById("comentarioObligatorio")?.classList.toggle("d-none", !obligatorio);
        validar();
    }

    function validar() {
        const vacio = comentario.required && comentario.value.trim() === "";
        comentario.setCustomValidity(vacio ? "Escribe el motivo de la cancelación." : "");
    }

    estado.addEventListener("change", actualizar);
    comentario.addEventListener("input", validar);
    actualizar();
})();

// Entregar sin cobro algo que tiene precio exige el motivo. El servidor también lo exige.
(() => {
    const estado = document.getElementById("IdEstadoServicio");
    const motivo = document.getElementById("MotivoSinCobro");
    if (!estado || !motivo) return;

    const actualizar = () => { motivo.required = estado.value === motivo.dataset.obligatorioSiValor; };
    estado.addEventListener("change", actualizar);
    actualizar();
})();
