"use strict";

// Envía datos a la API del Taller con el token antifalsificación de la página.
function enviarAlTaller(url, metodo, datos) {
    const token = document.querySelector(
        '#token-tecnico input[name="__RequestVerificationToken"]')?.value ?? "";

    return fetch(url, {
        method: metodo,
        headers: {
            "Content-Type": "application/json",
            "RequestVerificationToken": token
        },
        body: JSON.stringify(datos)
    });
}
