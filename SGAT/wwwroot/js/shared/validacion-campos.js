"use strict";

document.addEventListener("DOMContentLoaded", function () {

    const reglas = {

        "solo-numeros": /[^0-9]/g,

        "codigo-producto": /[^A-Za-z0-9_.-]/g,

        "nombre-cliente": /[^a-zA-ZáéíóúÁÉÍÓÚñÑüÜ .'-]/g,

        "nombre-producto": /[^a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s.,()\/-]/g,

        "texto-comercial": /[^a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s.,()\/&'+-]/g,

        "descripcion-producto": /[^a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s.,()\/&'+-]/g,

        "serial-equipo": /[^A-Za-z0-9._\/-]/g,

        "correo": /\*/g,

        "direccion": /[^a-zA-Z0-9áéíóúÁÉÍÓÚñÑüÜ\s#.,\/-]/g
    };

    const campos = document.querySelectorAll(
        "[data-validacion]"
    );

    campos.forEach(function (campo) {

        const tipo = campo.dataset.validacion;

        if (!Object.hasOwn(reglas, tipo)) {
            return;
        }

        const regla = reglas[tipo];

        campo.addEventListener("keydown", function (evento) {

            if (evento.key === "*" ||
                evento.code === "NumpadMultiply") {

                evento.preventDefault();
            }
        });

        campo.addEventListener("input", function () {

            let valor = campo.value.replace(regla, "");

            if (tipo === "correo") {
                valor = valor.trim();
            }

            if (campo.value !== valor) {
                campo.value = valor;
            }
        });
    });
});