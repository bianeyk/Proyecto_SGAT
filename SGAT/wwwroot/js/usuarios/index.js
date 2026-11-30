"use strict";

document.addEventListener("DOMContentLoaded", function () {

    const tabla = document.getElementById("tablaUsuarios");

    if (!tabla) {
        return;
    }

    const tooltips = tabla.querySelectorAll(
        '[data-bs-toggle="tooltip"]'
    );

    tooltips.forEach(function (elemento) {
        bootstrap.Tooltip.getOrCreateInstance(elemento);
    });
});