(() => {
  const root = document.documentElement;
  const body = document.body;
  if (!root || !body) return null;

  const css = element => getComputedStyle(element);
  const canvas = document.createElement("canvas");
  canvas.width = canvas.height = 1;
  const paint = canvas.getContext("2d", { willReadFrequently: true });

  function rgba(value) {
    if (!value || !CSS.supports("color", value)) return null;
    paint.clearRect(0, 0, 1, 1);
    paint.fillStyle = "#010203";
    paint.fillStyle = value;
    paint.fillRect(0, 0, 1, 1);
    const [red, green, blue, alpha] = paint.getImageData(0, 0, 1, 1).data;
    return alpha === 0 ? null : [red, green, blue, alpha / 255];
  }

  function blend(over, under) {
    if (!over) return under;
    return under.map((channel, index) => Math.round(channel + (over[index] - channel) * over[3]));
  }

  function hex(value) {
    return value ? "#" + value.slice(0, 3).map(channel => channel.toString(16).padStart(2, "0")).join("") : null;
  }

  const systemBase = matchMedia("(prefers-color-scheme: dark)").matches && css(root).colorScheme.includes("dark")
    ? [18, 18, 18] : [255, 255, 255];

  function background(element) {
    const layers = [];
    for (let current = element; current; current = current.parentElement) {
      const layer = rgba(css(current).backgroundColor);
      if (!layer) continue;
      layers.push(layer);
      if (layer[3] === 1) break;
    }
    return layers.reverse().reduce((under, over) => blend(over, under), systemBase);
  }

  function ink(element, floor) {
    return blend(rgba(css(element).color), floor);
  }

  function variable(names, floor) {
    const style = css(root);
    for (const name of names) {
      const color = rgba(style.getPropertyValue(name).trim());
      if (color) return blend(color, floor);
    }
    return null;
  }

  function visible(element) {
    const box = element.getBoundingClientRect();
    const style = css(element);
    return box.width >= 12 && box.height >= 8 && box.bottom > 0 && box.top < innerHeight * 1.5 &&
      style.visibility === "visible" && Number(style.opacity) >= 0.1 &&
      !element.closest("[hidden], [aria-hidden=true], [role=dialog], [id*=cookie i], [class*=cookie-banner i]");
  }

  function find(selector, predicate = () => true) {
    for (const element of Array.from(document.querySelectorAll(selector)).slice(0, 140))
      if (visible(element) && predicate(element)) return element;
    return null;
  }

  function splitParts(value) {
    const parts = [];
    let depth = 0;
    let start = 0;
    for (let index = 0; index < value.length; index++) {
      const character = value[index];
      if (character === "(") depth++;
      else if (character === ")") depth--;
      else if (character === "," && depth === 0) {
        parts.push(value.slice(start, index).trim());
        start = index + 1;
      }
    }
    parts.push(value.slice(start).trim());
    return parts;
  }

  function headerGradient(element, floor) {
    if (!element) return null;
    const image = splitParts(css(element).backgroundImage).find(part => part.startsWith("linear-gradient("));
    if (!image) return null;
    const parts = splitParts(image.slice(16, -1));
    let angle = 180;
    const directions = { "to top": 0, "to right": 90, "to bottom": 180, "to left": 270 };
    if (Object.hasOwn(directions, parts[0])) angle = directions[parts.shift()];
    else if (/^-?\d+(\.\d+)?deg$/.test(parts[0])) angle = Math.round(parseFloat(parts.shift()));
    if (parts.length < 2 || parts.length > 5) return null;
    const stops = parts.map(part => {
      const match = part.match(/^(.+?)(?:\s+(-?\d+(?:\.\d+)?)%)?$/);
      const color = match && rgba(match[1]);
      return color ? { color: hex(blend(color, floor)), at: match[2] == null ? null : Number(match[2]) } : null;
    });
    if (stops.some(stop => !stop)) return null;
    stops[0].at ??= 0;
    stops.at(-1).at ??= 100;
    if (stops[0].at !== 0 || stops.at(-1).at !== 100) return null;
    let left = 0;
    for (let right = 1; right < stops.length; right++) {
      if (stops[right].at == null) continue;
      for (let index = left + 1; index < right; index++)
        stops[index].at = stops[left].at + (stops[right].at - stops[left].at) * (index - left) / (right - left);
      left = right;
    }
    stops.forEach(stop => { stop.at = Math.round(stop.at); });
    if (stops.some((stop, index) => index > 0 && stop.at <= stops[index - 1].at)) return null;
    return { angle: (angle % 360 + 360) % 360, stops };
  }

  function luminance(color) {
    const [r, g, b] = color.map(channel => {
      const value = channel / 255;
      return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
    });
    return 0.2126 * r + 0.7152 * g + 0.0722 * b;
  }

  function ratio(first, second) {
    const a = luminance(first), b = luminance(second);
    return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
  }

  function inkOn(floor, planned) {
    if (ratio(floor, planned) >= 4.5) return planned;
    return ratio(floor, [255, 255, 255]) >= ratio(floor, [0, 0, 0]) ? [255, 255, 255] : [0, 0, 0];
  }

  const main = find("main, [role=main]");
  const page = background(main || body);
  const heading = find("main h1, [role=main] h1, h1, main p") || main || body;
  const text = ink(heading, background(heading));
  const card = find("main article, main section, article, .card, [class*=panel i]",
    element => rgba(css(element).backgroundColor) !== null);
  const surface = card ? background(card) : variable(["--surface", "--color-surface", "--card"], page) || page;
  const field = find("main input:not([type=hidden]), main select, main textarea, input:not([type=hidden]), select");
  const raised = field ? background(field) : variable(["--raised", "--color-surface-raised", "--muted-background"], surface)
    || blend([...text, 0.065], surface);
  const action = find("button.primary, .btn-primary, [data-variant=primary], a.primary, [class*=button-primary i], [class*=cta i]",
    element => rgba(css(element).backgroundColor) !== null)
    || find("main button, main a[role=button], main input[type=submit], [role=main] button",
      element => {
        const color = rgba(css(element).backgroundColor);
        return color && Math.max(...color.slice(0, 3)) - Math.min(...color.slice(0, 3)) >= 32;
      });
  const link = find("main a[href], [role=main] a[href], a[href]");
  const primary = action ? background(action) : variable(["--primary", "--color-primary", "--brand", "--brand-color", "--accent"], page)
    || (link ? ink(link, background(link)) : null);
  const secondary = find("main small, main figcaption, main .muted, main [class*=subtitle i], [role=main] small, small");
  const muted = secondary ? ink(secondary, background(secondary)) : variable(["--muted-foreground", "--text-muted", "--muted"], surface)
    || blend([...text, 0.73], surface);
  const bordered = [card, field].find(element => element && css(element).borderTopStyle !== "none"
    && parseFloat(css(element).borderTopWidth) > 0);
  const line = bordered ? blend(rgba(css(bordered).borderTopColor), surface) :
    variable(["--border", "--color-border", "--line"], surface) || blend([...text, 0.24], surface);
  const header = find("header, [role=banner], .masthead, nav");
  const navigation = find("nav, [role=navigation]") || header;
  const top = header ? background(header) : surface;
  const bottom = navigation ? background(navigation) : top;
  const meta = Array.from(document.querySelectorAll('meta[name="theme-color"]')).find(tag =>
    !tag.media || matchMedia(tag.media).matches);
  const statusBar = meta ? blend(rgba(meta.content), top) : top;
  const colors = {
    background: page, surface, raised, line, primary, text, muted,
    focus: variable(["--focus", "--focus-ring", "--ring"], surface) || primary,
    error: variable(["--error", "--color-error", "--destructive", "--danger"], surface),
    onPrimary: primary ? inkOn(primary, action ? ink(action, primary) : text) : null,
    statusBar, onStatusBar: inkOn(statusBar, header ? ink(header, statusBar) : text),
    navigationBar: bottom, onNavigationBar: inkOn(bottom, navigation ? ink(navigation, bottom) : text)
  };
  return {
    title: document.title.replace(/\s+/g, " ").trim().slice(0, 120),
    colors: Object.fromEntries(Object.entries(colors).map(([key, color]) => [key, hex(color)])),
    gradient: headerGradient(header, top)
  };
})()
