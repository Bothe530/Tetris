window.tetrisKeys = (surface, game) => {
    const keys = new Set(["ArrowLeft","ArrowRight","ArrowUp","ArrowDown","Space","KeyP"]);
    let pending = 0;
    surface.focus();
    surface.onkeydown = async event => {
        if (!keys.has(event.code)) return;
        if (event.target.tagName === "BUTTON" && event.code === "Space") return;
        event.preventDefault();
        if (event.repeat && ["KeyP","Space","ArrowUp"].includes(event.code)) return;
        if (pending >= 4) return;
        pending++;
        try { await game.invokeMethodAsync("Input", event.code); }
        catch { surface.onkeydown = null; }
        finally { pending--; }
    };
    surface.onclick = () => surface.focus({ preventScroll: true });
};
