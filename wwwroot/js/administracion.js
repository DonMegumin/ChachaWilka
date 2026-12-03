document.querySelectorAll("[data-filtro-admin]").forEach(filtro => {
    const campo = filtro.querySelector("input");
    const estado = filtro.querySelector("[role=status]");
    const normalizar = texto => texto.normalize("NFD").replace(/\p{M}/gu, "").toLowerCase();
    const filas = Array.from(filtro.nextElementSibling.querySelectorAll("tbody tr"), fila => ({
        fila,
        texto: normalizar(fila.textContent)
    }));
    function filtrar() {
        const terminos = normalizar(campo.value.trim()).split(/\s+/);
        let visibles = 0;
        filas.forEach(({ fila, texto }) => {
            fila.hidden = !terminos.every(termino => texto.includes(termino));
            if (!fila.hidden) visibles++;
        });
        estado.textContent = visibles === 1 ? "1 resultado" : visibles + " resultados";
    }
    filtro.hidden = false;
    campo.addEventListener("input", filtrar);
    filtrar();
});
