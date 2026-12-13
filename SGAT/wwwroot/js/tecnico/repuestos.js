"use strict";

// Busca repuestos con existencias y deja elegir la unidad. El servidor decide si se puede reservar.
(() => {
    const formulario = document.getElementById("formRepuesto");
    if (!formulario) return;

    const termino = document.getElementById("buscarRepuesto");
    const boton = document.getElementById("btnBuscarRepuesto");
    const aviso = document.getElementById("avisoRepuesto");
    const opciones = document.getElementById("opcionesRepuesto");
    const producto = document.getElementById("idProductoRepuesto");
    const unidad = document.getElementById("idUnidadRepuesto");
    const pesos = new Intl.NumberFormat("es-CO", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    async function consultar(url) {
        const respuesta = await fetch(url, { headers: { Accept: "application/json" } });
        if (respuesta.status === 429) throw new Error("Hiciste muchas búsquedas seguidas. Espera un momento.");
        if (!respuesta.ok) throw new Error("No se pudo consultar. Inténtalo de nuevo.");
        return respuesta.json();
    }

    async function cargarUnidades() {
        const id = producto.value;
        unidad.replaceChildren(new Option("La más antigua", ""));
        try {
            const unidades = await consultar(`/api/tecnico/repuestos/${encodeURIComponent(id)}/unidades`);
            // Mientras llegaba la respuesta pudo elegirse otro repuesto.
            if (producto.value !== id) return;
            for (const u of unidades)
                unidad.add(new Option(u.serialFabricante ? `${u.serial} · fábrica ${u.serialFabricante}` : u.serial, u.idLoteProducto));
        } catch {
            aviso.textContent = "No se pudieron consultar las unidades. SGAT tomará la más antigua.";
        }
    }

    async function buscar() {
        const texto = termino.value.trim();
        opciones.classList.add("d-none");
        if (texto.length < 2) {
            aviso.textContent = "Escribe al menos 2 caracteres.";
            return;
        }
        boton.disabled = true;
        aviso.textContent = "Buscando...";
        try {
            const encontrados = await consultar(`/api/tecnico/repuestos?termino=${encodeURIComponent(texto)}`);
            producto.replaceChildren(...encontrados.map(p => new Option(
                `${p.nombre}${p.codigo ? ` (${p.codigo})` : ""} · ${p.disponibles} disponibles · $ ${pesos.format(p.precio)}`, p.idProducto)));
            aviso.textContent = encontrados.length === 0 ? "No hay repuestos disponibles con ese nombre o código."
                : encontrados.length === 20 ? "Se muestran los primeros 20. Escribe algo más preciso si no lo ves." : "";
            if (encontrados.length === 0) return;
            opciones.classList.remove("d-none");
            await cargarUnidades();
        } catch (error) {
            aviso.textContent = error instanceof TypeError ? "No hay conexión con el servidor." : error.message;
        } finally {
            boton.disabled = false;
        }
    }

    boton.addEventListener("click", buscar);
    producto.addEventListener("change", cargarUnidades);
    termino.addEventListener("keydown", evento => {
        if (evento.key !== "Enter") return;
        evento.preventDefault();
        if (!boton.disabled) buscar();
    });
})();
