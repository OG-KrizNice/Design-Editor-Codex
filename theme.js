(function () {
  "use strict";

  const legacyKeys = ["background", "surface", "raised", "line", "primary", "text", "muted", "focus", "error"];
  const keys = [...legacyKeys, "onPrimary", "statusBar", "onStatusBar", "navigationBar", "onNavigationBar"];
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
      palettes: { light: { ...defaults.light }, dark: { ...defaults.dark } }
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
    if (gradient) {
      const [first, middle, last, position, angle = 115] = gradient;
      theme.gradients ??= {};
      theme.gradients[mode] = { angle, stops: [{ color: first, at: 0 }, { color: middle, at: position }, { color: last, at: 100 }] };
    }
  }

  function createPresets() {
    const radwetter = preset("Radwetter", "system");
    setPresetPalette(radwetter, "light", {
      background: "#f6f7f1", surface: "#ffffff", raised: "#edf1e8", line: "#dce1d7",
      primary: "#234d38", text: "#203e30", muted: "#586b5c", focus: "#baa022",
      statusBar: "#193e30", navigationBar: "#193e30", onStatusBar: "#ffffff", onNavigationBar: "#ffffff"
    }, ["#133328", "#285441", "#4b603b", 62, 112]);
    setPresetPalette(radwetter, "dark", {
      background: "#101a16", surface: "#192823", raised: "#23362e", line: "#3a5146",
      primary: "#355d4a", text: "#e7f2eb", muted: "#b2c7ba", statusBar: "#10241b", navigationBar: "#10241b"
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
    const weltblick = preset("Weltblick Android", "system");
    setPresetPalette(weltblick, "light", {
      background: "#fffcf8", surface: "#fffcf8", raised: "#f0dfdf", line: "#e4d9d4", primary: "#a7192e",
      text: "#241a19", muted: "#625b56", focus: "#961728", statusBar: "#f9f6f1", navigationBar: "#f9f6f1"
    });
    setPresetPalette(weltblick, "dark", {
      background: "#191516", surface: "#241d20", raised: "#42272f", line: "#4a383b", primary: "#9c273d",
      text: "#f3e8e4", muted: "#c4b5b0", focus: "#ff9aa6", statusBar: "#191516", navigationBar: "#191516"
    });
    // Both Windows apps share these palettes. The map archive supplies its header gradients.
    return [
      preset("System", "system"),
      preset("Hell", "light", {}, ["#f8fbff", "#dceaff", "#d7f0eb", 55]),
      preset("Dunkel", "dark", {}, ["#18212e", "#1a2d50", "#243143", 50]),
      preset("Kontrast", "dark", {
        background: "#090717", surface: "#16122a", text: "#fff9eb", muted: "#e3d8fb", line: "#8873b3", raised: "#271f40"
      }, ["#100c23", "#302053", "#20154a", 60]),
      preset("GTA", "dark", {
        background: "#160f27", surface: "#271937", text: "#fff0fb", muted: "#e8bddc",
        line: "#845486", raised: "#3a2450", primary: "#bf347e", focus: "#7ff5dc"
      }, ["#32264b", "#5e2954", "#284650", 60]),
      preset("Minecraft", "dark", {
        background: "#181e15", surface: "#263822", text: "#f3f5de", muted: "#c3d5a5",
        line: "#69825a", raised: "#3c4930", primary: "#4b732d", focus: "#f4e090"
      }, ["#25351e", "#3e562b", "#3b2e20", 55]),
      preset("Diablo", "dark", {
        background: "#170f0e", surface: "#2a1b18", text: "#f6e8cd", muted: "#d3b89f",
        line: "#795044", raised: "#3a2520", primary: "#9c3228", focus: "#f4bd6f"
      }, ["#241412", "#59271e", "#321912", 60]),
      preset("Headset-Wachhalter", "light", {
        background: "#f5f8f7", surface: "#f5f8f7", text: "#172b25", primary: "#1a684b"
      }),
      preset("Weltblick Web", "light", {
        background: "#f7f5ef", surface: "#f7f5ef", text: "#122728", muted: "#4b6260",
        line: "#d7dcd3", raised: "#e3ebe1", primary: "#122728", focus: "#85621c"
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
          light: readColors(value.palettes?.light, keys, true),
          dark: readColors(value.palettes?.dark, keys, true)
        }
      };
      if (typeof value.name === "string" && value.name.trim()) theme.name = value.name.trim().slice(0, 60);
      if (Object.hasOwn(value, "gradients")) theme.gradients = readGradients(value.gradients);
      return theme;
    }
    if (!Object.hasOwn(defaults, targetPalette)) throw new Error("Die Zielpalette ist ungültig.");
    const colors = readColors(value?.EigeneFarben ?? value, legacyKeys);
    const palette = { ...colors };
    if (colors.surface) palette.statusBar = palette.navigationBar = colors.surface;
    if (colors.text) palette.onStatusBar = palette.onNavigationBar = colors.text;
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
    return { ...theme, ...legacyPalette(theme, resolvedMode) };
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
