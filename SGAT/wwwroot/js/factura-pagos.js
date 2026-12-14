"use strict";

// Referencia obligatoria en transferencias y observación en OTRO. El servidor también lo exige.
// Sirve para el formulario de pagos y para lo recibido al crear una factura, que puede ser cero.
(() => {
    function enlazar(idMetodo, idReferencia, idObservacion, idValor) {
        const metodo = document.getElementById(idMetodo);
        const referencia = document.getElementById(idReferencia);
        const observacion = document.getElementById(idObservacion);
        const valor = idValor ? document.getElementById(idValor) : null;
        if (!metodo || !referencia || !observacion) return;

        const actualizar = () => {
            const recibe = !valor || Number(valor.value) > 0;
            referencia.required = recibe && metodo.value === "TRANSFERENCIA";
            observacion.required = recibe && metodo.value === "OTRO";
        };
        metodo.addEventListener("change", actualizar);
        valor?.addEventListener("input", actualizar);
        actualizar();
    }

    enlazar("Metodo", "Referencia", "Observacion");
    enlazar("MetodoPago", "ReferenciaPago", "ObservacionPago", "AbonoInicial");
})();
