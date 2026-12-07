(() => {
    const raiz = document.documentElement;
    const cabecera = document.querySelector(".cabecera");
    const aviso = document.querySelector("[data-estado-navegacion]");
    let principal = document.getElementById("contenido");
    let cicloVista;
    let solicitud;
    let entradaAnimada;
    let paginaVisible = new URL(location.href);
    let entradaVisible;
    let secuencia = 0;
    const memoria = new Map();

    function iniciarVista() {
        cicloVista?.abort();
        cicloVista = new AbortController();
        const { signal } = cicloVista;
        const caja = principal.querySelector("[data-combo]");
        const confirmar = principal.querySelector("[data-enviar]");
        const copiarYape = principal.querySelector("[data-copiar-yape]");
        const coleccion = principal.querySelector(".coleccion");
        const escena = principal.querySelector("[data-escena]");
        if (caja) iniciarCaja(caja, signal);
        if (confirmar) iniciarConfirmacion(confirmar, signal);
        if (copiarYape) iniciarCopiaYape(copiarYape, signal);
        if (coleccion) iniciarColeccion(principal, coleccion, signal);
        if (escena) iniciarEscena(escena);
        observarMovimiento(principal, signal);
    }

    function iniciarCopiaYape(boton, signal) {
        const numero = principal.querySelector("#numero-yape");
        const estado = principal.querySelector("[data-copia-yape]");
        boton.hidden = false;
        boton.addEventListener("click", async () => {
            try {
                await navigator.clipboard.writeText(numero.textContent.trim());
                estado.textContent = "Número copiado.";
            } catch {
                const seleccion = window.getSelection();
                const rango = document.createRange();
                rango.selectNodeContents(numero);
                seleccion?.removeAllRanges();
                seleccion?.addRange(rango);
                estado.textContent = "Selecciona y copia el número de Yape manualmente.";
            }
        }, { signal });
    }
    iniciarVista();

    if (!document.body.dataset.vistaLocal) return;
    const claveEntrada = () => crypto.randomUUID?.() ?? String(++secuencia);
    entradaVisible = history.state?.chachaEntrada || claveEntrada();
    history.replaceState({ ...history.state, chachaEntrada: entradaVisible }, "");
    history.scrollRestoration = "manual";
    const rutas = /^\/(?:home(?:\/(?:index|coleccion|cajas|recojo|privacy))?|cesta(?:\/(?:index|combo))?|login\/(?:login|registro|cuenta)|pedidos(?:\/index|\/detalle\/\d+)?)?\/?$/i;

    function pertenece(url) {
        return url.origin === location.origin && rutas.test(url.pathname) && !url.searchParams.has("soloColeccion");
    }

    function recordarVista() {
        memoria.set(entradaVisible, {
            y: scrollY,
            busqueda: principal.querySelector("[data-busqueda] input")?.value,
            escena: principal.querySelector("[data-escena]")?.dataset.saborActual,
            caja: Array.from(principal.querySelectorAll("[data-combo] select[name=seleccion]"), select => select.value)
        });
        if (memoria.size > 48) memoria.delete(memoria.keys().next().value);
    }

    function restaurarVista(dato) {
        if (!dato) return;
        const campo = principal.querySelector("[data-busqueda] input");
        if (campo && dato.busqueda) campo.value = dato.busqueda;
        const escena = principal.querySelector("[data-escena]");
        if (escena && dato.escena) escena.dataset.saborActual = dato.escena;
        principal.querySelectorAll("[data-combo] select[name=seleccion]").forEach((select, indice) => {
            if (Array.from(select.options).some(opcion => opcion.value === dato.caja[indice])) select.value = dato.caja[indice];
        });
    }

    function desplazar(destino, dato, behavior = "instant") {
        if (dato) {
            scrollTo({ top: dato.y, behavior: "instant" });
            return;
        }
        let ancla;
        try { ancla = document.getElementById(decodeURIComponent(destino.hash.slice(1))); } catch { }
        if (ancla) ancla.scrollIntoView({ behavior });
        else scrollTo({ top: 0, behavior });
    }

    async function cambiar(destino, historial) {
        solicitud?.abort();
        entradaAnimada?.cancel();
        document.dispatchEvent(new Event("navegacion:inicio"));
        const peticion = new AbortController();
        solicitud = peticion;
        const terminarCarga = cargaPagina.iniciar("Cargando sección…");
        cabecera.classList.add("navegando");
        try {
            const respuesta = await fetch(destino, { signal: peticion.signal, cache: "no-store" });
            if (!respuesta.ok || respuesta.redirected || !respuesta.headers.get("content-type")?.includes("text/html")) throw new Error();
            const pagina = new DOMParser().parseFromString(await respuesta.text(), "text/html");
            const nueva = pagina.getElementById("contenido");
            if (!nueva || pagina.body.dataset.vistaLocal !== document.body.dataset.vistaLocal) throw new Error();
            if (peticion.signal.aborted) return;

            const enlaces = [...principal.querySelectorAll(".categorias-catalogo a")];
            const origen = enlaces.findIndex(enlace => enlace.hasAttribute("aria-current"));
            const categoria = enlaces.findIndex(enlace => {
                const url = new URL(enlace.href, location.origin);
                return url.pathname === destino.pathname && url.search === destino.search;
            });
            const distancia = categoria < 0 ? 22 : categoria < origen ? -48 : 48;
            recordarVista();
            const dato = historial ? memoria.get(historial) : null;
            entradaVisible = historial || claveEntrada();
            if (!historial) history.pushState({ chachaEntrada: entradaVisible }, "", destino);
            else if (!history.state?.chachaEntrada) history.replaceState({ ...history.state, chachaEntrada: entradaVisible }, "");
            paginaVisible = destino;
            document.title = pagina.title;
            document.body.className = pagina.body.className;
            principal.querySelector("dialog[open]")?.close();
            document.querySelector("[data-bolsa][open]")?.close();
            principal.replaceWith(nueva);
            principal = nueva;
            for (const [indice, enlace] of Array.from(cabecera.querySelectorAll(".navegacion a")).entries()) {
                const actual = pagina.querySelectorAll(".navegacion a")[indice]?.getAttribute("aria-current");
                if (actual) enlace.setAttribute("aria-current", actual);
                else enlace.removeAttribute("aria-current");
            }
            const cantidad = pagina.querySelector(".cesta-nav span")?.textContent;
            if (cantidad !== undefined) cabecera.querySelector(".cesta-nav span").textContent = cantidad;
            restaurarVista(dato);
            principal.focus({ preventScroll: true });
            desplazar(destino, dato);
            iniciarVista();
            const foto = principal.querySelector(".capitulo-foto, .escena-slide.actual img");
            if (foto && !foto.complete && typeof foto.decode === "function") {
                const terminarFoto = cargaPagina.iniciar("Cargando sección…");
                cicloVista.signal.addEventListener("abort", terminarFoto, { once: true });
                foto.decode().then(terminarFoto, terminarFoto);
            }
            aviso.textContent = pagina.title;
            const completo = raiz.dataset.movimiento === "completo";
            entradaAnimada = principal.animate(
                [{ opacity: completo ? .25 : .65, transform: completo ? `translateX(${distancia}px)` : "none" }, { opacity: 1, transform: "none" }],
                { duration: completo ? 460 : 180, easing: "cubic-bezier(.22,1,.36,1)" }
            );
        } catch {
            if (!peticion.signal.aborted) {
                cargaPagina.iniciarSalida("Cargando sección…");
                if (historial) location.replace(destino);
                else location.assign(destino);
            }
        } finally {
            terminarCarga();
            if (solicitud === peticion) {
                solicitud = null;
                cabecera.classList.remove("navegando");
            }
        }
    }

    document.addEventListener("click", evento => {
        const enlace = evento.target.closest("a[href]");
        if (!enlace || evento.defaultPrevented || evento.button !== 0 || evento.metaKey || evento.ctrlKey ||
            evento.shiftKey || evento.altKey || enlace.matches(".skip, [download]") || (enlace.target && enlace.target !== "_self")) return;
        const destino = new URL(enlace.href);
        if (!pertenece(destino)) return;
        if (destino.pathname === paginaVisible.pathname && destino.search === paginaVisible.search) {
            if (destino.hash) {
                evento.preventDefault();
                solicitud?.abort();
                if (destino.href !== location.href) {
                    recordarVista();
                    entradaVisible = claveEntrada();
                    history.pushState({ chachaEntrada: entradaVisible }, "", destino);
                }
                paginaVisible = destino;
                desplazar(destino, null, raiz.dataset.movimiento === "completo" ? "smooth" : "instant");
                return;
            }
            if (destino.href === location.href && !solicitud) {
                evento.preventDefault();
                scrollTo({ top: 0, behavior: raiz.dataset.movimiento === "completo" ? "smooth" : "instant" });
                return;
            }
        }
        evento.preventDefault();
        cambiar(destino, null);
    });

    window.addEventListener("popstate", evento => {
        const destino = new URL(location.href);
        if (destino.pathname === paginaVisible.pathname && destino.search === paginaVisible.search) {
            solicitud?.abort();
            const entrada = evento.state?.chachaEntrada || claveEntrada();
            if (entrada !== entradaVisible) {
                recordarVista();
                entradaVisible = entrada;
            }
            paginaVisible = destino;
            desplazar(destino, memoria.get(entrada));
            return;
        }
        if (!pertenece(destino)) return;
        cambiar(destino, evento.state?.chachaEntrada || claveEntrada());
    });
})();
