// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Valida las búsquedas antes de enviarlas para mostrar un aviso amigable
// sin reemplazar la página actual por una respuesta BadRequest.
(function () {
    // Evita que la rueda del mouse o el gesto del touchpad cambien
    // accidentalmente los valores de los campos numéricos.
    document.addEventListener("wheel", function (evento) {
        if (document.activeElement?.matches('input[type="number"]')) {
            evento.preventDefault();
        }
    }, { passive: false });

    const formulariosBusqueda = document.querySelectorAll(
            'form.sg-buscador, form[data-validar-busqueda="true"]'
        );
    if (!formulariosBusqueda.length) return;

    formulariosBusqueda.forEach(function (formulario) {
        formulario.addEventListener("submit", function (evento) {
            const entrada = formulario.querySelector('input[name="termino" i]');
            if (!entrada) return;

            const termino = entrada.value.trim();

            const minimo = entrada.minLength > 0
                ? entrada.minLength
                : 2;

            const maximo = entrada.maxLength > 0
                ? entrada.maxLength
                : 100;

            if (termino.length === 0 ||
                (termino.length >= minimo &&
                    termino.length <= maximo)) {
                return;
            }

            evento.preventDefault();

            const mensaje = termino.length < minimo
                ? `El término de búsqueda debe tener al menos ${minimo} caracteres.`
                : `El término de búsqueda no puede superar los ${maximo} caracteres.`;
            mostrarAvisoBusqueda(mensaje);
            entrada.focus();
        });
    });

    function mostrarAvisoBusqueda(mensaje) {

        const avisoAnterior =
            document.getElementById("avisoBusqueda");

        avisoAnterior?.remove();

        const aviso = document.createElement("div");

        aviso.id = "avisoBusqueda";

        aviso.className =
            "alert alert-warning alert-dismissible fade show " +
            "position-fixed top-0 end-0 m-3 shadow sg-aviso-busqueda";

        aviso.setAttribute("role", "alert");

        const icono = document.createElement("i");

        icono.className = "bi bi-exclamation-triangle me-2";
        icono.setAttribute("aria-hidden", "true");

        const texto = document.createElement("span");

        texto.textContent = mensaje;

        const boton = document.createElement("button");

        boton.type = "button";
        boton.className = "btn-close";
        boton.setAttribute("aria-label", "Cerrar");

        boton.addEventListener("click", function () {
            aviso.remove();
        });

        aviso.append(icono, texto, boton);

        document.body.appendChild(aviso);

        window.setTimeout(function () {
            aviso.remove();
        }, 4000);
    }
})();

// Confirmación de operaciones mediante formularios.
document.addEventListener("submit", function (evento) {

    const formulario = evento.target;

    if (!(formulario instanceof HTMLFormElement)) {
        return;
    }

    const mensaje = formulario.dataset.confirmacion;

    if (mensaje && !window.confirm(mensaje)) {
        evento.preventDefault();
    }
});
// Envío automático de formularios al cambiar filtros.
(function () {

    const formularios = document.querySelectorAll(
        'form[data-filtros-automaticos="true"]'
    );

    formularios.forEach(function (formulario) {

        const filtros = formulario.querySelectorAll(
            'select[data-auto-submit="true"]'
        );

        filtros.forEach(function (filtro) {

            filtro.addEventListener("change", function () {

                formulario.requestSubmit();

            });

        });

    });

})();
