"use strict";

// Muestra las órdenes del cliente elegido y propone la línea de cobro. El servidor vuelve a comprobarlo todo.
(() => {
    const cliente = document.getElementById("IdCliente");
    const orden = document.getElementById("IdOrdenServicio");
    const lineas = document.getElementById("lineas");
    if (!cliente || !lineas || !(orden instanceof HTMLSelectElement)) return;

    function filtrar() {
        for (const opcion of orden.options) {
            const visible = opcion.value === "" || cliente.value === "" || opcion.dataset.cliente === cliente.value;
            opcion.hidden = !visible;
            opcion.disabled = !visible;
        }
        if (orden.selectedOptions[0]?.disabled) orden.value = "";
    }

    let propuesta = "";

    function proponer() {
        const elegida = orden.selectedOptions[0];
        if (!elegida?.value) return;
        cliente.value = elegida.dataset.cliente;
        filtrar();

        const primera = lineas.querySelector(".linea");
        const descripcion = primera?.querySelector('[name$=".Descripcion"]');
        // Reemplaza la propuesta anterior, nunca lo que escribió la persona.
        if (!descripcion || !["", propuesta].includes(descripcion.value.trim())) return;
        propuesta = `Servicio técnico, orden ${elegida.dataset.codigo}`;
        descripcion.value = propuesta;
        primera.querySelector('[name$=".Tipo"]').value = "SERVICIO";
        primera.querySelector(".cantidad").value = "1";
        primera.querySelector(".precio").value = elegida.dataset.costo;
        lineas.dispatchEvent(new Event("input"));
    }

    cliente.addEventListener("change", filtrar);
    orden.addEventListener("change", proponer);
    filtrar();
})();
