(function () {
  "use strict";

  const legacyKeys = ["background", "surface", "raised", "line", "primary", "text", "muted", "focus", "error"];
  const requiredKeys = [...legacyKeys, "onPrimary", "statusBar", "onStatusBar", "navigationBar", "onNavigationBar"];
  const tabKeys = { inactiveTab: "navigationBar", onInactiveTab: "onNavigationBar" };
  const keys = [...requiredKeys, ...Object.keys(tabKeys)];
  const modes = ["light", "dark", "system"];
  const defaults = {
    light: {
      background: "#e8eff5", surface: "#f9fbfd", raised: "#e5eef7", line: "#aab9c5",
      primary: "#2563eb", text: "#17283a", muted: "#40586e", focus: "#1d4ed8",
      error: "#a61b35", onPrimary: "#ffffff", statusBar: "#f9fbfd", onStatusBar: "#17283a",
      navigationBar: "#f9fbfd", onNavigationBar: "#17283a"
    },
    dark: {
      background: "#10151e", surface: "#18212e", raised: "#243143", line: "#526179",
      primary: "#2563eb", text: "#f1f5f9", muted: "#bac7d8", focus: "#fbbf24",
      error: "#fda4af", onPrimary: "#ffffff", statusBar: "#18212e", onStatusBar: "#f1f5f9",
      navigationBar: "#18212e", onNavigationBar: "#f1f5f9"
    }
  };

  function createTheme() {
    return {
      version: 1,
      mode: "system",
      palettes: { light: withTabColors({ ...defaults.light }), dark: withTabColors({ ...defaults.dark }) }
    };
  }

  function preset(name, mode, colors = {}, gradient) {
    const theme = createTheme();
    theme.name = name;
    theme.mode = mode;
    if (mode !== "system") setPresetPalette(theme, mode, colors, gradient);
    return theme;
  }

  function setPresetPalette(theme, mode, colors, gradient) {
    const palette = theme.palettes[mode];
    Object.assign(palette, colors, {
      statusBar: colors.statusBar ?? colors.surface ?? palette.surface,
      navigationBar: colors.navigationBar ?? colors.surface ?? palette.surface,
      onStatusBar: colors.onStatusBar ?? colors.text ?? palette.text,
      onNavigationBar: colors.onNavigationBar ?? colors.text ?? palette.text
    });
    for (const [key, fallback] of Object.entries(tabKeys)) palette[key] = colors[key] ?? palette[fallback];
    if (gradient) {
      const [first, middle, last, position, angle = 115] = gradient;
      theme.gradients ??= {};
      theme.gradients[mode] = { angle, stops: [{ color: first, at: 0 }, { color: middle, at: position }, { color: last, at: 100 }] };
    }
  }

  function pairedPreset(name, darkColors, darkGradient, lightColors, lightGradient) {
    const theme = preset(name, "dark", darkColors, darkGradient);
    setPresetPalette(theme, "light", lightColors, lightGradient);
    return theme;
  }

  function createPresets() {
    const radwetter = preset("Radwetter", "system");
    setPresetPalette(radwetter, "light", {
      background: "#f6f7f1", surface: "#ffffff", raised: "#edf1e8", line: "#dce1d7",
      primary: "#234d38", text: "#203e30", muted: "#586b5c", focus: "#baa022",
      statusBar: "#193e30", navigationBar: "#193e30", onStatusBar: "#ffffff", onNavigationBar: "#ffffff",
      inactiveTab: "#dce1d7", onInactiveTab: "#8d9d7d"
    }, ["#133328", "#285441", "#4b603b", 62, 112]);
    setPresetPalette(radwetter, "dark", {
      background: "#101a16", surface: "#192823", raised: "#23362e", line: "#3a5146",
      primary: "#355d4a", text: "#e7f2eb", muted: "#b2c7ba", statusBar: "#10241b", navigationBar: "#10241b",
      inactiveTab: "transparent"
    }, ["#10241b", "#204737", "#3c5033", 65, 112]);
    const assistant = preset("Sprachassistent", "system");
    setPresetPalette(assistant, "light", {
      background: "#f3f0ea", surface: "#fffdfa", raised: "#eeebe4", line: "#777d70",
      primary: "#202720", text: "#20221d", muted: "#555b51", focus: "#425743", error: "#9a2d2a"
    });
    setPresetPalette(assistant, "dark", {
      background: "#131713", surface: "#1e231d", raised: "#232a22", line: "#8a9984",
      primary: "#cbf975", onPrimary: "#20221d", text: "#e9eee4", muted: "#bac6b5", focus: "#b8ccb4", error: "#ffb4ab"
    });
    // Weltblick's Web and Android builds share the same app-theme.mjs defaults.
    const weltblick = preset("Weltblick", "system");
    setPresetPalette(weltblick, "light", {
      background: "#f7f5ef", surface: "#fffcf6", raised: "#edf0e7", line: "#d7dcd3", primary: "#225942",
      text: "#122728", muted: "#4b6260", focus: "#397a62", error: "#8b2317",
      statusBar: "#fffcf6", navigationBar: "#edf0e7"
    });
    setPresetPalette(weltblick, "dark", {
      background: "#161b1b", surface: "#222929", raised: "#2b3636", line: "#475857", primary: "#a2dfb6",
      onPrimary: "#172b20", text: "#f7f7f3", muted: "#bacbc9", focus: "#91e5b3", error: "#ffb2a1"
    });
    // Both Windows apps share these palettes. The map archive supplies its header gradients.
    return [
      preset("System", "system"),
      preset("Hell", "light", {}, ["#f8fbff", "#dceaff", "#d7f0eb", 55]),
      preset("Dunkel", "dark", {}, ["#18212e", "#1a2d50", "#243143", 50]),
      pairedPreset("Kontrast", {
        background: "#090717", surface: "#16122a", text: "#fff9eb", muted: "#e3d8fb", line: "#8873b3", raised: "#271f40"
      }, ["#100c23", "#302053", "#20154a", 60], {
        background: "#f9f6ff", surface: "#ffffff", raised: "#eee7fa", line: "#5c4086", primary: "#4b2382",
        text: "#1a102a", muted: "#49395d", focus: "#321068", error: "#95152d"
      }, ["#fffafd", "#e8d9fc", "#efe3ff", 56]),
      pairedPreset("GTA", {
        background: "#160f27", surface: "#271937", text: "#fff0fb", muted: "#e8bddc",
        line: "#845486", raised: "#3a2450", primary: "#bf347e", focus: "#7ff5dc"
      }, ["#32264b", "#5e2954", "#284650", 60], {
        background: "#f6edf7", surface: "#fff8fd", raised: "#eedeef", line: "#ac84a8", primary: "#96356f",
        text: "#352139", muted: "#63435b", focus: "#006b62", error: "#99183e"
      }, ["#ffe2ef", "#efd7fa", "#d8f1ec", 58]),
      pairedPreset("Minecraft", {
        background: "#181e15", surface: "#263822", text: "#f3f5de", muted: "#c3d5a5",
        line: "#69825a", raised: "#3c4930", primary: "#4b732d", focus: "#f4e090"
      }, ["#25351e", "#3e562b", "#3b2e20", 55], {
        background: "#eef3e4", surface: "#f9fbf3", raised: "#e2ead4", line: "#81916c", primary: "#3e6237",
        text: "#243020", muted: "#4b5943", focus: "#3d602c", error: "#932b24"
      }, ["#e9f4d8", "#d0e4b7", "#e9dbc0", 55]),
      pairedPreset("Diablo", {
        background: "#170f0e", surface: "#2a1b18", text: "#f6e8cd", muted: "#d3b89f",
        line: "#795044", raised: "#3a2520", primary: "#9c3228", focus: "#f4bd6f"
      }, ["#241412", "#59271e", "#321912", 60], {
        background: "#f5e9d8", surface: "#fff7e9", raised: "#efddc5", line: "#a38367", primary: "#8f3129",
        text: "#371f1a", muted: "#69453a", focus: "#8a4122", error: "#992c27"
      }, ["#fff0d4", "#f0ccb4", "#edd8b6", 60]),
      preset("Headset-Wachhalter", "light", {
        background: "#f5f8f7", surface: "#f5f8f7", text: "#172b25", primary: "#1a684b"
      }),
      radwetter, assistant, weltblick
    ];
  }

  function readColors(value, allowed, requireAll = false) {
    if (!value || typeof value !== "object" || Array.isArray(value)) {
      throw new Error("Die Datei enthält keine gültige Farbpalette.");
    }
    const colors = {};
    for (const key of allowed) {
      if (!Object.hasOwn(value, key)) {
        if (requireAll) throw new Error(`Die Farbe „${key}“ fehlt.`);
        continue;
      }
      if (typeof value[key] !== "string" || !/^#[0-9a-f]{6}$/i.test(value[key])) {
        throw new Error(`Die Farbe „${key}“ muss das Format #RRGGBB haben.`);
      }
      colors[key] = value[key].toLowerCase();
    }
    if (!Object.keys(colors).length) throw new Error("Die Datei enthält keine bekannten Farben.");
    return colors;
  }

  function withTabColors(palette, input = {}) {
    for (const [key, fallback] of Object.entries(tabKeys)) {
      palette[key] = key === "inactiveTab" && input[key] === "transparent" ? "transparent"
        : Object.hasOwn(input, key) ? readColors(input, [key], true)[key] : palette[fallback];
    }
    return palette;
  }

  function readGradients(value) {
    if (!value || typeof value !== "object" || Array.isArray(value)) throw new Error("Ungültige Verläufe.");
    const result = {};
    for (const mode of ["light", "dark"]) {
      if (!Object.hasOwn(value, mode)) continue;
      const gradient = value[mode];
      if (!gradient || !Number.isInteger(gradient.angle) || gradient.angle < 0 || gradient.angle > 359 ||
          !Array.isArray(gradient.stops) || gradient.stops.length < 2 || gradient.stops.length > 5) {
        throw new Error("Der Verlauf braucht einen Winkel von 0 bis 359 Grad und zwei bis fünf Farbstopps.");
      }
      let previous = -1;
      const stops = gradient.stops.map(stop => {
        if (!stop || typeof stop.color !== "string" || !/^#[0-9a-f]{6}$/i.test(stop.color) ||
            !Number.isInteger(stop.at) || stop.at <= previous || stop.at > 100) {
          throw new Error("Die Verlaufstopps brauchen gültige Farben und aufsteigende Positionen von 0 bis 100.");
        }
        previous = stop.at;
        return { color: stop.color.toLowerCase(), at: stop.at };
      });
      if (stops[0].at !== 0 || stops.at(-1).at !== 100) throw new Error("Der Verlauf beginnt bei 0 und endet bei 100.");
      result[mode] = { angle: gradient.angle, stops };
    }
    return result;
  }

  function parseTheme(text, targetPalette = "dark") {
    const value = JSON.parse(text.replace(/^\uFEFF/, ""));
    if (value && Object.hasOwn(value, "version")) {
      if (value.version !== 1) throw new Error("Diese Theme-Version wird nicht unterstützt.");
      if (!modes.includes(value.mode)) throw new Error("Der Darstellungsmodus ist ungültig.");
      const theme = {
        version: 1,
        mode: value.mode,
        palettes: {
          light: withTabColors(readColors(value.palettes?.light, requiredKeys, true), value.palettes.light),
          dark: withTabColors(readColors(value.palettes?.dark, requiredKeys, true), value.palettes.dark)
        }
      };
      if (typeof value.name === "string" && value.name.trim()) theme.name = value.name.trim().slice(0, 60);
      if (theme.name === "Radwetter" && !Object.hasOwn(value.palettes.dark, "inactiveTab"))
        theme.palettes.dark.inactiveTab = "transparent";
      if (Object.hasOwn(value, "gradients")) theme.gradients = readGradients(value.gradients);
      return theme;
    }
    if (!Object.hasOwn(defaults, targetPalette)) throw new Error("Die Zielpalette ist ungültig.");
    const colors = readColors(value?.EigeneFarben ?? value, legacyKeys);
    const palette = { ...colors };
    if (colors.surface) palette.statusBar = palette.navigationBar = palette.inactiveTab = colors.surface;
    if (colors.text) palette.onStatusBar = palette.onNavigationBar = palette.onInactiveTab = colors.text;
    return { targetPalette, palette };
  }

  function restoreLibrary(text) {
    const state = JSON.parse(text);
    if (!Array.isArray(state.entries) || !Number.isInteger(state.selected)) throw new Error("Ungültige Theme-Sammlung.");
    const entries = state.entries.map(value => {
      const theme = parseTheme(JSON.stringify(value));
      if (!theme.name) throw new Error("Ein gespeichertes Theme hat keinen Namen.");
      return theme;
    });
    const selected = Math.min(Math.max(0, state.selected), entries.length - 1);
    return { entries, selected };
  }

  function legacyPalette(theme, mode) {
    const palette = theme.palettes[mode];
    return Object.fromEntries(legacyKeys.map(key => [key, palette[key]]));
  }

  function exportTheme(theme, resolvedMode) {
    const palettes = Object.fromEntries(Object.entries(theme.palettes).map(([mode, original]) => {
      const palette = { ...original };
      if (palette.inactiveTab === "transparent") delete palette.inactiveTab;
      return [mode, palette];
    }));
    return { ...theme, palettes, ...legacyPalette(theme, resolvedMode) };
  }

  function contrast(first, second) {
    function luminance(color) {
      const channels = color.slice(1).match(/../g).map(part => parseInt(part, 16) / 255);
      const [red, green, blue] = channels.map(value =>
        value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4);
      return red * 0.2126 + green * 0.7152 + blue * 0.0722;
    }
    const a = luminance(first);
    const b = luminance(second);
    return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
  }

  const theme = { keys, createTheme, createPresets, parseTheme, restoreLibrary, legacyPalette, exportTheme, contrast };
  if (typeof module === "object" && module.exports) module.exports = theme;
  else globalThis.AppTheme = theme;
})();
