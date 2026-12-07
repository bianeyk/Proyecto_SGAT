"use strict";

(() => {
    const boton = document.getElementById("buscarEquipoBoton");
    if (!boton) return;

    const entrada = document.getElementById("buscarEquipo");
    const lista = document.getElementById("IdEquipo");
    const mensaje = document.getElementById("mensajeEquipos");
    const textoOriginal = boton.innerHTML;

    function mostrarMensaje(texto, esError) {
        if (!mensaje) return;
        mensaje.textContent = texto;
        mensaje.classList.toggle("text-danger", Boolean(esError));
        mensaje.classList.toggle("text-muted", !esError);
    }

    async function buscar() {
        const termino = entrada.value.trim().replace(/\s+/g, " ");
        if (termino.length < 2 || termino.length > 100) {
            mostrarMensaje("Escribe entre 2 y 100 caracteres para buscar un equipo.", true);
            entrada.focus();
            return;
        }

        boton.disabled = true;
        boton.textContent = "Buscando...";
        mostrarMensaje("Buscando equipos...", false);

        try {
            const respuesta = await fetch(`${boton.dataset.url}?termino=${encodeURIComponent(termino)}`, {
                headers: { Accept: "application/json" }
            });

            if (respuesta.status === 429) {
                throw new Error("Has realizado muchas búsquedas seguidas. Espera unos segundos e inténtalo nuevamente.");
            }

            if (!respuesta.ok || !respuesta.headers.get("content-type")?.includes("application/json")) {
                throw new Error("No se pudo buscar. Verifica tu sesión o intenta más tarde.");
            }

            const datos = await respuesta.json();
            const seleccionado = lista.selectedOptions[0];
            const valor = lista.value;

            lista.replaceChildren(new Option("Selecciona un equipo activo", ""));
            if (valor && seleccionado) {
                lista.add(new Option(seleccionado.text, valor));
            }
            for (const equipo of datos) {
                if (String(equipo.id) !== valor) {
                    lista.add(new Option(equipo.nombre, equipo.id));
                }
            }
            lista.value = valor;

            if (datos.length === 0) {
                mostrarMensaje("No se encontraron equipos activos con ese criterio. Prueba con otro modelo, serial o cliente.", false);
            } else {
                mostrarMensaje(`Se encontraron ${datos.length} ${datos.length === 1 ? "coincidencia" : "coincidencias"} (máximo 20). Selecciona el equipo en la lista.`, false);
                lista.focus();
            }
        } catch (error) {
            mostrarMensaje(error.message || "Error inesperado al buscar equipos.", true);
        } finally {
            boton.disabled = false;
            boton.innerHTML = textoOriginal;
        }
    }

    boton.addEventListener("click", buscar);
    entrada.addEventListener("keydown", evento => {
        if (evento.key === "Enter") {
            evento.preventDefault();
            if (!boton.disabled) buscar();
        }
    });
})();
