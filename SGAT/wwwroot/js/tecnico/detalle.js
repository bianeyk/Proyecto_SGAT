"use strict";

document.addEventListener("DOMContentLoaded", function () {

    const boton = document.getElementById("btnGuardarNota");

    if (!boton) {
        return;
    }

    boton.addEventListener("click", function () {

        const ordenId = Number(boton.dataset.ordenId);

        if (!Number.isSafeInteger(ordenId) || ordenId <= 0) {
            alert("El identificador de la orden no es válido.");
            return;
        }

        agregarNotaRapida(ordenId);
    });
});

async function agregarNotaRapida(ordenId) {

    const input = document.getElementById("nuevaNotaInput");

    if (!input) {
        return;
    }

    const nota = input.value.trim();

    if (!nota) {
        alert("Por favor escribe el contenido de la nota.");
        return;
    }

    try {

        const respuesta = await fetch("/api/tecnico/bitacora", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": document.querySelector("#token-tecnico input").value
            },
            body: JSON.stringify({
                ordenId: ordenId,
                nota: nota
            })
        });

        if (respuesta.ok) {
            window.location.reload();
        } else {
            const error = await respuesta.text();
            alert("Error al agregar nota: " + error);
        }

    } catch (error) {

        alert("Error de conexión: " + error);
    }
}
