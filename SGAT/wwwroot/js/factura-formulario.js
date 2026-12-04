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
        lineas.querySelectorAll('.linea').forEach(linea => {
            const cantidad = Number(linea.querySelector('.cantidad')?.value) || 0;
            const precio = Number(linea.querySelector('.precio')?.value) || 0;
            subtotal += cantidad * precio;
        });
        const formato = new Intl.NumberFormat('es-CO', { style: 'currency', currency: 'COP' });
        document.getElementById('subtotal-vista').textContent = formato.format(subtotal);
        document.getElementById('total-vista').textContent = formato.format(subtotal);
    };
    lineas.addEventListener('input', actualizarTotales);
    lineas.addEventListener('click', evento => {
        if (!evento.target.closest('.quitar')) return;
        evento.target.closest('.linea').remove();
        reindexar();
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
