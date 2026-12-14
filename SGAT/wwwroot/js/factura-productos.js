"use strict";

// Al elegir un producto propone su nombre, precio y garantía, y muestra sus unidades disponibles. El servidor decide.
(() => {
    const lineas = document.getElementById("lineas");
    const entregar = document.getElementById("opcionEntregar");
    if (!lineas) return;

    const campo = (linea, nombre) => linea.querySelector(`[name$=".${nombre}"]`);

    function actualizarEntrega() {
        const hay = [...lineas.querySelectorAll(".linea")].some(l => campo(l, "Tipo").value === "PRODUCTO");
        entregar?.classList.toggle("d-none", !hay);
    }

    // Con orden, la garantía del servicio la define ella. Sin servicios no hay nada general que cubrir.
    function actualizarGarantia() {
        const conOrden = Boolean(document.getElementById("IdOrdenServicio")?.value);
        const servicios = [...lineas.querySelectorAll(".linea")].some(l => campo(l, "Tipo").value === "SERVICIO");
        document.getElementById("garantiaServicios").classList.toggle("d-none", conOrden || !servicios);
        document.getElementById("GarantiaDias").disabled = conOrden || !servicios;
        document.getElementById("garantiaOrden").classList.toggle("d-none", !conOrden || !servicios);
    }

    function mostrarGarantia(linea) {
        const { garantia, garantiaMinima } = campo(linea, "IdProducto").selectedOptions[0]?.dataset ?? {};
        const dias = campo(linea, "GarantiaDias");
        dias.min = garantiaMinima ?? "1";
        dias.placeholder = garantia ?? "";
        linea.querySelector("[data-ayuda-garantia]").textContent = garantia
            ? `Vacío usa ${garantia}. Mínimo autorizado: ${garantiaMinima}.` : "";
    }

    function mostrarTipo(linea) {
        const esProducto = campo(linea, "Tipo").value === "PRODUCTO";
        const producto = campo(linea, "IdProducto");
        producto.required = esProducto;
        producto.disabled = !esProducto;
        // Un servicio sí puede ir sin costo.
        campo(linea, "PrecioUnitario").min = esProducto ? "0.01" : "0";
        if (!esProducto) producto.value = "";
        if (!producto.value) {
            campo(linea, "Unidades").replaceChildren();
            linea.querySelector(".unidades").classList.add("d-none");
            campo(linea, "GarantiaDias").value = "";
        }
        mostrarGarantia(linea);
        actualizarEntrega();
        actualizarGarantia();
    }

    async function cargarUnidades(linea, elegidas = []) {
        const id = campo(linea, "IdProducto").value;
        const lista = campo(linea, "Unidades");
        const aviso = linea.querySelector("[data-disponibles]");
        lista.replaceChildren();
        linea.querySelector(".unidades").classList.toggle("d-none", !id);
        if (!id) return;

        aviso.textContent = "Buscando unidades...";
        try {
            const respuesta = await fetch(`/Facturas/Unidades?idProducto=${encodeURIComponent(id)}`, { headers: { Accept: "application/json" } });
            if (!respuesta.ok) throw new Error();
            const unidades = await respuesta.json();
            // Mientras llegaba la respuesta pudo elegirse otro producto.
            if (campo(linea, "IdProducto").value !== id) return;
            for (const u of unidades) {
                const texto = u.serialFabricante ? `${u.serial} · fábrica ${u.serialFabricante}` : u.serial;
                lista.add(new Option(texto, u.idLoteProducto, false, elegidas.includes(String(u.idLoteProducto))));
            }
            campo(linea, "Cantidad").max = String(unidades.length);
            aviso.textContent = `${unidades.length} disponibles`;
        } catch {
            aviso.textContent = "No se pudieron consultar las unidades. SGAT tomará las más antiguas.";
        }
    }

    function proponer(linea) {
        const opcion = campo(linea, "IdProducto").selectedOptions[0];
        if (!opcion?.value) return;
        const descripcion = campo(linea, "Descripcion");
        // Reemplaza lo propuesto antes, nunca lo que escribió la persona.
        if (!["", linea.dataset.propuesta ?? ""].includes(descripcion.value.trim())) return;
        descripcion.value = opcion.dataset.nombre;
        linea.dataset.propuesta = opcion.dataset.nombre;
        campo(linea, "PrecioUnitario").value = opcion.dataset.precio;
        if (!campo(linea, "Cantidad").value || campo(linea, "Cantidad").value === "0") campo(linea, "Cantidad").value = "1";
        lineas.dispatchEvent(new Event("input"));
    }

    lineas.addEventListener("change", evento => {
        const linea = evento.target.closest(".linea");
        if (!linea) return;
        if (evento.target.name.endsWith(".Tipo")) {
            campo(linea, "Cantidad").removeAttribute("max");
            mostrarTipo(linea);
        } else if (evento.target.name.endsWith(".IdProducto")) {
            proponer(linea);
            campo(linea, "GarantiaDias").value = "";
            mostrarTipo(linea);
            cargarUnidades(linea);
        } else if (evento.target.name.endsWith(".Unidades")) {
            const elegidas = evento.target.selectedOptions.length;
            if (elegidas > Number(campo(linea, "Cantidad").value)) {
                campo(linea, "Cantidad").value = String(elegidas);
                lineas.dispatchEvent(new Event("input"));
            }
        }
    });

    // Las líneas nuevas las crea factura-formulario.js a partir de una plantilla, y factura-orden.js cambia el tipo.
    new MutationObserver(cambios => {
        for (const nodo of cambios.flatMap(c => [...c.addedNodes])) {
            if (nodo instanceof HTMLElement && nodo.matches(".linea")) {
                delete nodo.dataset.propuesta;
                mostrarTipo(nodo);
            }
        }
        actualizarEntrega();
        actualizarGarantia();
    }).observe(lineas, { childList: true });
    document.getElementById("IdOrdenServicio")?.addEventListener("change", () => lineas.querySelectorAll(".linea").forEach(mostrarTipo));

    for (const linea of lineas.querySelectorAll(".linea")) {
        mostrarTipo(linea);
        if (campo(linea, "IdProducto").value) cargarUnidades(linea, (linea.dataset.elegidas ?? "").split(","));
    }
})();
