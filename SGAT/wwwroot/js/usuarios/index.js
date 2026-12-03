"use strict";

document.addEventListener("DOMContentLoaded", function () {
    const tabla = document.getElementById("tablaUsuarios");
    if (!tabla) {
        return;
    }

    const tooltips = tabla.querySelectorAll('[data-bs-toggle="tooltip"]');
    tooltips.forEach(function (elemento) {
        const instancia = bootstrap.Tooltip.getOrCreateInstance(elemento);
        elemento.addEventListener("click", function () {
            instancia.hide();
        });
    });
});
