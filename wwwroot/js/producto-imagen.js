(() => {
    const contenedor = document.querySelector('[data-vista-imagen]');
    const existente = document.querySelector('#Imagen');
    const archivo = document.querySelector('#ImagenNueva');
    if (!contenedor || !existente || !archivo) return;

    const imagen = contenedor.querySelector('img');
    const vacia = contenedor.querySelector('[data-vista-vacia]');
    const nombre = document.querySelector('#Nombre');
    const precio = document.querySelector('#Precio');
    const nombreVista = contenedor.querySelector('[data-vista-nombre]');
    const precioVista = contenedor.querySelector('[data-vista-precio]');
    let urlTemporal = null;

    function actualizar() {
        if (urlTemporal) URL.revokeObjectURL(urlTemporal);
        urlTemporal = null;
        const seleccionado = archivo.files[0];
        if (seleccionado && ['image/jpeg', 'image/png'].includes(seleccionado.type) && seleccionado.size <= 5 * 1024 * 1024) {
            urlTemporal = URL.createObjectURL(seleccionado);
        }
        const origen = seleccionado ? urlTemporal : existente.value ? contenedor.dataset.carpeta + encodeURIComponent(existente.value) : null;
        imagen.hidden = !origen;
        vacia.hidden = !!origen;
        if (origen) imagen.src = origen;
        else imagen.removeAttribute('src');
        vacia.textContent = seleccionado ? 'Elige una imagen JPG o PNG de hasta 5 MB.' : 'Selecciona una imagen para verla aquí.';
    }

    existente.addEventListener('change', actualizar);
    archivo.addEventListener('change', actualizar);
    function actualizarDatos() {
        nombreVista.textContent = nombre.value.trim() || 'Nombre del producto';
        const importe = Number(precio.value);
        precioVista.textContent = precio.value && Number.isFinite(importe) && importe > 0 ? `S/ ${importe.toFixed(2)}` : 'Precio por definir';
    }
    nombre.addEventListener('input', actualizarDatos);
    precio.addEventListener('input', actualizarDatos);
    imagen.addEventListener('error', () => { imagen.hidden = true; vacia.hidden = false; vacia.textContent = 'No se pudo mostrar la imagen seleccionada.'; });
    actualizar();
    actualizarDatos();
})();
