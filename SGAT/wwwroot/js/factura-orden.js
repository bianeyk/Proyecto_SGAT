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
        proponerPrecio();
        lineas.dispatchEvent(new Event("input"));
    }

    let precioPropuesto = "";

    // El valor de la orden ya incluye impuestos: con IVA, el precio de la línea es la base.
    function proponerPrecio() {
        const elegida = orden.selectedOptions[0];
        const precio = lineas.querySelector(".linea .precio");
        if (!elegida?.value || !precio || !["", "0", "0.00", "0,00", precioPropuesto].includes(precio.value)
            && precio.value !== elegida.dataset.costo) return;
        const electronica = document.getElementById("FacturaElectronica")?.checked;
        const tarifa = electronica ? Number(lineas.querySelector(".linea .iva")?.value) || 0 : 0;
        precioPropuesto = (Number(elegida.dataset.costo) / (1 + tarifa / 100)).toFixed(2);
        precio.value = precioPropuesto;
    }

    function compararTotal() {
        const aviso = document.getElementById("diferencia-orden");
        const total = Number(document.getElementById("total-vista")?.dataset.valor);
        const elegida = orden.selectedOptions[0];
        if (!aviso) return;
        if (!elegida?.value) { aviso.textContent = ""; return; }
        const formato = new Intl.NumberFormat("es-CO", { style: "currency", currency: "COP", minimumFractionDigits: 2 });
        const diferencia = Math.round((total - Number(elegida.dataset.costo)) * 100) / 100;
        aviso.classList.toggle("text-danger", diferencia !== 0);
        aviso.textContent = diferencia === 0
            ? "Coincide con el valor final de la orden."
            : `No coincide con la orden (${formato.format(Number(elegida.dataset.costo))}): ${formato.format(Math.abs(diferencia))} ${diferencia > 0 ? "de más" : "de menos"}.`
                + (Math.abs(diferencia) <= 0.01 ? " Es redondeo del IVA: reparte el valor en dos líneas." : "");
        if (Number(elegida.dataset.pagado) > 0)
            aviso.textContent += ` La orden ya tiene ${formato.format(Number(elegida.dataset.pagado))} pagados, que pasan a la factura.`;
    }

    lineas.addEventListener("change", evento => {
        if (!evento.target.matches(".iva") || evento.target !== lineas.querySelector(".linea .iva")) return;
        proponerPrecio();
        lineas.dispatchEvent(new Event("input"));
    });
    lineas.addEventListener("total-cambiado", compararTotal);
    orden.addEventListener("change", compararTotal);
    document.getElementById("pago-completo")?.addEventListener("click", () => {
        const abono = document.getElementById("AbonoInicial");
        const pagado = Number(orden.selectedOptions[0]?.dataset.pagado) || 0;
        const total = Number(document.getElementById("total-vista")?.dataset.valor) || 0;
        abono.value = Math.max(0, total - pagado).toFixed(2);
        abono.dispatchEvent(new Event("input"));
    });

    cliente.addEventListener("change", filtrar);
    orden.addEventListener("change", proponer);
    filtrar();
    compararTotal();
})();
