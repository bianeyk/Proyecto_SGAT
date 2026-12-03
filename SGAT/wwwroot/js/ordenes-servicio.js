(() => {
    const boton = document.getElementById("buscarEquipoBoton");
    if (!boton) return;
    const entrada = document.getElementById("buscarEquipo");
    const lista = document.getElementById("IdEquipo");
    const mensaje = document.getElementById("mensajeEquipos");
    async function buscar() {
        const termino = entrada.value.trim();
        if (termino.length < 2 || termino.length > 100) {
            mensaje.textContent = "Escribe entre 2 y 100 caracteres.";
            return;
        }
        boton.disabled = true;
        try {
            const respuesta = await fetch(`${boton.dataset.url}?termino=${encodeURIComponent(termino)}`,
                { headers: { Accept: "application/json" } });
            if (!respuesta.ok || !respuesta.headers.get("content-type")?.includes("application/json"))
                throw new Error("No se pudo buscar. Verifica tu sesión o intenta más tarde.");
            const datos = await respuesta.json();
            const seleccionado = lista.selectedOptions[0];
            const valor = lista.value;
            lista.replaceChildren(new Option("Selecciona un equipo activo", ""));
            if (valor && seleccionado) lista.add(new Option(seleccionado.text, valor));
            for (const equipo of datos)
                if (String(equipo.id) !== valor) lista.add(new Option(equipo.nombre, equipo.id));
            lista.value = valor;
            mensaje.textContent = `${datos.length} coincidencias (máximo 20).`;
        } catch (error) {
            mensaje.textContent = error.message;
        } finally {
            boton.disabled = false;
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
