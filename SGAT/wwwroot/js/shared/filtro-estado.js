"use strict";

document.addEventListener("DOMContentLoaded", function () {

    const grupo = document.getElementById("filtroEstado");

    if (!grupo) {
        return;
    }

    const tabla = document.getElementById(grupo.dataset.tabla);

    if (!tabla) {
        return;
    }

    const filas = tabla.querySelectorAll("tbody tr");
    const contador = document.getElementById("visibles");
    const sinFiltro = document.getElementById("sinFiltro");
    const contenedorTabla = tabla.closest(".table-responsive");

    if (!contador || !sinFiltro || !contenedorTabla) {
        return;
    }

    grupo.addEventListener("click", function (evento) {

        const boton = evento.target.closest("button[data-filtro]");

        if (!boton) {
            return;
        }

        grupo.querySelectorAll("button[data-filtro]")
            .forEach(function (elemento) {

                elemento.setAttribute(
                    "aria-pressed",
                    elemento === boton ? "true" : "false"
                );
            });

        const filtro = boton.dataset.filtro;
        let visibles = 0;

        filas.forEach(function (fila) {

            const mostrar =
                filtro === "todos" ||
                fila.dataset.estado === filtro;

            fila.hidden = !mostrar;

            if (mostrar) {
                visibles++;
            }
        });

        contador.textContent = visibles;

        contenedorTabla.classList.toggle(
            "d-none",
            visibles === 0
        );

        sinFiltro.classList.toggle(
            "d-none",
            visibles !== 0
        );
    });
});