function normalizar(texto) {
    return texto.toLowerCase().normalize("NFD").replace(/\p{M}/gu, "").trim();
}

function iniciarColeccion(principal, coleccion, signal) {
    const ficha = principal.querySelector("[data-ficha]");
    const admiteFicha = typeof ficha.showModal === "function";
    const resultado = principal.querySelector("[data-resultado]");
    for (const boton of coleccion.querySelectorAll("[data-abrir-ficha]")) boton.hidden = !admiteFicha;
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
            clearTimeout(anunciarBusqueda);
            anunciarBusqueda = setTimeout(() => {
                resultado.textContent = visibles === 1 ? "1 sabor encontrado." : `${visibles} sabores encontrados.`;
            }, 180);
        }
        campo.addEventListener("input", buscar);
        signal.addEventListener("abort", () => clearTimeout(anunciarBusqueda), { once: true });
        if (campo.value) buscar();
    }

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

function iniciarEscena(escena) {
    const selector = escena.querySelector(".escena-selector");
    if (!selector) return;
    const botones = [...selector.querySelectorAll("[data-escena-indice]")];
    const slides = [...escena.querySelectorAll("[data-slide]")];
    function elegirEscena(indice) {
        const foto = slides[indice].querySelector("img[data-src]");
        if (foto?.dataset.src) {
            const versionMovil = slides[indice].querySelector("source[data-srcset]");
            versionMovil.srcset = versionMovil.dataset.srcset;
            foto.src = foto.dataset.src;
            delete foto.dataset.src;
            delete versionMovil.dataset.srcset;
        }
        slides.forEach((slide, posicion) => {
            const actual = posicion === indice;
            slide.classList.toggle("actual", actual);
            slide.inert = !actual;
            slide.setAttribute("aria-hidden", String(!actual));
            botones[posicion].setAttribute("aria-pressed", String(actual));
        });
        escena.dataset.saborActual = String(indice);
    }
    const anterior = Number(escena.dataset.saborActual || 0);
    elegirEscena(botones[anterior] ? anterior : 0);
    selector.parentElement.hidden = false;
    selector.addEventListener("click", evento => {
        const boton = evento.target.closest("button");
        if (!boton || boton.getAttribute("aria-pressed") === "true") return;
        const indice = Number(boton.dataset.escenaIndice);
        escena.dataset.direccion = indice < Number(escena.dataset.saborActual) ? "anterior" : "siguiente";
        elegirEscena(indice);
    });
}
