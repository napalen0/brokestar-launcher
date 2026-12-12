// Original side-profile illustrations for roster entries without a store thumbnail.
window.vehicleArt = (() => {
  const rim = (x, y, r) => `<circle cx="${x}" cy="${y}" r="${r}" fill="#101620" stroke="#64758a" stroke-width="3"/>
    <circle cx="${x}" cy="${y}" r="${r * .54}" fill="#475266" stroke="#b8c6d9" stroke-width="4"/>
    <circle cx="${x}" cy="${y}" r="${r * .21}" fill="#141d2a"/>`;
  const line = d => `<path d="${d}" stroke="#c6d5df" stroke-width="6" stroke-linecap="round" fill="none"/>`;
  const body = d => `<path d="${d}" fill="url(#ink)" stroke="#ffdbc3" stroke-width="2"/>`;
  const glass = d => `<path d="${d}" fill="#25364b" stroke="#7ea2ba" stroke-width="2"/>`;
  const trailer = (shape, tandem) => line("M95 166H366L410 157") + body(shape)
    + rim(163, 176, 29) + (tandem ? rim(226, 176, 29) : "");
  const helicopter = (scale) => `<g transform="translate(256 130) scale(${scale}) translate(-256 -130)">
    ${line("M110 64H411M261 64V106M225 168V195M324 168V195M185 195H350L367 187M100 78L133 119M138 81L93 116")}
    ${body("M198 134L114 79L100 82L116 121L194 156Q207 179 289 178H339Q391 169 360 135Q334 92 275 97H247L215 120Z")}
    ${glass("M295 105Q337 111 358 147H296ZM280 105V147H235V118L252 105Z")}</g>`;
  const deck = `<ellipse cx="255" cy="170" rx="157" ry="33" fill="url(#ink)" stroke="#fff4e0" stroke-width="3"/>
    <ellipse cx="255" cy="161" rx="81" ry="16" fill="#6c3e45"/>`;
  const drawings = {
    pulsebike: rim(167, 174, 35) + rim(348, 174, 35) + line("M165 174L240 166L314 118L350 175M314 119L300 82H279")
      + body("M126 102L205 118L254 99L305 111L267 168H216L193 139L151 133ZM314 99L330 117L351 101L323 79Z"),
    bison4: body("M91 125H221V82H291L333 119L403 135V173H87Z") + glass("M235 91H286L315 121H235Z")
      + line("M106 137H210M381 145H400") + rim(155, 176, 33) + rim(341, 176, 33),
    muckspreader: trailer("M98 82H360L321 159H135ZM80 67L109 157H88Z", true) + line("M126 106H338M143 131H322"),
    spreader: trailer("M125 95H334L276 158H177Z", false) + line("M84 94H345M86 147H138"),
    sprayer: trailer("M145 145V104Q145 72 177 72H284Q318 72 318 104V146Z", false) + line("M82 97H142M86 97V151M212 74V142M269 74V142M319 97H412"),
    voyager: body("M93 105Q93 78 125 78H342L395 124V175H94Z") + glass("M109 93H298V126H109ZM312 93H335L374 126H312Z")
      + rim(157, 177, 29) + rim(339, 177, 29) + line("M108 143H377"),
    wheelchair: rim(223, 148, 54) + rim(315, 187, 14) + line("M186 61H208L236 139L306 146L315 186H337M228 108H291V143")
      + body("M198 68H221L236 131H300V148H225Z"),
    inflatableflamingo: deck + body("M330 158Q286 114 309 76Q340 31 375 69L388 94L354 84Q318 91 366 158Z")
      + glass("M373 73L399 107L380 101L361 83Z") + '<circle cx="345" cy="72" r="5" fill="#152839"/>',
    inflatabletowring: deck + line("M145 154L167 167M250 183H285M346 160L369 147"),
    dzy200: helicopter(1),
    dzy80: helicopter(.82) + line("M169 183H340"),
    "216cstreamer": body("M88 89L115 95L148 135L286 115L314 91H330L360 119Q415 143 396 155L304 165L143 150L101 141Z")
      + glass("M304 117L317 99H329L346 118Z") + body("M256 143L149 192H220L306 143Z") + line("M405 103V184M99 130H159")
  };
  return model => {
    if (!Object.hasOwn(drawings, model)) return "";
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="512" height="256" viewBox="0 0 512 256">
      <defs><linearGradient id="ink" x2="0" y2="1"><stop stop-color="#ffd38d"/><stop offset="1" stop-color="#db6939"/></linearGradient>
      <radialGradient id="bg"><stop stop-color="#445363"/><stop offset="1" stop-color="#1b222e"/></radialGradient></defs>
      <rect width="512" height="256" fill="url(#bg)"/><ellipse cx="256" cy="209" rx="150" ry="10" opacity=".34"/>
      ${drawings[model]}</svg>`;
    return "data:image/svg+xml;base64," + btoa(svg);
  };
})();
