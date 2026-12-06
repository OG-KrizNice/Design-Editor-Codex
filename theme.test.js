"use strict";

const assert = require("node:assert/strict");
const { test } = require("node:test");
const { createTheme, createPresets, parseTheme, legacyPalette, exportTheme, contrast, restoreLibrary } = require("./theme.js");

test("Theme exportiert beide Paletten und den Darstellungsmodus verlustfrei", () => {
  const theme = createTheme();
  theme.mode = "light";
  theme.palettes.dark.navigationBar = "#123456";
  const exported = exportTheme(theme, "light");
  assert.deepEqual(parseTheme(JSON.stringify(exported)), theme);
  assert.equal(exported.background, theme.palettes.light.background);
  assert.notEqual(createTheme().palettes.dark.navigationBar, "#123456");
});

test("Bing- und Playlist-Exporte verwenden dieselben neun flachen Farbschlüssel", () => {
  const palette = legacyPalette(createTheme(), "dark");
  assert.deepEqual(Object.keys(palette).sort(), [
    "background", "error", "focus", "line", "muted", "primary", "raised", "surface", "text"
  ]);
  const imported = parseTheme("\uFEFF" + JSON.stringify(palette), "light");
  assert.equal(imported.targetPalette, "light");
  assert.equal(imported.palette.statusBar, palette.surface);
  assert.equal(imported.palette.onNavigationBar, palette.text);
  assert.deepEqual(parseTheme(JSON.stringify({ Name: "Eigenes Design", EigeneFarben: palette }), "light"), imported);
});

test("Lehnt beschädigte, fremde und unvollständige Theme-Dateien ab", () => {
  for (const invalid of ["{", "null", "[]", "{}", '{"version":2}', '{"primary":"blue"}']) {
    assert.throws(() => parseTheme(invalid));
  }
  const theme = createTheme();
  delete theme.palettes.light.focus;
  assert.throws(() => parseTheme(JSON.stringify(theme)), /focus/);
});

test("Berechnet Kontrastverhältnisse für bekannte Farbpaare", () => {
  assert.equal(contrast("#ffffff", "#000000"), 21);
  assert.equal(contrast("#343434", "#343434"), 1);
  assert.ok(contrast("#ffffff", "#2563eb") >= 4.5);
});

test("Erhält benannte Kopfzeilenverläufe im gemeinsamen Format", () => {
  const theme = createTheme();
  theme.name = "Abend";
  theme.gradients = {
    dark: { angle: 115, stops: [{ color: "#32264b", at: 0 }, { color: "#5e2954", at: 60 }, { color: "#284650", at: 100 }] }
  };
  const exported = exportTheme(theme, "dark");
  assert.deepEqual(parseTheme(JSON.stringify(exported)), theme);
  assert.equal(exported.background, theme.palettes.dark.background);
  theme.gradients.dark.stops[1].at = 100;
  assert.throws(() => parseTheme(JSON.stringify(theme)), /Verlauf/);
});

test("Erhält gelöschte Vorlagen und eine aktive Auswahl über Neustarts", () => {
  const entries = createPresets();
  assert.ok(entries.find(theme => theme.name === "GTA").gradients.dark.stops[1].at === 60);
  assert.equal(entries.find(theme => theme.name === "Radwetter").gradients.light.angle, 112);
  const state = { entries: entries.slice(1), selected: 0 };
  assert.deepEqual(restoreLibrary(JSON.stringify(state)), state);
  assert.deepEqual(restoreLibrary('{"entries":[],"selected":-1}'), { entries: [], selected: -1 });
});

test("Kontrast, GTA, Minecraft und Diablo haben eigene gut lesbare Hellpaletten", () => {
  const presets = createPresets();
  const colors = new Set();
  for (const name of ["Kontrast", "GTA", "Minecraft", "Diablo"]) {
    const theme = presets.find(item => item.name === name);
    const light = theme.palettes.light;
    assert.notEqual(light.background, createTheme().palettes.light.background, name);
    assert.ok(contrast(light.text, light.surface) >= 4.5, name);
    assert.ok(contrast(light.muted, light.surface) >= 4.5, name);
    assert.ok(contrast(light.onPrimary, light.primary) >= 4.5, name);
    assert.ok(theme.gradients.light.stops.length >= 2, name);
    colors.add(light.background);
  }
  assert.equal(colors.size, 4);
});

test("Weltblick erscheint mit beiden Paletten genau einmal", () => {
  const matches = createPresets().filter(theme => theme.name.startsWith("Weltblick"));
  assert.deepEqual(matches.map(theme => theme.name), ["Weltblick"]);
  assert.equal(matches[0].mode, "system");
  assert.equal(matches[0].palettes.light.primary, "#225942");
  assert.equal(matches[0].palettes.dark.primary, "#a2dfb6");
});

test("Inaktive Tabfarben werden importiert und ältere Paletten bleiben gültig", () => {
  const theme = createTheme();
  delete theme.palettes.light.inactiveTab;
  delete theme.palettes.light.onInactiveTab;
  theme.palettes.dark.inactiveTab = "#16384a";
  theme.palettes.dark.onInactiveTab = "#fee5bf";
  const parsed = parseTheme(JSON.stringify(theme));
  assert.equal(parsed.palettes.light.inactiveTab, theme.palettes.light.navigationBar);
  assert.equal(parsed.palettes.light.onInactiveTab, theme.palettes.light.onNavigationBar);
  assert.equal(parsed.palettes.dark.inactiveTab, "#16384a");
  assert.equal(parsed.palettes.dark.onInactiveTab, "#fee5bf");
  theme.palettes.dark.inactiveTab = "orange";
  assert.throws(() => parseTheme(JSON.stringify(theme)), /inactiveTab/);
});

test("Radwetter exportiert die aktuellen hellen Tabfarben und lässt dunkle Tabs transparent", () => {
  const radwetter = createPresets().find(theme => theme.name === "Radwetter");
  const exported = exportTheme(radwetter, "dark");
  assert.equal(exported.palettes.light.inactiveTab, "#dce1d7");
  assert.equal(exported.palettes.light.onInactiveTab, "#8d9d7d");
  assert.equal(Object.hasOwn(exported.palettes.dark, "inactiveTab"), false);
  assert.equal(parseTheme(JSON.stringify(exported)).palettes.dark.inactiveTab, "transparent");
});
