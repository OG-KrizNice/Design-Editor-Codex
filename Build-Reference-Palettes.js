const fs = require("node:fs");
const path = require("node:path");

const folder = process.argv[2] || "Reference Theme";
const destination = process.argv[3] || "native/reference-palettes.json";
const names = ["System", "Diablo", "Discord", "GTA", "Headset-Wachhalter", "Kontrast",
    "Minecraft", "Radwetter", "Sprachassistent", "Weltblick"];
const references = names.map(name => {
    const theme = { version: 1, name, mode: name === "System" ? "system" : "light", palettes: {}, gradients: {} };
    for (const [mode, suffix] of [["light", "hell"], ["dark", "dunkel"]]) {
        const file = (name === "System" ? "" : name + " ") + suffix + ".json";
        const source = JSON.parse(fs.readFileSync(path.join(folder, file), "utf8").replace(/^\uFEFF/, ""));
        theme.palettes[mode] = source.palettes[mode];
        if (source.gradients?.[mode]) theme.gradients[mode] = source.gradients[mode];
    }
    return theme;
});
fs.writeFileSync(destination, JSON.stringify(references, null, 2) + "\n");
