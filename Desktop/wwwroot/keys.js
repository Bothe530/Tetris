// 单人模式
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

// 双人模式
window.tetrisKeysDouble = (surface, game) => {
    const map = {
        "KeyA":       ["1", "Left"],
        "KeyD":       ["1", "Right"],
        "KeyW":       ["1", "Rotate"],
        "KeyS":       ["1", "Down"],
        "KeyC":       ["1", "Drop"],
        "ArrowLeft":  ["2", "Left"],
        "ArrowRight": ["2", "Right"],
        "ArrowUp":    ["2", "Rotate"],
        "ArrowDown":  ["2", "Down"],
        "Space":      ["2", "Drop"],
        "KeyP":       ["0", "Pause"]
    };
    const keys = new Set(Object.keys(map));
    let pending = 0;
    surface.focus();
    surface.onkeydown = async event => {
        if (!keys.has(event.code)) return;
        if (event.target.tagName === "INPUT") return;
        if (event.target.tagName === "BUTTON" && event.code === "Space") return;
        event.preventDefault();
        const [player, move] = map[event.code];
        if (event.repeat && ["Pause", "Drop", "Rotate"].includes(move)) return;
        if (pending >= 4) return;
        pending++;
        try { await game.invokeMethodAsync("Input", player, move); }
        catch { surface.onkeydown = null; }
        finally { pending--; }
    };
    surface.onclick = () => surface.focus({ preventScroll: true });
};

// AI 对战模式（玩家侧键盘，忽略目标行输入框内的按键）
window.tetrisKeysAi = (surface, game) => {
    const keys = new Set(["ArrowLeft","ArrowRight","ArrowUp","ArrowDown","Space","KeyP"]);
    let pending = 0;
    surface.focus();
    surface.onkeydown = async event => {
        if (!keys.has(event.code)) return;
        if (event.target.tagName === "INPUT") return;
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
