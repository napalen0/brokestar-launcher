"use strict";
const $ = id => document.getElementById(id);
const all = sel => [...document.querySelectorAll(sel)];
const host = location.origin === "https://library.brokestar.invalid" && window.chrome?.webview;
let mpFilled=false, mpSelected="", mpSort={key:"",dir:1}, mpAsked=0, mpStamp="", mpTab="all", mpDetailsStamp="";
let state = { language:"", installed:false, phase:"", status:"", counters:[] };
let language = locales.get("en-US"), game = "story", tab = "games", greeted = false;
let settingsGroup="general";
let previewTimer;
const links = { donationalerts: "https://www.donationalerts.com/r/withoutblunts", telegram: "https://t.me/redsuns_exe", discord: "https://discord.gg/39gawhPvsf" };
const word = key => language.words[key];
const fmt = n => Number(n).toLocaleString(language.tag);
function send(action) {
    if (host) { host.postMessage(action); return; }
    if (action.startsWith("link:")) { window.open(links[action.slice(5)], "_blank", "noopener"); return; }
    if (action==="skip" || action==="cancel") {
        clearInterval(previewTimer);
        receive({...state,phase:"",metric:"",canSkip:false});
    }
    else if (action==="play") showPreviewProgress();
    else if (action.startsWith("ctl:larp:")) { larpPreview(action); view(); }
    else if (action==="recommend" && state.larpControls) { state.moved="@recommended"; view(); }
    else if (action.startsWith("mp:fav:")) {
        const a=decodeURIComponent(action.slice(7)), favs=(state.mp?.favorites||"").split(",").filter(Boolean);
        const i=favs.indexOf(a); if (i>=0) favs.splice(i,1); else favs.push(a);
        state.mp={...state.mp,favorites:favs.join(",")}; view();
    }
    else if (action.startsWith("mp:details:")) {
        const a=decodeURIComponent(action.slice(11)), s=(state.mp?.found?.servers||[]).find(x=>x.address===a);
        state.mp={...state.mp,details:{address:a,loading:false,data:s?.details||null,error:s?.details?null:"no answer"}}; view();
    }
    else if (action.startsWith("option:")) {
        const [,key,value]=action.split(":");
        state.options[key].current=value; view();
    }
}
function icon(name) {
    const image = document.createElement("img");
    image.src = "icons/"+name+".svg"; image.alt = ""; return image;
}
function flag(lang) {
    const image = document.createElement("img"); image.className="flag"; image.src="flags/"+lang.flag+".svg"; image.alt=""; return image;
}
function selectLanguage(tag) {
    language = locales.get(tag) || locales.get("en-US");
    document.documentElement.lang = language.tag;
    document.documentElement.dir = language.tag === "ar-SA" ? "rtl" : "ltr";
    all("[data-t]").forEach(el => el.textContent = word(el.dataset.t));
    all("[data-ph]").forEach(el => el.placeholder = word(el.dataset.ph));
    requestAnimationFrame(placeInk);
    all("[data-label]").forEach(el => { el.title=word(el.dataset.label); el.setAttribute("aria-label",el.title); });
    $("longLocale").replaceChildren(flag(language), document.createTextNode(language.name));
    if (typeof state!=="undefined"&&state.update) setTimeout(renderUpdate);
    const countryNames=new Intl.DisplayNames([language.tag],{type:"region"});
    for (const el of $("languages").children) {
        el.setAttribute("aria-pressed",String(el.dataset.tag===tag));
        el.querySelector(".country").textContent=countryNames.of(locales.get(el.dataset.tag).flag.toUpperCase());
    }
    for (const el of $("languageList").children) {
        el.setAttribute("aria-selected",String(el.dataset.tag===tag));
        el.querySelector("small").textContent=countryNames.of(locales.get(el.dataset.tag).flag.toUpperCase());
    }
}
let optionStamp="";
function optionName(key,value,opt) {
    const missing=(opt?.missing||[]).includes(value) ? " · "+word("missing") : "";
    if (value==="0" || value==="off") return word("off");
    if (key==="engine") return {leonida:"Leonida Continued", sandbar:"VIctory-SandBar", darner:"Darner", foxhound:"Foxhound v0.8.2"}[value]||value;
    if (key==="resolution") return value==="4k" ? "4K · Series X" : value+"p · Series "+(value==="1080"?"S":"X");
    if (key==="framegen") {
        if (value.startsWith("mfg")) return "MFG "+value.slice(3)+"×";
        if (value==="fsr") return "AMD FSR 3 · 2×"+missing;
        if (value==="lossless") return "Lossless Scaling";
        return "NVIDIA DLSS "+(value==="1"?2:value)+"×";
    }
    if (key==="dlss") return {dlaa:"DLAA",ultraperformance:"Ultra Performance"}[value] || value.charAt(0).toUpperCase()+value.slice(1);
    if (key==="dlss_preset") return value==="default" ? word("driver") : value.toUpperCase()+" · "+("ef".includes(value)?"CNN":"Transformer");
    if (key==="raytracing") return word("on")+" · "+word("experimental");
    if (key==="display") return word(value);
    if (key==="fps") return (value==="title"?"30":value)+" FPS";
    if (key==="vram") return value==="auto" ? word("auto") : value+" GB";
    if (key==="textures") return word(value);
    if (key==="water") return word(value==="light"?"waterlight":"nopatches");
    if (key==="ambient") return "× "+Number(value).toLocaleString(language.tag,{minimumFractionDigits:1});
    if (key==="priority") return word(value);
    if (key==="profile") return word("profile")+" "+value;
    if (key==="log") return word(value==="full"?"full":"warnings");
    if (key==="build") return word(value);
    return value;
}
// Leonida's and SandBar's Graphics page, in the launcher's language (languages.js, lx_*); the launcher sends values and
// what goes into their names (render sizes, MFG Unlocker, experimental), the page writes them.
const lx = k => word("lx_"+k) || locales.get("en-US").words["lx_"+k] || k;
const lxTitles = { lx_quality:"t_quality", lx_model:"t_model", lx_fg:"t_fg", lx_rt:"t_rt", lx_vignette:"t_vignette", lx_blur:"t_blur",
    lx_fpsline:"t_fpsline", lx_stats:"t_stats", lx_wait:"t_wait", lx_warm:"t_warm" };
function lxTitle(key) {
    if (lxTitles[key]) return lx(lxTitles[key]);
    if (key==="lx_fps") return word("fps");
    if (key==="lx_screen") return word("fullscreen");
    if (key==="lx_smooth") return "NVIDIA Smooth Motion";
    return word(key)||key;
}
const lxModes = { dlaa:"DLAA · 100%", quality:"Quality · 67%", balanced:"Balanced · 60%", performance:"Performance · 50%", ultra:"Ultra Performance · 33%" };
const lxModels = { F:"F · CNN (Ultra Performance)", E:"E · CNN", K:"K · Transformer", J:"J · Transformer", L:"L · Transformer 2", M:"M · Transformer 2" };
function lxName(key,value,opt) {
    const info=(opt.info||{})[value]||"";
    switch (key) {
        case "lx_quality": return lxModes[value]+(info?" · "+info:"");
        case "lx_model": return value==="auto" ? word("auto") : lxModels[value]||value;
        case "lx_fg":
            if (value==="off") return word("off");
            if (value==="fsr2") return "AMD FSR · 2×";
            return "NVIDIA DLSS · "+value.slice(4)+"×"+(info.includes("u")?" · MFG Unlocker":"")+(info.includes("e")?" · "+word("experimental"):"");
        case "lx_fps": return value==="30" ? "30 FPS · "+lx("v_steady") : value+" FPS";
        case "lx_wait": return {"0":lx("v_never"), "100":"100 "+lx("v_ms")+" · "+lx("v_smooth"), "1000":"1 "+lx("v_s"), "10000":"10 "+lx("v_s")+" · "+lx("v_nomiss")}[value]||value;
        case "lx_warm": return value==="all" ? lx("v_all") : lx("v_used");
        case "lx_console": return value==="series-s" ? "Series S" : "Series X";
        case "lx_upscaler": return {dlss:"NVIDIA DLSS", fsr:"AMD FSR", native:lx("u_off")}[value]||value;
    }
    return value;
}
// LARP's settings (Larp.cs): their values as the page names them (larp-labels.js).
const onOff = v => word(v==="off"||v==="0" ? "off" : "on");
function lpName(key,value) {
    if (value==="default") return lp("v_default");
    if (value==="auto") return lp("v_auto");
    switch (key) {
        case "console": return value==="series-s" ? "Xbox Series S" : "Xbox Series X";
        case "resolution": return value.replace("x"," × ");
        case "display_mode": return lp("v_"+value);
        case "frame_rate": return value+" FPS";
        case "sync_interval": return value==="1" ? lp("v_refresh1") : lpn("v_refreshn",value);
        case "upscaler": return {off:lp("v_upscaler_off"),dlss:"NVIDIA DLSS",fsr:"AMD FSR",dittosr:"DittoSR"}[value]||value;
        case "upscaler_mode": return lp("v_"+value.replace(" ","_"));
        case "upscaler_sharpening": return value==="off" ? word("off") : Math.round(value*100)+"%";
        case "scaling_mode": { const [a,b]=value.split("/"); return value+" · "+Math.round(100*a/b)+"%"; }
        case "taa": return value==="0" ? word("off") : lp(value==="1"?"v_taa_on":"v_taa_strong");
        case "frame_generation": return value==="off" ? word("off") : value.replace("x","×");
        case "frame_generator": return {dlss:"NVIDIA DLSS",fsr:"AMD FSR",mvfg:"MVFG",ditto:"DittoSR"}[value]||value;
        case "fg_backend": return value==="ngx" ? lp("v_ngx") : "NVIDIA Streamline";
        case "reflex": return value==="boost" ? lp("v_boost") : onOff(value);
        case "texture_detail": return lp({"full":"v_full","1 level down":"v_down1","2 levels down":"v_down2"}[value]);
        case "exposure": return value+" EV";
        case "gamma": return value+(value==="15" ? " · "+lp("v_standard") : "");
        case "motion_blur_scale": return "× "+value;
        case "language": try { const n=new Intl.DisplayNames([language.tag],{type:"language"}).of(value); return n.charAt(0).toLocaleUpperCase(language.tag)+n.slice(1); } catch (e) { return value; }
        case "hud_placement": return lp(value==="centered"?"v_centered":"v_edges");
        case "perf_overlay": return value==="0" ? word("off") : lp(value==="mini"?"v_small":"v_detailed");
        case "stream_budget": case "card_budget": return lpn("v_mb",value);
        case "preload_threads": return lp("v_"+value);
        case "pipeline_wait": return value==="0" ? lp("v_wait0") : lpn("v_ms_frame",value);
        case "hdr_paper_white": return lpn("v_nits",value);
    }
    if (["off","on","0","1"].includes(value)) return onOff(value);
    return value;
}
// A row's label: its name, and for LARP's its hint under it.
function rowLabel(key,opt,id) {
    if (!opt.larp) { const s=document.createElement("strong"); if (id) s.id=id; s.textContent=opt.group ? lxTitle(key) : (key==="dlss"?"NVIDIA DLSS":word(key)); return s; }
    const span=document.createElement("span"), s=document.createElement("strong"), small=document.createElement("small");
    if (id) s.id=id; s.textContent=lp("o_"+key); small.textContent=lp("h_"+key)==="h_"+key ? "" : lp("h_"+key);
    span.append(s); if (small.textContent) span.append(small);
    return span;
}
// Why a value is greyed (the build's description, in the launcher's language) and what a choice costs: the reason
// on the greyed value itself, and one quiet line under the row.
const whyOf=(opt,value)=>{ const w=(opt.why||{})[value]||""; return opt.larp&&w ? lp(w) : w; };
function whyLine(opt) {
    // LARP's rows: only when nothing can be picked (a greyed value says why itself).
    if (opt.larp && opt.enabled) return null;
    const texts=[...new Set([...Object.values(opt.why||{}).map(w=>opt.larp?lp(w):w),...(opt.notes||[])])];
    if (!texts.length) return null;
    const p=document.createElement("p"); p.className="why"; p.textContent=texts.join(" ");
    return p;
}
// Cards for a choice of a few (the console, the upscaler): a picture, the name and a chip beside it. The console's
// group heading names its row; the upscaler's cards have their row's name above them.
const cardArt = { "series-s":"art/series-s.png", "series-x":"art/series-x.png", dlss:"brands/nvidia-full.svg", fsr:"brands/amd-full.svg", native:"brands/native.svg" };
function cardsRow(key,opt,locked,big) {
    const wrap=document.createElement("div"), cards=document.createElement("div");
    // (The group's heading names the row.)
    wrap.className="pick-row"+(big?" big":"");
    cards.className="pick"; cards.style.setProperty("--n",opt.values.length);
    cards.setAttribute("role","radiogroup"); cards.setAttribute("aria-label",opt.larp ? lp("o_"+key) : lx(key==="lx_console"?"g_console":"g_upscaler"));
    opt.values.forEach(value=>{
        const card=document.createElement("button"), art=document.createElement("span"), img=document.createElement("img");
        const meta=document.createElement("span"), name=document.createElement("strong"), chip=document.createElement("small");
        card.className="pick-card"; card.setAttribute("role","radio"); card.setAttribute("aria-checked",String(value===opt.current));
        card.disabled=locked||!opt.enabled||(opt.disabled||[]).includes(value);
        if (whyOf(opt,value)) card.title=whyOf(opt,value);
        art.className="pick-art"; img.src=cardArt[value]; img.alt=""; art.append(img);
        // (Chips on the console's cards only.)
        meta.className="pick-meta"; name.textContent=opt.larp ? lpName(key,value) : lxName(key,value,opt); chip.className="chip";
        chip.textContent=opt.larp ? lp(value==="series-s"?"c_s":"c_x") : lx(value==="series-s"?"c_faster":"c_experimental");
        meta.append(name); if (big) meta.append(chip); card.append(art,meta);
        card.onclick=()=>{ if (value!==opt.current) send("option:"+key+":"+value); };
        cards.append(card);
    });
    wrap.append(cards);
    if (opt.larp && lp("h_"+key)!=="h_"+key) { const p=document.createElement("p"); p.className="why"; p.textContent=lp("h_"+key); wrap.append(p); }
    return wrap;
}
// A slider: the choices in their order (opt.order), the one shown beside it; a step the PC cannot take is passed
// over to the nearest one it can.
function sliderRow(key,opt,locked) {
    const row=document.createElement("div"), label=document.createElement("strong"), box=document.createElement("span");
    const range=document.createElement("input"), out=document.createElement("output");
    const order=opt.order||opt.values, name=v=>opt.larp ? lpName(key,v) : opt.labels ? lxName(key,v,opt) : optionName(key,v,opt);
    const allowed=order.map(v=>!(opt.disabled||[]).includes(v));
    row.className="setting quick"; label.textContent=lxTitle(key);
    const labelBox=opt.larp ? rowLabel(key,opt) : label;
    box.className="slider choice"; range.type="range"; range.min=0; range.max=order.length-1; range.step=1;
    range.value=Math.max(0,order.indexOf(opt.current)); range.disabled=locked||!opt.enabled||allowed.filter(Boolean).length<2;
    range.title=[...new Set(order.map(v=>whyOf(opt,v)).filter(Boolean))].join(" ");
    const nearest=i=>{ for (let d=0; d<order.length; d++) { if (allowed[i-d]) return i-d; if (allowed[i+d]) return i+d; } return i; };
    out.textContent=name(opt.current);
    range.oninput=()=>{ const i=nearest(+range.value); range.value=i; out.textContent=name(order[i]); };
    range.onchange=()=>{ const v=order[nearest(+range.value)]; if (v!==opt.current) send("option:"+key+":"+v); };
    box.append(range,out); row.append(labelBox,box);
    return row;
}
// A switch: on stands for opt.on, off for the other value.
function toggleRow(key,opt,locked) {
    const row=document.createElement("div"), label=document.createElement("strong"), sw=document.createElement("button");
    const off=opt.values.find(v=>v!==opt.on), checked=opt.current===opt.on;
    row.className="setting quick"; label.textContent=opt.larp ? lp("o_"+key) : lxTitle(key);
    sw.id=key+"Field"; sw.className="switch"; sw.setAttribute("role","switch"); sw.setAttribute("aria-checked",String(checked));
    sw.setAttribute("aria-label",label.textContent);
    sw.disabled=locked||!opt.enabled||(opt.disabled||[]).includes(checked?off:opt.on);
    if (whyOf(opt,checked?off:opt.on)) sw.title=whyOf(opt,checked?off:opt.on);
    sw.onclick=()=>send("option:"+key+":"+(checked?off:opt.on));
    row.append(opt.larp ? rowLabel(key,opt) : label,sw);
    return row;
}
function renderOptions(busy) {
    const locked=Boolean(host && busy && !state.darnerGraphics);
    const stamp=JSON.stringify([language.tag,locked,state.options,state.moved]);
    if (stamp===optionStamp) return;
    const focused=$("quick").contains(document.activeElement) && (document.activeElement.id || document.activeElement.closest(".quick")?.querySelector(".field")?.id);
    optionStamp=stamp; $("quick").replaceChildren();
    // What the latest choice moved elsewhere and why, or that the game's F1 menu changed settings.
    if (state.moved) {
        const p=document.createElement("p"); p.className="why moved"; p.setAttribute("role","status");
        p.textContent=state.moved==="@imported" ? (word("settingsImported")||locales.get("en-US").words.settingsImported)
            : state.moved==="@recommended" ? lp("recommendedDone") : state.moved.split("\n").join(" · ");
        $("quick").append(p);
    }
    const addWhy=opt=>{ const p=whyLine(opt); if (p) $("quick").append(p); };
    let group="";
    // In the launcher's order (optionOrder): the object's own keys arrive sorted.
    const options=state.options||{}, keys=(state.optionOrder||Object.keys(options)).filter(k=>options[k]);
    for (const key of keys) {
        const opt=options[key];
        if (opt.group && opt.group!==group) {
            group=opt.group;
            const h=document.createElement("h2"); h.className="group"; h.textContent=opt.larp ? lp("g_"+group) : lx("g_"+group); $("quick").append(h);
        }
        if (opt.control==="cards") { $("quick").append(cardsRow(key,opt,locked,key==="lx_console"||key==="console")); addWhy(opt); continue; }
        if (opt.control==="slider") { $("quick").append(sliderRow(key,opt,locked)); addWhy(opt); continue; }
        if (opt.control==="toggle") { $("quick").append(toggleRow(key,opt,locked)); addWhy(opt); continue; }
        const shown=value=>opt.larp ? lpName(key,value) : opt.labels ? lxName(key,value,opt) : optionName(key,value,opt);
        const row=document.createElement("div"), label=document.createElement("strong"), button=document.createElement("button");
        const current=document.createElement("span"), arrow=document.createElement("i"), list=document.createElement("div");
        row.className="setting quick"; label.id=key+"Label"; label.textContent=opt.larp ? lp("o_"+key) : opt.group ? lxTitle(key) : (key==="dlss"?"NVIDIA DLSS":word(key));
        current.id=key+"Value"; current.textContent=shown(opt.current);
        arrow.setAttribute("aria-hidden","true"); arrow.append(icon("chevron-down"));
        button.className="field"; button.id=key+"Field"; button.disabled=locked||!opt.enabled;
        button.setAttribute("aria-labelledby",label.id+" "+current.id);
        button.setAttribute("aria-haspopup","listbox"); button.setAttribute("aria-expanded","false");
        list.id=key+"List"; list.className="option-list"; list.popover="auto";
        list.setAttribute("role","listbox"); list.setAttribute("aria-labelledby",label.id);
        button.setAttribute("popovertarget",list.id); button.setAttribute("aria-controls",list.id);
        button.append(current,arrow);
        for (const value of opt.values) {
            const item=document.createElement("button");
            item.setAttribute("role","option"); item.tabIndex=-1;
            item.setAttribute("aria-selected",String(value===opt.current));
            item.textContent=shown(value); if (opt.names && !opt.labels) item.title=opt.names[opt.values.indexOf(value)]||"";
            if ((opt.disabled||[]).includes(value)) { item.disabled=true; if (whyOf(opt,value)) item.title=whyOf(opt,value); }
            item.onclick=()=>{
                list.hidePopover(); button.focus({preventScroll:true});
                send("option:"+key+":"+value);
            };
            list.append(item);
        }
        row.append(opt.larp ? rowLabel(key,opt,label.id) : label,button,list); $("quick").append(row); wireList(button,list); addWhy(opt);
    }
    if (focused) $(focused)?.focus({preventScroll:true});
}
function view() {
    const busy=Boolean(state.phase), online=game==="online";
    document.body.classList.toggle("online",online);
    document.body.classList.toggle("busy",busy);
    const inSettings=tab==="settings";
    document.body.classList.toggle("in-settings",inSettings);
    document.body.classList.toggle("bare",tab==="donate"||tab==="socials");
    document.querySelector(".shelf").hidden=inSettings;
    document.querySelector(".settings-nav").hidden=!inSettings;
    $("collapse").hidden=inSettings;
    $("conceptPreferences").hidden=!!host;
    all("[data-group]").forEach(el=>{
        const active=el.dataset.group===settingsGroup;
        el.setAttribute("aria-current",active?"page":"false");
        $(el.dataset.group).hidden=!active;
    });
    all("[data-tab]").forEach(el=> { const active=tab===el.dataset.tab; el.setAttribute("aria-current",active?"page":"false"); $(el.dataset.tab).hidden=!active; });
    placeInk();
    all("[data-game]").forEach(el=> { const active=el.dataset.game===game; el.classList.toggle("selected",active); el.setAttribute("aria-pressed",String(active)); });
    $("heroLogo").closest(".hero").hidden=online;
    const mp=state.mp||{}, mpReady=Boolean(mp.available);
    $("mpBrowser").hidden=!online||tab!=="games";
    $("mpDirect").disabled=$("mpSubmit").disabled=busy||!mpReady;
    all("#mpForm input").forEach(el=>el.disabled=busy);
    if (!mpFilled&&state.mp) { mpFilled=true; $("mpServer").value=mp.server||""; }
    if (document.activeElement!==$("mpMasterInput")) $("mpMasterInput").value=mp.master||"";
    if (online) { renderServers(); renderDetails(); mpMaybeRefresh(); }
    $("primary").textContent = word(online?(busy?"preparing":"mpConnect"):busy?"preparing":state.installed?"play":"select");
    $("primary").disabled=busy||(online&&!mpReady);
    $("setPath").disabled=busy; $("setCache").disabled=busy; $("setStreamline").disabled=busy; $("setRecommended").disabled=busy; $("extraBox").disabled=busy;
    $("cacheValue").textContent=state.cache||"";
    $("setStreamline").closest(".setting").hidden=Boolean(state.larpControls);
    $("streamlineValue").textContent=state.streamline||word("notset");
    if (document.activeElement!==$("extraBox") && $("extraBox").value!==(state.extra||"")) $("extraBox").value=state.extra||"";
    $("skip").hidden=!busy||!state.canSkip; $("cancel").hidden=!busy;
    $("pathValue").textContent=state.path||word("notset");
    const phases={"Checking shader cache":"files","Checking game files":"files","Preparing shaders":"shaders","Preparing pipelines":"pipelines","Starting the game":"starting","Waiting for the first frame":"firstframe","Fetching Microsoft's Direct3D 12 runtime":"runtime"};
    let key=phases[state.phase] || (online?(mpReady?"ready":"mpOff"):state.installed?"ready":"notset");
    let detail=busy||!online?"Grand Theft Auto VI":"Grand Theft Auto Online II";
    const [a,b,c,d]=state.counters||[];
    if (state.phase==="Preparing shaders"&&state.metric==="shaders") detail=[fmt(a)+" "+word("cached"),fmt(b)+" "+word("translated"),fmt(c)+" "+word("unsupported")].join(" · ");
    if (state.phase==="Preparing pipelines"&&state.metric==="pipelines") {
        detail=[a ? fmt(a)+" "+word("carried") : "",d ? fmt(d)+" "+word("unavailable") : ""].filter(Boolean).join(" · ");
    }
    if (!busy&&state.status) {
        if (state.status==="Cancelled.") key="cancelled";
        else if (state.status.startsWith("The title ended (code 0)")) key="ended";
        else { key="issue"; detail=state.status; }
    }
    $("activity").hidden=tab!=="games" || (!busy && key!=="issue" && key!=="mpOff");
    $("activityLogs").hidden=busy;
    setAnimated($("footTitle"),word(key)); $("footDetail").textContent=detail;
    const measured=busy&&state.maximum>0&&state.current>=0;
    $("progress").hidden=!busy;
    $("progress").setAttribute("aria-label",word(key));
    if(measured) $("progress").setAttribute("aria-valuenow", Math.round(100*state.current/state.maximum));
    else $("progress").removeAttribute("aria-valuenow");
    $("progress").classList.toggle("unknown",busy&&!measured);
    $("progress").firstElementChild.style.width=measured?Math.min(100,100*state.current/state.maximum)+"%":"100%";
    countTo(measured?state.current:null,measured?state.maximum:0);
    renderOptions(busy);
    renderControls();
    renderAbout();
}
function setAnimated(el,text) {
    if (el.textContent===text) return;
    el.textContent=text; el.classList.remove("swap"); void el.offsetWidth; el.classList.add("swap");
}
let shown=null, countFrame=0;
function countTo(value,max) {
    cancelAnimationFrame(countFrame);
    const paint=v=>{
        $("fraction").textContent=v===null?"":fmt(Math.round(v))+" / "+fmt(max)+" "+word("processed");
        $("percent").textContent=v===null?"":new Intl.NumberFormat(language.tag,{style:"percent"}).format(v/max);
    };
    if (value===null || shown===null || matchMedia("(prefers-reduced-motion:reduce)").matches || value<shown) { shown=value; paint(value); return; }
    const from=shown, start=performance.now(), span=620;
    const step=now=>{
        const k=Math.min(1,(now-start)/span), e=1-Math.pow(1-k,3);
        shown=from+(value-from)*e; paint(shown);
        if (k<1) countFrame=requestAnimationFrame(step);
    };
    countFrame=requestAnimationFrame(step);
}
function placeInk() {
    const on=document.querySelector("header nav [aria-current=page]"), ink=document.querySelector(".tab-ink");
    if (!on || !ink) return;
    ink.style.width=on.offsetWidth+"px";
    ink.style.transform="translateX("+on.offsetLeft+"px)";
}
addEventListener("resize",placeInk);
document.fonts?.ready.then(placeInk);
// Wallet addresses: shown and copyable once they are filled in (data-address), "coming soon" until then.
for (const coin of all(".coin")) {
    const code=coin.querySelector(".address"), button=coin.querySelector(".copy"), address=code.dataset.address;
    if (!address) continue;
    code.removeAttribute("data-t"); code.textContent=address; button.disabled=false;
    button.onclick=async()=>{
        try { await navigator.clipboard.writeText(address); } catch { return; }
        button.classList.add("done"); button.textContent=word("copied");
        setTimeout(()=>{ button.classList.remove("done"); button.textContent=word("copy"); },1600);
    };
}
$("extraBox").addEventListener("change",()=>send("extra:"+encodeURIComponent($("extraBox").value)));

// ---- Controls: the same controls.txt the game reads (it picks up a change within half a second) ----
const controlGroups=[["movement",["move_up","move_down","move_left","move_right"]],["camera",["look_up","look_down","look_left","look_right"]],
    ["buttons",["a","b","x","y","lb","rb","lt","rt","ls","rs"]],["dpad",["up","down","left","right"]],["system",["menu","view"]]];
const actionLabels={
    en:{menu:"Menu",view:"View",a:"A",b:"B",x:"X",y:"Y",up:"Up",down:"Down",left:"Left",right:"Right",lb:"Bumper LB",rb:"Bumper RB",ls:"Press LS",rs:"Press RS",lt:"Trigger LT",rt:"Trigger RT",move_up:"Forward",move_down:"Back",move_left:"Left",move_right:"Right",look_up:"Look up",look_down:"Look down",look_left:"Look left",look_right:"Look right"},
    ru:{menu:"Меню",view:"Обзор",a:"A",b:"B",x:"X",y:"Y",up:"Вверх",down:"Вниз",left:"Влево",right:"Вправо",lb:"Бампер LB",rb:"Бампер RB",ls:"Нажатие LS",rs:"Нажатие RS",lt:"Курок LT",rt:"Курок RT",move_up:"Вперёд",move_down:"Назад",move_left:"Влево",move_right:"Вправо",look_up:"Взгляд вверх",look_down:"Взгляд вниз",look_left:"Взгляд влево",look_right:"Взгляд вправо"}
};
const vkNames={8:"Backspace",9:"Tab",13:"Enter",16:"Shift",17:"Ctrl",18:"Alt",20:"Caps Lock",27:"Esc",32:"Space",33:"Page Up",34:"Page Down",35:"End",36:"Home",37:"←",38:"↑",39:"→",40:"↓",45:"Insert",46:"Delete",186:";",187:"=",188:",",189:"-",190:".",191:"/",192:"`",219:"[",220:"\\",221:"]",222:"'"};
function vkName(vk){
    const ru=language.tag==="ru-RU"||language.tag==="uk-UA";
    const mouse={1:ru?"ЛКМ":"Left mouse",2:ru?"ПКМ":"Right mouse",4:ru?"СКМ":"Middle mouse",5:ru?"Мышь 4":"Mouse 4",6:ru?"Мышь 5":"Mouse 5"};
    if(mouse[vk]) return mouse[vk];
    if(vkNames[vk]) return vkNames[vk];
    if((vk>=48&&vk<=57)||(vk>=65&&vk<=90)) return String.fromCharCode(vk);
    if(vk>=112&&vk<=123) return "F"+(vk-111);
    if(vk>=96&&vk<=105) return "Num "+(vk-96);
    return "0x"+vk.toString(16).toUpperCase();
}
let listening=null, controlsStamp="";
function controlsDefault(){
    return {names:["menu","view","a","b","x","y","up","down","left","right","lb","rb","ls","rs","lt","rt","move_up","move_down","move_left","move_right","look_up","look_down","look_left","look_right"],
        keys:[0x1B,0,0x09,0,0x0D,0x20,0x08,0,0x58,0,0x59,0,0x26,0,0x28,0,0x25,0,0x27,0,0x51,0,0x45,0,0x46,0x10,0x48,0x04,0x5A,0x02,0x43,0x01,0x57,0,0x53,0,0x41,0,0x44,0,0x49,0,0x4B,0,0x4A,0,0x4C,0],
        mouse:true,sensitivity:1,invertY:false,deadzone:0.2};
}
let justSet=-1;
function setKey(index,vk){
    const c=state.controls||(state.controls=controlsDefault());
    c.keys[index]=vk; controlsStamp=""; justSet=vk?index:-1; renderControls(); send("ctl:key:"+index+":"+vk);
    const k=document.querySelector('.keycap[data-index="'+index+'"],.bigkey[data-index="'+index+'"]');
    if(k&&vk){ k.classList.add("set"); setTimeout(()=>k.classList.remove("set"),800); }
}
function stopListening(){ if(listening){ listening.el.classList.remove("listening"); listening=null; controlsStamp=""; renderControls(); } }

// ---- Gamepad glyphs: Kenney's Input Prompts (CC0, library/pad), Xbox and PlayStation side by side;
// the D-pad drawn here in the same style, the direction's arm filled with gold that fades to the centre ----
const svgNS="http://www.w3.org/2000/svg";
function padImg(file,cls,title){
    const i=document.createElement("img"); i.src="pad/"+file+".svg"; i.className="pad-glyph "+cls; i.alt=""; i.title=title; return i;
}
let dpadIds=0;
function dpad(dir){
    const id="dpad"+(++dpadIds);
    const plus="M24 6 H40 Q42 6 42 8 V22 H56 Q58 22 58 24 V40 Q58 42 56 42 H42 V56 Q42 58 40 58 H24 Q22 58 22 56 V42 H8 Q6 42 6 40 V24 Q6 22 8 22 H22 V8 Q22 6 24 6 Z";
    // the arm and the gradient's direction: from its tip (full gold) to the centre (none)
    const arm={up:["22","6","20","26","0","0","0","1"],down:["22","32","20","26","0","1","0","0"],left:["6","22","26","20","0","0","1","0"],right:["32","22","26","20","1","0","0","0"]}[dir];
    const s=document.createElementNS(svgNS,"svg"); s.setAttribute("viewBox","0 0 64 64"); s.setAttribute("class","pad-glyph dpad");
    s.innerHTML='<defs><linearGradient id="'+id+'g" x1="'+arm[4]+'" y1="'+arm[5]+'" x2="'+arm[6]+'" y2="'+arm[7]+'">'
        +'<stop offset="0" stop-color="#ffb827"/><stop offset=".55" stop-color="#ffb827" stop-opacity=".55"/><stop offset="1" stop-color="#ffb827" stop-opacity="0"/></linearGradient>'
        +'<clipPath id="'+id+'c"><path d="'+plus+'"/></clipPath></defs>'
        +'<path d="'+plus+'" fill="#1f2023"/>'
        +'<rect x="'+arm[0]+'" y="'+arm[1]+'" width="'+arm[2]+'" height="'+arm[3]+'" fill="url(#'+id+'g)" clip-path="url(#'+id+'c)"/>'
        +'<path d="'+plus+'" fill="none" stroke="#ffffff" stroke-width="3.2" stroke-linejoin="round"/>';
    return s;
}
function padGlyphs(name){
    const face={a:"A / Cross",b:"B / Circle",x:"X / Square",y:"Y / Triangle"};
    if(face[name]) return [padImg("xbox_"+name,"face","Xbox "+name.toUpperCase()),padImg("ps_"+name,"face","PlayStation "+face[name].split(" / ")[1])];
    const big={lb:["LB","L1"],rb:["RB","R1"],lt:["LT","L2"],rt:["RT","R2"],ls:["LS","L3"],rs:["RS","R3"]}[name];
    if(big) return [padImg("xbox_"+name,"shoulder","Xbox "+big[0]),padImg("ps_"+name,"shoulder","PlayStation "+big[1])];
    if(["up","down","left","right"].includes(name)) return [dpad(name)];
    if(name==="menu") return [padImg("xbox_menu","face","Xbox Menu"),padImg("ps_menu","face","PlayStation Options")];
    if(name==="view") return [padImg("xbox_view","face","Xbox View"),padImg("ps_view","face","PlayStation Create")];
    return [];
}

function keyButton(c,index,cls,label){
    const vk=c.keys[index];
    const cap=document.createElement("button"); cap.type="button"; cap.className=cls+(vk?"":" empty");
    cap.dataset.index=index;
    const name=document.createElement("b"); name.textContent=vk?vkName(vk):"+"; cap.append(name);
    if(vk&&vkName(vk).length>6) cap.classList.add("long");
    const l=document.createElement("small"); l.textContent=label||""; cap.append(l);
    if(vk&&c.keys.filter(k=>k===vk).length>1){ cap.classList.add("conflict"); cap.title=word("conflict"); }
    if(vk){
        const clear=document.createElement("span"); clear.className="clear"; clear.textContent="×"; clear.setAttribute("aria-hidden","true"); cap.append(clear);
    }
    cap.addEventListener("mousedown",e=>{
        if(e.target.classList.contains("clear")){ e.preventDefault(); e.stopPropagation(); setKey(index,0); return; }
        if(listening&&listening.index===index){
            // a mouse button while waiting: that button is the key
            e.preventDefault();
            const vkMouse={0:1,2:2,1:4,3:5,4:6}[e.button];
            listening.el.classList.remove("listening"); listening=null;
            if(vkMouse) setKey(index,vkMouse);
            return;
        }
        if(e.button!==0) return;
        e.preventDefault();
        stopListening();
        listening={index,el:cap,label:l.textContent}; cap.classList.add("listening"); name.textContent="…"; l.textContent=word("pressKey"); cap.focus();
    });
    cap.addEventListener("contextmenu",e=>e.preventDefault());
    return cap;
}
function renderControls(){
    const larp=Boolean(state.larpControls);
    $("padControls").hidden=larp; $("larpControls").hidden=!larp;
    if (larp) { renderLarpControls(); return; }
    const c=state.controls||controlsDefault();
    const keysWhy=(state.unsupported||{})["controls.keys"]||"";
    const stamp=JSON.stringify([language.tag,c,keysWhy]);
    if(listening||stamp===controlsStamp) return;
    controlsStamp=stamp;
    // Key bindings the chosen build does not read: shown, but locked, with why (its description, library/builds).
    $("keysWhy").hidden=!keysWhy; $("keysWhy").textContent=keysWhy;
    for(const id of ["padMove","padLook","bindings"]){ $(id).inert=Boolean(keysWhy); $(id).classList.toggle("unsupported",Boolean(keysWhy)); }
    const labels=actionLabels[language.tag==="ru-RU"||language.tag==="uk-UA"?"ru":"en"];
    const at=name=>c.names.indexOf(name);
    // movement and camera as key clusters (the primary key), laid out like the keys themselves
    for(const [pad,names] of [["padMove",["move_up","move_left","move_down","move_right"]],["padLook",["look_up","look_left","look_down","look_right"]]]){
        const box=$(pad); box.replaceChildren();
        names.forEach((name,n)=>{
            const k=keyButton(c,2*at(name),"bigkey k"+n,labels[name]);
            box.append(k);
        });
    }
    // the rest: two columns, a primary key and a second one (or +)
    const box=$("bindings"); box.replaceChildren();
    for(const [group,names] of controlGroups.filter(g=>g[0]!=="movement"&&g[0]!=="camera")){
        const h=document.createElement("h2"); h.className="group"; h.textContent=word(group); box.append(h);
        const grid=document.createElement("div"); grid.className="bindgrid";
        // which icon is which pad: once, over the first group's columns (the D-pad is one glyph for both)
        for(const _ of group==="buttons"?[0,1]:[]){
            const head=document.createElement("div"); head.className="bindhead";
            for(const [t,file] of [["Xbox","xbox"],["PlayStation","playstation"]]){ const h=document.createElement("img"); h.src="brands/"+file+".svg"; h.alt=t; h.title=t; head.append(h); }
            grid.append(head);
        }
        for(const name of names){
            const i=at(name); if(i<0) continue;
            const row=document.createElement("div"); row.className="bind";
            // the pad's own buttons, Xbox and PlayStation, named for screen readers
            row.setAttribute("aria-label",labels[name]); row.title=labels[name];
            const glyphs=padGlyphs(name);
            const xbox=document.createElement("span"); xbox.className="pad-cell"; xbox.append(glyphs[0]);
            row.append(xbox);
            if(glyphs[1]){ const ps=document.createElement("span"); ps.className="pad-cell"; ps.append(glyphs[1]); row.append(ps); }
            else xbox.classList.add("both");
            row.append(document.createElement("span"), keyButton(c,2*i,"keycap"), keyButton(c,2*i+1,"keycap second"));
            grid.append(row);
        }
        box.append(grid);
    }
    $("ctlMouse").checked=c.mouse; $("ctlInvert").checked=c.invertY;
    if(document.activeElement!==$("ctlSens")) $("ctlSens").value=c.sensitivity;
    if(document.activeElement!==$("ctlDead")) $("ctlDead").value=c.deadzone;
    $("ctlSensOut").textContent=Number($("ctlSens").value).toFixed(2);
    $("ctlDeadOut").textContent=Math.round($("ctlDead").value*100)+" %";
}
addEventListener("keydown",e=>{
    if(larpListening){
        e.preventDefault(); e.stopPropagation();
        const key=larpListening; larpStop();
        if(e.key!=="Escape"&&e.keyCode) larpBind(key,e.keyCode);
        return;
    }
    if(!listening) return;
    e.preventDefault(); e.stopPropagation();
    const index=listening.index; listening.el.classList.remove("listening"); listening=null;
    if(e.keyCode) setKey(index,e.keyCode);
},true);
addEventListener("mousedown",e=>{ if(listening&&!listening.el.contains(e.target)) stopListening(); },true);
$("ctlMouse").addEventListener("change",e=>{ (state.controls||(state.controls=controlsDefault())).mouse=e.target.checked; send("ctl:mouse:"+(e.target.checked?1:0)); });
$("ctlInvert").addEventListener("change",e=>{ (state.controls||(state.controls=controlsDefault())).invertY=e.target.checked; send("ctl:invert:"+(e.target.checked?1:0)); });
$("ctlSens").addEventListener("input",e=>{ $("ctlSensOut").textContent=Number(e.target.value).toFixed(2); });
$("ctlSens").addEventListener("change",e=>{ (state.controls||(state.controls=controlsDefault())).sensitivity=+e.target.value; send("ctl:sens:"+e.target.value); });
$("ctlDead").addEventListener("input",e=>{ $("ctlDeadOut").textContent=Math.round(e.target.value*100)+" %"; });
$("ctlDead").addEventListener("change",e=>{ (state.controls||(state.controls=controlsDefault())).deadzone=+e.target.value; send("ctl:dead:"+e.target.value); });

// ---- About ----
// The About page's list of fixes for the engine chosen (languages.js, about_*).
const aboutFixes = { foxhound:["f1","f2","f3","f4","f5","f6","f7","f8"], leonida:["l1","l2","l3","l4","l5","l6","l7"], sandbar:["s1","s2","s3"], darner:[] };
const larpFixes = ["a_1","a_2","a_3","a_4","a_5","a_6"];
const aboutWord = k => word("about_"+k) || locales.get("en-US").words["about_"+k] || k;
function renderAbout(){
    const a=state.about||{launcher:"1.0",base_:"Foxhound v0.8.2 (2602512)",engine:"—"};
    $("aboutVersion").textContent=word("version")+" "+a.launcher;
    const u=state.updateCheck||"";
    $("updateCheckState").textContent=u ? lp("u_"+u) : "Brokestar Launcher "+a.launcher;
    $("updateCheck").disabled=u==="checking";
    $("aboutEngine").textContent=a.engine||"—";
    $("aboutBase").textContent=a.base_||"";
    const list=a.kind==="larp" ? larpFixes.map(lp) : (aboutFixes[a.kind]||aboutFixes.foxhound).map(aboutWord);
    $("credits").textContent=aboutWord("photos")+": Der. Bellemer, Newfiebluejay · Wikimedia Commons · CC BY 4.0";
    $("fixList").replaceChildren(...list.map(t=>{const li=document.createElement("li"); li.textContent=t; return li;}));
}

function openLanguage() {
    $("langClose").hidden=false;
    if (!$("languageDialog").open) $("languageDialog").showModal();
}
// The launcher's own update: offered, downloading, installing, failed, or one to take from the release page.
function renderUpdate() {
    const u=state.update, box=$("update");
    box.hidden=!u||!state.language;
    if (box.hidden) return;
    const mb=n=>new Intl.NumberFormat(language.tag,{style:"unit",unit:"megabyte",maximumFractionDigits:0}).format(n/1048576);
    const phase=u.phase, busy=phase==="downloading"||phase==="installing";
    const pct=phase==="installing"?100:u.percent;
    box.classList.toggle("busy",busy);
    box.classList.toggle("failed",phase==="failed");
    $("updateTitle").textContent=word("updateTitle").replace("{v}",u.version);
    $("updateLead").textContent=phase==="downloading"?(u.size?mb(u.size*pct/100)+" / "+mb(u.size):pct+"%")
        :phase==="installing"?word("updateInstalling")+" "+word("updateRestart")
        :phase==="failed"?word("updateFailed"):phase==="manual"?word("updateManual")
        :u.current+" → "+u.version+(u.size?" · "+mb(u.size):"");
    $("updateBar").style.width=pct+"%";
    $("updateNow").textContent=phase==="manual"?word("updateAll"):phase==="failed"?word("updateRetry"):word("updateNow");
    $("updateNow").disabled=busy||Boolean(state.phase);
    $("updateNow").onclick=()=>send(phase==="manual"?"update:page":"update:install");
    $("updateNotes").textContent=word("updateNotes");
    $("updateNotes").hidden=!u.page||phase==="manual";
    $("updateNotes").onclick=()=>send("update:page");
    $("updateClose").hidden=busy;
    $("updateClose").title=word("updateLater"); $("updateClose").setAttribute("aria-label",word("updateLater"));
    $("updateClose").onclick=()=>send("update:later");
}
function receive(data) {
    state=data;
    if (language.tag!==state.language&&locales.has(state.language)) selectLanguage(state.language);
    view();
    renderUpdate();
    if (!state.language && !greeted) { greeted=true; tab="settings"; view(); openLanguage(); }
}
all("[data-i]").forEach(el=>el.append(icon(el.dataset.i)));
all("[data-tab]").forEach(el=>el.onclick=()=>{$("languageList").hidePopover();tab=el.dataset.tab;view();});
all("[data-group]").forEach(el=>el.onclick=()=>{settingsGroup=el.dataset.group;view();});
all("[data-game]").forEach(el=>el.onclick=()=>{game=el.dataset.game;tab="games";view();});
all("[data-act]").forEach(el=>el.onclick=()=>send(el.dataset.act));
for (const lang of locales.values()) {
    const btn=document.createElement("button"), name=document.createElement("span"), country=document.createElement("strong");
    country.className="country";
    btn.dataset.tag=lang.tag; name.lang=lang.tag; name.textContent=lang.name;
    btn.append(flag(lang),country,name); btn.onclick=()=>{
        if (!state.language) tab="games";
        state.language=lang.tag; selectLanguage(lang.tag); $("languageDialog").close(); view(); send("language:"+lang.tag);
    }; $("languages").append(btn);
    const option=document.createElement("button"), nativeName=document.createElement("span"), region=document.createElement("small");
    option.type="button"; option.dataset.tag=lang.tag; option.setAttribute("role","option"); option.tabIndex=-1;
    nativeName.lang=lang.tag; nativeName.textContent=lang.name;
    option.append(flag(lang),nativeName,region);
    option.onclick=()=>{
        $("languageList").hidePopover(); state.language=lang.tag; selectLanguage(lang.tag);
        view(); send("language:"+lang.tag); $("setLanguage").focus({preventScroll:true});
    };
    $("languageList").append(option);
}
function mpFields() { return encodeURIComponent([$("mpServer").value.trim(),$("mpPassword").value].join(String.fromCharCode(10))); }
function mpConnect() {
    if (!$("mpServer").value.trim()) { $("mpServer").focus(); $("mpServer").placeholder=word("mpNoServer"); return; }
    send("mp:connect:"+mpFields());
}
$("mpForm").onsubmit=e=>{
    e.preventDefault();
    if ($("mpSubmit").disabled||!$("mpServer").value.trim()) return;
    mpConnect(); $("mpAddressDialog").close(); $("mpPassword").value="";
};
$("mpRefresh").onclick=()=>{ mpAsked=Date.now(); send("mp:refresh"); };
$("mpSearch").addEventListener("input",()=>{ mpStamp=""; renderServers(); });
all("[data-mptab]").forEach(el=>el.onclick=()=>{ mpTab=el.dataset.mptab; mpStamp=""; renderServers(); });
$("mpMasterInput").addEventListener("change",()=>send("mp:master:"+encodeURIComponent($("mpMasterInput").value.trim())));
all("[data-sort]").forEach(el=>el.onclick=()=>{
    const key=el.dataset.sort;
    // Players start with the fullest and ping with the quickest; a second click turns it round, a third goes back.
    const first=key==="players"?-1:1;
    if (mpSort.key!==key) mpSort={key,dir:first}; else if (mpSort.dir===first) mpSort.dir=-first; else mpSort={key:"",dir:1};
    mpStamp=""; renderServers();
});
// The list is asked for when the Online card is shown and every 30 s while it stays in view.
function mpMaybeRefresh() {
    const mp=state.mp||{};
    if (!mp.browser||mp.browsing||document.hidden||Date.now()-mpAsked<30000) return;
    mpAsked=Date.now(); send("mp:refresh");
}
setInterval(()=>{ if (game==="online"&&tab==="games") mpMaybeRefresh(); },5000);
const mpRank={online:0,full:1,incompatible:2,offline:3};
function mpList() {
    const found=(state.mp&&state.mp.found)||{}, all=Array.isArray(found.servers)?found.servers:[];
    const q=$("mpSearch").value.trim().toLowerCase();
    const favs=mpFavorites(), src=s=>s.sources||[];
    const inTab={all:()=>true,fav:s=>favs.has(s.address),recent:s=>src(s).includes("recent"),lan:s=>src(s).includes("lan")};

    const rows=all.filter(inTab[mpTab]||inTab.all).filter(s=>!q||[s.name,s.gamemode,s.address,s.description].join(" ").toLowerCase().includes(q));
    const ping=s=>s.ping==null?1e9:s.ping;
    const by={name:(a,b)=>(a.name||a.address).localeCompare(b.name||b.address),mode:(a,b)=>(a.gamemode||"").localeCompare(b.gamemode||""),players:(a,b)=>a.players-b.players,ping:(a,b)=>ping(a)-ping(b)};
    // The official RedSuns / Brokestar servers stay pinned on top whatever the sort (the master marks them).
    rows.sort((a,b)=>(b.official?1:0)-(a.official?1:0)||(mpSort.key?mpSort.dir*by[mpSort.key](a,b):0)||mpRank[a.status]-mpRank[b.status]||b.players-a.players||ping(a)-ping(b));
    return {rows,master:found.master};
}
function mpFavorites() { return new Set(((state.mp&&state.mp.favorites)||"").split(",").filter(Boolean)); }
function mpSelect(s) {
    mpSelected=s.address;
    renderServers();
}
function el(tag,cls,text) {
    const node=document.createElement(tag);
    if (cls) node.className=cls;
    if (text!=null) node.textContent=text;
    return node;
}
function selectedServer() {
    return (state.mp?.found?.servers||[]).find(s=>s.address===mpSelected);
}
function openAddress(server) {
    $("mpAddressTitle").textContent=server?.name||word("mpDirect");
    $("mpServer").value=server?.address||state.mp?.server||"";
    $("mpServer").readOnly=Boolean(server);
    $("mpPassword").value="";
    $("mpPassword").required=Boolean(server?.password);
    $("mpAddressDialog").showModal();
    $(server?"mpPassword":"mpServer").focus();
}
function canJoin(server) {
    return server?.status==="online"&&state.mp?.available&&!state.phase;
}
function joinServer(server) {
    if (!canJoin(server)) return;
    if (server.password) { openAddress(server); return; }
    $("mpServer").value=server.address;
    $("mpPassword").value="";
    mpConnect();
}
$("mpDirect").onclick=()=>openAddress(null);
// The list by keyboard: arrows move the choice, Enter on the chosen server joins it; Ctrl+F or / goes to the search.
$("mpRows").addEventListener("keydown",e=>{
    const line=e.target.closest?.(".server-line");
    if (!line||e.altKey||e.ctrlKey||e.metaKey) return;
    if (e.key==="ArrowDown"||e.key==="ArrowUp") {
        const lines=[...$("mpRows").querySelectorAll(".server-line")];
        const next=lines[lines.indexOf(line)+(e.key==="ArrowDown"?1:-1)];
        e.preventDefault();
        if (!next) return;
        mpSelected=next.dataset.address; renderServers();
        next.querySelector(".srv-name").focus(); next.scrollIntoView({block:"nearest"});
    } else if (e.key==="Enter"&&e.target.classList.contains("srv-name")&&line.dataset.address===mpSelected) {
        e.preventDefault(); joinServer(selectedServer());
    }
});
document.addEventListener("keydown",e=>{
    if (game!=="online"||tab!=="games"||$("mpBrowser").hidden||document.querySelector("dialog[open]")) return;
    const typing=/^(INPUT|TEXTAREA|SELECT)$/.test(document.activeElement?.tagName||"");
    if ((e.ctrlKey&&e.key.toLowerCase()==="f")||(e.key==="/"&&!typing)) { e.preventDefault(); $("mpSearch").focus(); $("mpSearch").select(); }
});
function showServerInfo(server) {
    mpSelect(server);
    $("mpInfoDialog").showModal();
    renderDetails();
    send("mp:details:"+encodeURIComponent(server.address));
}
all("[data-dismiss]").forEach(b=>b.onclick=()=>b.closest("dialog").close());
function renderDetails() {
    const dialog=$("mpInfoDialog");
    if (!dialog.open) return;
    const s=selectedServer();
    if (!s) { dialog.close(); return; }
    const result=state.mp?.details;
    const details=result?.address===s.address?result:null;
    const stamp=JSON.stringify([language.tag,s,details]);
    if (mpDetailsStamp===stamp) return;
    mpDetailsStamp=stamp;
    const box=$("mpDetails"), name=el("h2",null,s.name||s.address);
    name.id="mpDetailName";
    const ms=s.ping!=null?s.ping+" ms":null;
    const occupancy=s.known&&s.max?word("mpColPlayers")+" "+s.players+" / "+s.max:null;
    box.replaceChildren(name,el("p","meta",[s.gamemode,occupancy,ms,s.address,s.version].filter(Boolean).join(" · ")));
    if (s.description) box.append(el("p",null,s.description));
    const data=details?.data;
    if (!data) { box.append(el("p","meta",word(!details||details.loading?"mpLoadingInfo":"mpNoInfo"))); return; }
    if (data.motd&&data.motd!==s.description) box.append(el("p",null,data.motd));
    if (data.tags?.length) box.append(el("p","meta",data.tags.join(" · ")));
    if (data.uptime) box.append(el("p","meta",word("mpUptime")+" "+Math.floor(data.uptime/3600)+":"+String(Math.floor(data.uptime%3600/60)).padStart(2,"0")));
    for (const [key,value] of [["mpRules",data.rules],["mpPlayersNow",data.players?.join(", ")],["mpResources",data.resources?.join(", ")]]) {
        if (value) box.append(el("h3",null,word(key)),el("p",null,value));
    }
    for (const [key,url] of [["mpWebsite",data.website],["mpDiscord",data.discord]]) {
        if (!/^https?:\/\//i.test(url||"")) continue;
        const button=el("button","directory-command",word(key));
        button.onclick=()=>send("mp:open:"+encodeURIComponent(url)); box.append(button);
    }
}
const regionFlags=new Set("ad ae af ag ai al am ao aq ar as at au aw ax az ba bb bd be bf bg bh bi bj bl bm bn bo bq br bs bt bv bw by bz ca cc cd cf cg ch ci ck cl cm cn co cr cu cv cw cx cy cz de dj dk dm do dz ec ee eg eh er es et fi fj fk fm fo fr ga gb gd ge gf gg gh gi gl gm gn gp gq gr gs gt gu gw gy hk hm hn hr ht hu id ie il im in io iq ir is it je jm jo jp ke kg kh ki km kn kp kr kw ky kz la lb lc li lk lr ls lt lu lv ly ma mc md me mf mg mh mk ml mm mn mo mp mq mr ms mt mu mv mw mx my mz na nc ne nf ng ni nl no np nr nu nz om pa pe pf pg ph pk pl pm pn pr ps pt pw py qa re ro rs ru rw sa sb sc sd se sg sh si sj sk sl sm sn so sr ss st sv sx sy sz tc td tf tg th tj tk tl tm tn to tr tt tv tw tz ua ug um us uy uz va vc ve vg vi vn vu wf ws ye yt za zm zw".split(" "));
const languageRegions={en:"us",ru:"ru",de:"de",fr:"fr",ja:"jp",it:"it",ko:"kr",pl:"pl",uk:"ua",tr:"tr",ar:"sa",nl:"nl",hi:"in"};
function serverRegion(server) {
    const raw=String(server.locale || server.vars?.locale || server.language || "").trim();
    let region=String(server.region || "").trim().toLowerCase();
    try {
        const locale=new Intl.Locale(raw.replaceAll("_","-"));
        region=locale.region?.toLowerCase() || region || languageRegions[locale.language] || "";
    } catch {}
    if (!regionFlags.has(region)) {
        const neutral=icon("globe");
        const title=raw || (language.tag.startsWith("ru")?"Локализация не указана":"Locale unspecified");
        neutral.alt=title; neutral.title=title; return neutral;
    }
    const flag=document.createElement("img");
    flag.src="flags/"+region+".svg";
    const country=new Intl.DisplayNames([language.tag],{type:"region"}).of(region.toUpperCase());
    flag.alt=raw || country; flag.title=raw ? raw+" · "+country : country; flag.className="region-flag";
    return flag;
}
function signal(ping) {
    if (ping==null||!Number.isFinite(ping)||ping<0) return el("span","signal absent","—");
    const label=word("mpColPing")+" "+ping+" ms";
    const level=ping<60?4:ping<110?3:ping<180?2:1;
    const meter=el("span","signal");
    meter.title=label; meter.setAttribute("role","img"); meter.setAttribute("aria-label",label);
    meter.dataset.level=level;
    for (let i=1;i<=4;i++) meter.append(el("i",i<=level?"lit":""));
    meter.append(el("b",null,String(Math.round(ping))));
    return meter;
}
function renderServers() {
    const mp=state.mp||{}, {rows,master}=mpList(), favs=mpFavorites();
    all("[data-mptab]").forEach(b=>b.setAttribute("aria-pressed",String(b.dataset.mptab===mpTab)));
    $("mpRefresh").disabled=!mp.browser||mp.browsing;
    all("[data-sort]").forEach(b=>{
        if (mpSort.key===b.dataset.sort) b.dataset.direction=mpSort.dir>0?"asc":"desc";
        else delete b.dataset.direction;
    });
    // The totals beside the title, as RAGE's launcher has them: servers up and players on them.
    const up=(mp.found?.servers||[]).filter(s=>s.known&&s.status!=="offline");
    $("mpTotals").hidden=!up.length;
    $("mpTotalServers").textContent=fmt(up.length);
    $("mpTotalPlayers").textContent=fmt(up.reduce((n,s)=>n+(s.players||0),0));
    const warning=$("mpMasterState");
    warning.hidden=Boolean(mp.master&&(!master||master==="ok"));
    warning.textContent=warning.hidden?"":word(mp.master?"mpMasterDown":"mpMasterOff");
    const chosen=rows.find(s=>s.address===mpSelected);
    if (!chosen) mpSelected="";
    const stamp=JSON.stringify([language.tag,rows,[...favs],Boolean(mp.browsing)]);
    const box=$("mpRows");
    if (stamp!==mpStamp) {
        mpStamp=stamp;
        const active=document.activeElement, focusKey=box.contains(active)?active.dataset.address:null;
        const focusControl=active.dataset.control;
        box.replaceChildren();
        if (!rows.length) box.append(el("p","browser-empty",word(mp.browsing?"mpRefresh":"mpEmpty")));
        for (const s of rows) {
            const wrap=el("div","server-line");
            const identity=el("div","server-identity");
            const name=el("button","srv-name"), title=el("strong",null,s.name||s.address);
            name.dataset.control="name";
            const region=serverRegion(s);
            region.classList.add("server-region");
            name.append(region,title);
            if (s.password) {
                const lock=icon("lock"); lock.alt=word("mpPassword"); lock.className="srv-lock"; name.append(lock);
            }
            const status=s.status==="offline"?word("mpOffline"):s.status==="full"?word("mpFull"):s.status==="incompatible"?word(s.reason==="game"?"mpWrongGame":"mpWrongVersion"):"";
            name.title=[s.name||s.address,s.official?word("mpOfficial"):"",status].filter(Boolean).join(" · ");
            if (status) name.setAttribute("aria-description",status);
            // Players as "14 / 32", the most dimmer; a full server's count in amber.
            const players=el("span","srv-num");
            if (s.known&&s.status!=="offline") {
                const count=el("span","count",fmt(s.players||0));
                players.append(count);
                if (s.max) {
                    count.append(el("small",null," / "+fmt(s.max)));
                    players.title=word("mpColPlayers")+" "+s.players+" / "+s.max;
                    const bar=el("i","fill");
                    bar.style.inlineSize=Math.min(100,Math.round((s.players||0)*100/s.max))+"%";
                    players.append(el("span","capacity")); players.lastChild.append(bar);
                }
            } else players.textContent="—";
            if (s.status==="full") players.classList.add("full");
            const info=el("button","srv-info");
            info.dataset.control="info";
            info.title=word("mpInfo")+" · "+(s.name||s.address);
            info.setAttribute("aria-label",info.title);
            info.setAttribute("aria-haspopup","dialog");
            info.append(icon("info"));
            info.onclick=()=>showServerInfo(s);
            const head=el("div","srv-head");
            head.append(name,info);
            // Official RedSuns / Brokestar servers: one quiet gold tag after the name (the master marks them).
            if (s.official) head.append(el("span","srv-tag official",word("mpOfficial")));
            else if (status&&s.status!=="offline") head.append(el("span","srv-tag",status));
            identity.append(head);
            // What the server is about, one quiet line under its name.
            if (s.description) identity.append(el("span","srv-about",s.description));
            const join=el("button","join row-join",word("mpConnect"));
            join.dataset.control="join";
            join.onclick=()=>joinServer(s);
            wrap.dataset.address=s.address;
            wrap.dataset.status=s.status;
            wrap.onclick=e=>{
                if (!e.target.closest("button")||name.contains(e.target)) mpSelect(s);
            };
            wrap.ondblclick=e=>{
                if (!e.target.closest("button")||name.contains(e.target)) joinServer(s);
            };
            const star=el("button","srv-star");
            star.dataset.control="star";
            star.title=word("mpFavorites")+" · "+(s.name||s.address);
            star.setAttribute("aria-label",star.title);
            star.setAttribute("aria-pressed",String(favs.has(s.address)));
            star.onclick=()=>send("mp:fav:"+encodeURIComponent(s.address));
            // The star and the join button sit over the end of the name's column (no column of their own).
            const actions=el("div","srv-actions");
            actions.append(star,join);
            wrap.append(identity,actions,el("span","srv-mode",s.gamemode||"—"),players,signal(s.ping));
            for (const button of [name,info,star,join]) {
                button.type="button"; button.dataset.address=s.address;
            }
            join.hidden=s.address!==mpSelected;
            join.disabled=!canJoin(s);
            box.append(wrap);
            if (s.address===focusKey) {
                const next=[name,info,star,join].find(b=>b.dataset.control===focusControl&&!b.hidden&&!b.disabled);
                (next||name).focus({preventScroll:true});
            }
        }
    }
    box.querySelectorAll(".server-line").forEach(line=>{
        const selected=line.dataset.address===mpSelected;
        line.classList.toggle("selected",selected);
        line.querySelector(".srv-name").setAttribute("aria-pressed",String(selected));
        const join=line.querySelector(".row-join");
        join.hidden=!selected;
        if (selected) join.disabled=!canJoin(chosen);
    });
}
$("primary").onclick=()=>send(state.installed?"play":"path");
function positionList(button,list) {
    const rect=button.getBoundingClientRect(), gap=4;
    const below=innerHeight-rect.bottom-gap-8, above=rect.top-gap-8;
    const opensAbove=below<180 && above>below;
    const width=Math.min(Math.max(list.id==="languageList"?292:200,rect.width),innerWidth-16);
    Object.assign(list.style,{
        width:width+"px",left:Math.max(8,Math.min(innerWidth-width-8,document.dir==="rtl"?rect.right-width:rect.left))+"px",
        top:opensAbove?"auto":rect.bottom+gap+"px",bottom:opensAbove?innerHeight-rect.top+gap+"px":"auto",
        maxHeight:Math.min(418,opensAbove?above:below)+"px"
    });
}
function wireList(button,list) {
    const focusSelected=()=>{ (list.querySelector('[aria-selected=true]') || list.firstElementChild)?.focus(); };
    list.addEventListener("beforetoggle",event=>{
        const open=event.newState==="open";
        button.setAttribute("aria-expanded",String(open));
        if(open) positionList(button,list);
    });
    list.addEventListener("toggle",()=>{
        if(list.matches(":popover-open") && !list.contains(document.activeElement)) focusSelected();
    });
    button.addEventListener("keydown",event=>{
        if(event.key==="ArrowDown" || event.key==="ArrowUp") {
            event.preventDefault(); list.showPopover(); focusSelected();
        }
    });
    list.addEventListener("keydown",event=>{
        const options=[...list.children], i=options.indexOf(document.activeElement);
        const target={ArrowDown:(i+1)%options.length,ArrowUp:(i+options.length-1)%options.length,Home:0,End:options.length-1}[event.key];
        if(target!==undefined){event.preventDefault();options[target].focus();}
        if(event.key==="Tab" || event.key==="Escape") {
            if(event.key==="Escape") event.preventDefault();
            list.hidePopover(); button.focus({preventScroll:true});
        }
    });
}
wireList($("setLanguage"),$("languageList"));
function repositionOpenList() {
    const button=document.querySelector('.field[aria-expanded=true]');
    if (button) positionList(button,button.popoverTargetElement);
}
window.addEventListener("resize",repositionOpenList);
$("settings").addEventListener("scroll",repositionOpenList);
function dismissLanguage() {
    if (!state.language) { state.language=language.tag; tab="games"; send("language:"+language.tag); }
    $("languageDialog").close(); view();
}
$("langClose").onclick=dismissLanguage;
$("languageDialog").addEventListener("cancel",e=>{e.preventDefault(); dismissLanguage();});
$("collapse").onclick=()=>{const closed=document.body.classList.toggle("collapsed");$("collapse").setAttribute("aria-expanded",String(!closed));$("collapse").replaceChildren(icon(closed?"panel-left-open":"panel-left-close"));};
function showPreviewProgress() {
    clearInterval(previewTimer);
    receive({...state,language:language.tag,installed:true,path:"Grand Theft Auto VI",
        phase:"Preparing pipelines",metric:"pipelines",current:37120,maximum:83581,
        counters:[35880,1240,47701,0],canSkip:true,options:state.options || {
            resolution:{values:["1080","1440","4k"],current:"1440",enabled:true},
            dlss:{values:["off","quality","balanced","performance"],current:"balanced",enabled:true},
            framegen:{values:["0","1","mfg3","mfg4","fsr","lossless"],current:"mfg3",enabled:true,missing:[]},
            dlss_preset:{values:["default","k","j","e","f","l","m"],current:"default",enabled:true},
            raytracing:{values:["off","bvh"],current:"off",enabled:true},
            display:{values:["fullscreen","borderless","windowed"],current:"windowed",enabled:true},
            fps:{values:["title","40","60"],current:"60",enabled:true},
            vram:{values:["auto","6","8","10","12","16"],current:"12",enabled:true},
            textures:{values:["auto","sharp","ondemand"],current:"auto",enabled:true},
            water:{values:["light","nopatches"],current:"nopatches",enabled:true},
            ambient:{values:["0.6","0.8","1.0","1.3","1.6"],current:"0.8",enabled:true},
            priority:{values:["normal","above","high"],current:"high",enabled:true},
            profile:{values:["1","2","3","4"],current:"1",enabled:true},
            log:{values:["full","warn"],current:"full",enabled:true}
        }});
    previewTimer=setInterval(()=>{
        if(document.hidden) return;
        const step=Math.min(560,state.maximum-state.current);
        if(step===0) { send("skip"); return; }
        state.current+=step; state.counters[1]+=step; view();
    },900);
}
selectLanguage("en-US"); view();
if (host) { host.addEventListener("message",e=>receive(e.data)); send("ready"); }
else {
    showPreviewProgress();
    if(location.hash==="#settings") { tab="settings"; view(); }
    if(location.hash==="#languages") openLanguage();
}
