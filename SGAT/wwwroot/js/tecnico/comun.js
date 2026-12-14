"use strict";

// Importe mayor o igual a 0 y con máximo dos decimales. No se redondea: se rechaza.
function esImporte(texto) {
    return /^\d+(\.\d{1,2})?$/.test(texto) && Number(texto) <= 99999999.99;
}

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
