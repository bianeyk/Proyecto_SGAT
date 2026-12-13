"use strict";

// Referencia obligatoria en transferencias y observación en OTRO. El servidor también lo exige.
(() => {
    const metodo = document.getElementById("Metodo");
    const referencia = document.getElementById("Referencia");
    const observacion = document.getElementById("Observacion");
    if (!metodo || !referencia || !observacion) return;

    const actualizar = () => {
        referencia.required = metodo.value === "TRANSFERENCIA";
        observacion.required = metodo.value === "OTRO";
    };
    metodo.addEventListener("change", actualizar);
    actualizar();
})();
