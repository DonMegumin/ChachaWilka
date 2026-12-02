const cargaPagina = (() => {
    const panel = document.querySelector("[data-carga]");
    const texto = panel.querySelector("[data-mensaje-carga]");
    const estado = document.querySelector("[data-estado-carga]");
    const pendientes = new Map();
    const admitePopover = typeof panel.showPopover === "function";
    let mostrar;
    let ocultar;
    let visibleDesde;

    function informar(mensaje) {
        texto.textContent = mensaje;
        estado.textContent = mensaje;
    }

    function actualizar() {
        const mensaje = [...pendientes.values()].at(-1);
        clearTimeout(ocultar);

        if (mensaje) {
            if (visibleDesde !== undefined) {
                informar(mensaje);
            } else if (mostrar === undefined) {
                mostrar = setTimeout(() => {
                    mostrar = undefined;
                    informar([...pendientes.values()].at(-1));
                    if (admitePopover) panel.showPopover();
                    else panel.classList.add("carga-visible");
                    visibleDesde = performance.now();
                }, 180);
            }
            return;
        }

        clearTimeout(mostrar);
        mostrar = undefined;
        if (visibleDesde === undefined) return;
        ocultar = setTimeout(() => {
            if (admitePopover) panel.hidePopover();
            else panel.classList.remove("carga-visible");
            visibleDesde = undefined;
            estado.textContent = "";
        }, Math.max(0, 280 - (performance.now() - visibleDesde)));
    }

    function iniciar(mensaje) {
        const id = Symbol();
        pendientes.set(id, mensaje);
        actualizar();
        return () => { if (pendientes.delete(id)) actualizar(); };
    }

    if (document.readyState !== "complete") {
        const listo = iniciar("Cargando ChachaWillka…");
        window.addEventListener("load", listo, { once: true });
    }

    let terminarSalida;
    let limiteSalida;
    function iniciarSalida(mensaje) {
        terminarSalida?.();
        clearTimeout(limiteSalida);
        terminarSalida = iniciar(mensaje);
        limiteSalida = setTimeout(terminarSalida, 15000);
    }

    window.addEventListener("submit", evento => {
        const form = evento.target;
        const destino = evento.submitter?.getAttribute("formtarget") ?? form.target;
        const metodo = evento.submitter?.getAttribute("formmethod") ?? form.method;
        if (evento.defaultPrevented || metodo === "dialog" || (destino && destino !== "_self")) return;
        iniciarSalida(evento.submitter?.dataset.enviar || (metodo === "post" ? "Procesando solicitud…" : "Cargando sección…"));
    });
    window.addEventListener("click", evento => {
        const enlace = evento.target.closest("a[href]");
        if (!enlace || evento.defaultPrevented || evento.button !== 0 || evento.ctrlKey || evento.metaKey ||
            evento.shiftKey || evento.altKey || enlace.hasAttribute("download") || (enlace.target && enlace.target !== "_self")) return;
        const destino = new URL(enlace.href);
        if (destino.origin !== location.origin || (destino.pathname === location.pathname && destino.search === location.search) ||
            /^\/pedidos\/evidencia(?:\/|$)/i.test(destino.pathname)) return;
        iniciarSalida("Cargando sección…");
    });
    window.addEventListener("pageshow", () => {
        terminarSalida?.();
        clearTimeout(limiteSalida);
    });

    return { iniciar, iniciarSalida };
})();
