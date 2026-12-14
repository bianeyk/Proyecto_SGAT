(() => {
    'use strict';
    const opcion = document.getElementById('FacturaElectronica');
    const elemento = document.getElementById('datos-factus-modal');
    if (!opcion || !elemento) return;

    const modal = new bootstrap.Modal(elemento);
    let continuar = false;
    const abrir = () => {
        continuar = false;
        modal.show();
    };
    opcion.addEventListener('change', () => {
        if (opcion.checked) abrir();
    });
    elemento.addEventListener('hidden.bs.modal', () => {
        if (!continuar) opcion.checked = false;
        opcion.focus();
    });
    elemento.addEventListener('shown.bs.modal', () => {
        document.getElementById('CodigoDocumentoCliente').focus();
    });
    for (const id of ['cancelar-datos-factus', 'cerrar-datos-factus']) {
        document.getElementById(id).addEventListener('click', () => modal.hide());
    }
    document.getElementById('continuar-datos-factus').addEventListener('click', () => {
        continuar = true;
        modal.hide();
    });

    const organizacion = document.getElementById('CodigoOrganizacionLegal');
    const actualizarOrganizacion = () => {
        elemento.querySelectorAll('.campo-juridica').forEach(x =>
            x.classList.toggle('d-none', organizacion.value !== '1'));
        elemento.querySelectorAll('.campo-natural').forEach(x =>
            x.classList.toggle('d-none', organizacion.value !== '2'));
    };
    organizacion.addEventListener('change', actualizarOrganizacion);
    actualizarOrganizacion();
    if (opcion.checked) abrir();

    const municipio = document.getElementById('municipioFactusSelector');
    const codigoMunicipio = document.getElementById('CodigoMunicipioCliente');
    if (municipio && codigoMunicipio) {
        fetch('/data/factus-municipios.json')
            .then(respuesta => respuesta.ok ? respuesta.json() : Promise.reject())
            .then(datos => {
                const municipios = Array.isArray(datos) ? datos : datos.municipalities;
                municipios
                    .sort((a, b) => `${a.department?.name} ${a.name}`.localeCompare(`${b.department?.name} ${b.name}`))
                    .forEach(item => {
                        const opcionMunicipio = document.createElement('option');
                        opcionMunicipio.value = item.code;
                        opcionMunicipio.textContent = `${item.name} — ${item.department?.name} (${item.code})`;
                        municipio.append(opcionMunicipio);
                    });
                municipio.value = codigoMunicipio.value;
            })
            .catch(() => {
                municipio.innerHTML = '<option value="">No se pudo cargar el catálogo</option>';
            });
        municipio.addEventListener('change', () => { codigoMunicipio.value = municipio.value; });
    }

    const lineas = document.getElementById('lineas');
    const plantilla = lineas.querySelector('.linea')?.cloneNode(true);
    const reindexar = () => {
        lineas.querySelectorAll('.linea').forEach((linea, indice) => {
            linea.querySelectorAll('[name]').forEach(campo => {
                campo.name = campo.name.replace(/Detalles\[\d+\]/, `Detalles[${indice}]`);
            });
        });
    };
    const actualizarTotales = () => {
        let subtotal = 0;
        let iva = 0;
        lineas.querySelectorAll('.linea').forEach(linea => {
            const cantidad = Number(linea.querySelector('.cantidad')?.value) || 0;
            const precio = Number(linea.querySelector('.precio')?.value) || 0;
            const importe = Math.round(cantidad * precio * 100) / 100;
            subtotal += importe;
            // El IVA solo va en la factura electrónica, con la tarifa elegida en cada línea.
            const tarifa = linea.querySelector('.iva');
            linea.querySelector('.linea-iva')?.classList.toggle('d-none', !opcion.checked);
            if (tarifa) tarifa.required = opcion.checked;
            if (opcion.checked) iva += Math.round(importe * (Number(tarifa?.value) || 0)) / 100;
        });
        const total = Math.round((subtotal + iva) * 100) / 100;
        const formato = new Intl.NumberFormat('es-CO', { style: 'currency', currency: 'COP', minimumFractionDigits: 2 });
        document.getElementById('subtotal-vista').textContent = formato.format(subtotal);
        document.getElementById('iva-vista').textContent = formato.format(iva);
        document.getElementById('iva-fila').classList.toggle('d-none', !opcion.checked);
        const vista = document.getElementById('total-vista');
        vista.textContent = formato.format(total);
        vista.dataset.valor = total.toFixed(2);
        lineas.dispatchEvent(new CustomEvent('total-cambiado'));
    };
    lineas.addEventListener('input', actualizarTotales);
    opcion.addEventListener('change', actualizarTotales);
    elemento.addEventListener('hidden.bs.modal', actualizarTotales);
    lineas.addEventListener('click', evento => {
        if (!evento.target.closest('.quitar')) return;
        evento.target.closest('.linea').remove();
        reindexar();
        actualizarTotales();
    });
    document.getElementById('agregar').addEventListener('click', () => {
        if (!plantilla) return;
        const linea = plantilla.cloneNode(true);
        linea.querySelectorAll('input:not([type="hidden"])').forEach(campo => {
            campo.value = campo.name.endsWith('.Cantidad') ? '1' : '';
        });
        linea.querySelectorAll('select').forEach(campo => { campo.selectedIndex = 0; });
        lineas.append(linea);
        reindexar();
        actualizarTotales();
    });
    actualizarTotales();
})();
