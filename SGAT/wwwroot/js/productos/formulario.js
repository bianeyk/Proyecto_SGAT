"use strict";

document.addEventListener("DOMContentLoaded", function () {

    const reglas = {
        "codigo-producto": /[^A-Za-z0-9_.-]/g,

        "nombre-producto": /[^a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s.,()/-]/g,

        "descripcion-producto": /[^a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s.,()/&'+-]/g
    };

    const campos = document.querySelectorAll(
        "[data-validacion]"
    );

    campos.forEach(function (campo) {

        const regla = reglas[campo.dataset.validacion];

        if (!regla) {
            return;
        }

        campo.addEventListener("keydown", function (evento) {

            if (evento.key === "*" ||
                evento.code === "NumpadMultiply") {

                evento.preventDefault();
            }
        });

        campo.addEventListener("input", function () {

            campo.value = campo.value.replace(regla, "");
        });
    });
});