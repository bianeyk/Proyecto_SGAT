"use strict";

(() => {
    const formulario = document.getElementById("formCompra");
    const lineas = document.getElementById("lineasCompra");
    if (!formulario || !lineas) return;

    const pesos = new Intl.NumberFormat("es-CO", { style: "currency", currency: "COP", minimumFractionDigits: 2 });
    const todas = () => [...lineas.querySelectorAll(".linea-compra")];

    // El servidor lee las líneas por su posición, sin saltos.
    function renumerar() {
        todas().forEach((linea, indice) => {
            for (const campo of linea.querySelectorAll("[name]")) {
                campo.name = campo.name.replace(/Lineas\[\d+\]/, `Lineas[${indice}]`);
                const id = campo.id.replace(/Lineas_\d+__/, `Lineas_${indice}__`);
                linea.querySelector(`label[for="${campo.id}"]`)?.setAttribute("for", id);
                campo.id = id;
            }
            linea.querySelector("[data-quitar]").disabled = todas().length === 1;
        });
    }

    // El resumen se muestra al confirmar: una compra recibida todavía no se puede corregir.
    function resumir() {
        let unidades = 0;
        let centavos = 0;
        for (const linea of todas()) {
            const cantidad = Number(linea.querySelector("[data-cantidad]").value) || 0;
            unidades += cantidad;
            centavos += cantidad * Math.round((Number(linea.querySelector("[data-costo]").value) || 0) * 100);
        }
        const total = pesos.format(centavos / 100);
        const textoUnidades = `${unidades} ${unidades === 1 ? "unidad" : "unidades"}`;
        const proveedor = document.getElementById("IdProveedor").selectedOptions[0];
        document.getElementById("totalCompra").textContent = total;
        document.getElementById("unidadesCompra").textContent = textoUnidades;
        formulario.dataset.confirmacion = `Vas a ingresar ${textoUnidades} por ${total}`
            + `${proveedor?.value ? `, de ${proveedor.textContent.trim()}` : ""}. `
            + "Revisa cantidades y costos: después no se pueden editar.";
    }

    document.getElementById("agregarLinea").addEventListener("click", () => {
        const nueva = todas()[0].cloneNode(true);
        for (const campo of nueva.querySelectorAll("select, textarea")) campo.value = "";
        for (const campo of nueva.querySelectorAll("input")) campo.value = campo.matches("[data-cantidad]") ? "1" : "0";
        for (const aviso of nueva.querySelectorAll(".text-danger")) aviso.textContent = "";
        lineas.append(nueva);
        renumerar();
        resumir();
        nueva.querySelector("select").focus();
    });

    lineas.addEventListener("click", evento => {
        const boton = evento.target.closest("[data-quitar]");
        if (!boton || todas().length === 1) return;
        boton.closest(".linea-compra").remove();
        renumerar();
        resumir();
    });

    formulario.addEventListener("input", resumir);
    formulario.addEventListener("change", resumir);
    renumerar();
    resumir();
})();
