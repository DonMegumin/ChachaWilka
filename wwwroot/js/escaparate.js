function normalizar(texto) {
    return texto.toLowerCase().normalize("NFD").replace(/\p{M}/gu, "").trim();
}

function iniciarColeccion(principal, coleccion, signal) {
    const ficha = principal.querySelector("[data-ficha]");
    const admiteFicha = typeof ficha.showModal === "function";
    const resultado = principal.querySelector("[data-resultado]");
    for (const boton of coleccion.querySelectorAll("[data-abrir-ficha]")) boton.hidden = !admiteFicha;
    const sincronizarGaleria = prepararGaleria(coleccion, signal);
    const control = coleccion.querySelector("[data-busqueda]");
    if (control) {
        const campo = control.querySelector("input");
        const vacio = coleccion.querySelector("[data-sin-resultados]");
        const productos = Array.from(coleccion.querySelectorAll(".producto"), tarjeta => ({
            tarjeta, texto: normalizar(tarjeta.querySelector(".producto-texto").textContent)
        }));
        let anunciarBusqueda;
        control.hidden = false;
        function buscar() {
            const terminos = normalizar(campo.value).split(/\s+/);
            let visibles = 0;
            for (const { tarjeta, texto } of productos) {
                tarjeta.hidden = !terminos.every(termino => texto.includes(termino));
                if (!tarjeta.hidden) visibles++;
            }
            vacio.hidden = visibles > 0;
            sincronizarGaleria?.();
            clearTimeout(anunciarBusqueda);
            anunciarBusqueda = setTimeout(() => {
                resultado.textContent = visibles === 1 ? "1 sabor encontrado." : `${visibles} sabores encontrados.`;
            }, 180);
        }
        campo.addEventListener("input", buscar);
        signal.addEventListener("abort", () => clearTimeout(anunciarBusqueda), { once: true });
        if (campo.value) buscar();
    }
    sincronizarGaleria?.();

    function abrirFicha(producto) {
        const foto = producto.querySelector(".producto-foto img, .marca-sola").cloneNode(true);
        if (foto instanceof HTMLImageElement) foto.loading = "eager";
        ficha.querySelector("[data-ficha-foto]").replaceChildren(foto);
        ficha.querySelector("#ficha-nombre").textContent = producto.querySelector("h3").textContent;
        ficha.querySelector("[data-ficha-categoria]").textContent = producto.querySelector(".detalle-categoria").textContent;
        ficha.querySelector("[data-ficha-descripcion]").textContent = producto.querySelector("h3 + p").textContent;
        const acciones = producto.querySelector(".producto-acciones").cloneNode(true);
        const comprar = acciones.querySelector("button");
        if (comprar) {
            comprar.className = "boton boton-primario";
            comprar.textContent = "Añadir a la cesta";
        }
        ficha.querySelector("[data-ficha-acciones]").replaceChildren(...acciones.children);
        ficha.showModal();
    }
    ficha.addEventListener("click", evento => {
        if (evento.target === ficha) ficha.close();
    });

    principal.addEventListener("click", evento => {
        const abrir = evento.target.closest("[data-abrir-ficha]");
        if (abrir && admiteFicha) abrirFicha(abrir.closest(".producto"));
    });
}

function prepararGaleria(coleccion, signal) {
    const controles = coleccion.querySelector(".controles-galeria");
    if (!controles) return;
    const tira = coleccion.querySelector(".productos");
    const [anterior, siguiente] = controles.querySelectorAll("button");
    function sincronizar() {
        const limite = tira.scrollWidth - tira.clientWidth;
        controles.hidden = limite < 2;
        anterior.disabled = tira.scrollLeft <= 2;
        siguiente.disabled = tira.scrollLeft >= limite - 2;
    }
    controles.addEventListener("click", evento => {
        const boton = evento.target.closest("[data-avance]");
        if (!boton) return;
        const tarjeta = tira.querySelector(".producto:not([hidden])");
        if (!tarjeta) return;
        const paso = tarjeta.getBoundingClientRect().width + parseFloat(getComputedStyle(tira).columnGap);
        const cantidad = Math.max(1, Math.floor(tira.clientWidth / paso));
        tira.scrollBy({ left: Number(boton.dataset.avance) * paso * cantidad, behavior: document.documentElement.dataset.movimiento === "reducido" ? "instant" : "smooth" });
    });
    tira.addEventListener("scroll", sincronizar, { passive: true });
    if ("ResizeObserver" in window) {
        const observador = new ResizeObserver(sincronizar);
        observador.observe(tira);
        signal.addEventListener("abort", () => observador.disconnect(), { once: true });
    }
    return sincronizar;
}

function iniciarEscena(escena) {
    const selector = escena.querySelector(".escena-selector");
    const botones = [...selector.querySelectorAll("button")];
    const slides = [...escena.querySelectorAll("[data-slide]")];
    function elegirEscena(indice) {
        slides.forEach((slide, posicion) => {
            const actual = posicion === indice;
            slide.classList.toggle("actual", actual);
            slide.inert = !actual;
            slide.setAttribute("aria-hidden", String(!actual));
            botones[posicion].setAttribute("aria-pressed", String(actual));
        });
        escena.dataset.saborActual = String(indice);
    }
    elegirEscena(Number(escena.dataset.saborActual || 0));
    selector.hidden = false;
    selector.addEventListener("click", evento => {
        const boton = evento.target.closest("button");
        if (!boton || boton.getAttribute("aria-pressed") === "true") return;
        elegirEscena(Number(boton.dataset.escenaIndice));
    });
}
