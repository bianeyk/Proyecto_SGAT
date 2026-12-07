(() => {
    const formulario = document.querySelector(".sg-form-page form");
    if (!formulario) return;

    const activo = formulario.querySelector("#Activo");
    const aviso = document.querySelector("#clienteInactivoAviso");
    const nombre = formulario.querySelector("#Nombre");
    const documento = formulario.querySelector("#NumDocumento");
    const previewNombre = document.querySelector("[data-preview-name]");
    const previewDocumento = document.querySelector("[data-preview-document]");
    const previewIniciales = document.querySelector("[data-preview-initials]");
    const previewEstado = document.querySelector("[data-preview-status]");

    const actualizarAviso = () => {
        if (aviso && activo) aviso.classList.toggle("d-none", activo.checked);
    };

    activo?.addEventListener("change", actualizarAviso);
    actualizarAviso();

    const actualizarPreview = () => {
        const textoNombre = nombre?.value.trim() || "Nuevo cliente";
        const partes = textoNombre.split(/\s+/).filter(Boolean).slice(0, 2);
        const iniciales = partes.map((parte) => parte[0].toUpperCase()).join("") || "NC";
        if (previewNombre) previewNombre.textContent = textoNombre;
        if (previewDocumento) previewDocumento.textContent = documento?.value.trim() || "Sin documento";
        if (previewIniciales) previewIniciales.textContent = iniciales;
        if (previewEstado) {
            const estaActivo = !activo || activo.checked;
            previewEstado.classList.toggle("inactive", !estaActivo);
            previewEstado.querySelector("span:last-child").textContent = estaActivo ? "Activo" : "Inactivo";
        }
    };

    nombre?.addEventListener("input", actualizarPreview);
    documento?.addEventListener("input", actualizarPreview);
    activo?.addEventListener("change", actualizarPreview);
    actualizarPreview();

    formulario.addEventListener("submit", () => {
        const boton = formulario.querySelector("[data-submit-button]");
        if (!boton) return;
        boton.disabled = true;
        boton.querySelector(".submit-label")?.classList.add("d-none");
        boton.querySelector(".spinner-border")?.classList.remove("d-none");
    });

    formulario.querySelectorAll("input[data-validacion]").forEach((campo) => {
        campo.addEventListener("blur", () => {
            if (campo.readOnly) return;
            const valor = campo.value.trim();
            let valido = true;

            if (campo.dataset.validacion === "solo-numeros")
                valido = valor.length > 0 && /^\d+$/.test(valor);
            if (campo.dataset.validacion === "correo")
                valido = valor === "" || /^[^\s@@]+@[^\s@@]+\.[^\s@@]{2,}$/.test(valor);
            if (campo.dataset.validacion === "nombre-cliente")
                valido = valor.length > 0;

            campo.classList.toggle("is-valid", valido && valor.length > 0);
            campo.classList.toggle("is-invalid", !valido);
        });
    });
})();
