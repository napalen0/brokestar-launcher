"use strict";
// LARP's mouse and keyboard (LarpControls.cs): the controls.ini the game's F10 -> Controls edits, by action.
let larpListening=null, larpStamp="";
const larpGroups=["foot","vehicle","menus","flight"];
const larpMouseVk={0:1,2:2,1:4,3:5,4:6};

function larpKeyName(k){
    const ru=language.tag==="ru-RU"||language.tag==="uk-UA";
    const m={Mouse1:ru?"ЛКМ":"Left mouse",Mouse2:ru?"ПКМ":"Right mouse",Mouse3:ru?"СКМ":"Middle mouse",Mouse4:ru?"Мышь 4":"Mouse 4",Mouse5:ru?"Мышь 5":"Mouse 5",
        Up:"↑",Down:"↓",Left:"←",Right:"→",CapsLock:"Caps Lock",PageUp:"Page Up",PageDown:"Page Down",Space:ru?"Пробел":"Space",
        Minus:"-",Equals:"=",Comma:",",Period:".",Slash:"/",Semicolon:";",LBracket:"[",RBracket:"]",Backslash:"\\",Grave:"`",Quote:"'",
        NumAdd:"Num +",NumSubtract:"Num −",NumMultiply:"Num *",NumDivide:"Num /",NumDecimal:"Num ."};
    if(m[k]) return m[k];
    const n=/^Num(\d)$/.exec(k); if(n) return "Num "+n[1];
    return k;
}
const larpKeys=text=>text ? text.split(", ") : [];
function larpSend(verb,arg,value){ send("ctl:larp:"+verb+":"+arg+(value!==undefined?":"+value:"")); }
function larpBind(key,vk){ larpSend("bind",key,vk); }
function larpStop(){ if(larpListening){ larpListening=null; larpStamp=""; renderLarpControls(); } }

// A row of a few choices side by side (the layout, the input device, ...).
function larpSegments(label,hint,values,current,name,pick){
    const row=document.createElement("div"); row.className="setting quick";
    const span=document.createElement("span"), s=document.createElement("strong"); s.textContent=label; span.append(s);
    if(hint){ const sm=document.createElement("small"); sm.textContent=hint; span.append(sm); }
    const seg=document.createElement("div"); seg.className="seg"; seg.setAttribute("role","radiogroup"); seg.setAttribute("aria-label",label);
    for(const v of values){
        const b=document.createElement("button"); b.type="button"; b.setAttribute("role","radio"); b.setAttribute("aria-checked",String(v===current));
        b.textContent=name(v); b.onclick=()=>{ if(v!==current) pick(v); }; seg.append(b);
    }
    row.append(span,seg); return row;
}
// A drop-down list, as the Graphics page's rows (for choices whose names are long).
let larpLists=0;
function larpList(label,values,current,name,pick){
    const row=document.createElement("div"), s=document.createElement("strong"), button=document.createElement("button");
    const shown=document.createElement("span"), arrow=document.createElement("i"), list=document.createElement("div"), id="larpList"+(++larpLists);
    row.className="setting quick"; s.id=id+"Label"; s.textContent=label;
    shown.id=id+"Value"; shown.textContent=name(current);
    arrow.setAttribute("aria-hidden","true"); arrow.append(icon("chevron-down"));
    button.className="field"; button.id=id+"Field"; button.type="button";
    button.setAttribute("aria-labelledby",s.id+" "+shown.id); button.setAttribute("aria-haspopup","listbox"); button.setAttribute("aria-expanded","false");
    list.id=id; list.className="option-list"; list.popover="auto"; list.setAttribute("role","listbox"); list.setAttribute("aria-labelledby",s.id);
    button.setAttribute("popovertarget",list.id); button.setAttribute("aria-controls",list.id); button.append(shown,arrow);
    for(const v of values){
        const item=document.createElement("button"); item.setAttribute("role","option"); item.tabIndex=-1;
        item.setAttribute("aria-selected",String(v===current)); item.textContent=name(v);
        item.onclick=()=>{ list.hidePopover(); button.focus({preventScroll:true}); if(v!==current) pick(v); };
        list.append(item);
    }
    row.append(s,button,list); wireList(button,list); return row;
}
function larpSwitch(label,on,pick){
    const row=document.createElement("div"), s=document.createElement("strong"), sw=document.createElement("button");
    row.className="setting quick"; s.textContent=label;
    sw.className="switch"; sw.setAttribute("role","switch"); sw.setAttribute("aria-checked",String(on)); sw.setAttribute("aria-label",label);
    sw.onclick=()=>pick(!on); row.append(s,sw); return row;
}
function larpSlider(label,value,min,max,step,pick){
    const row=document.createElement("div"), s=document.createElement("strong"), box=document.createElement("span");
    const r=document.createElement("input"), out=document.createElement("output");
    row.className="setting quick"; s.textContent=label; box.className="slider";
    r.type="range"; r.min=min; r.max=max; r.step=step; r.value=value; r.setAttribute("aria-label",label);
    out.textContent=Number(value).toFixed(2);
    r.oninput=()=>{ out.textContent=Number(r.value).toFixed(2); };
    r.onchange=()=>pick(Number(r.value).toFixed(2));
    box.append(r,out); row.append(s,box); return row;
}
function larpGroup(box,key){ const h=document.createElement("h2"); h.className="group"; h.textContent=lp(key); box.append(h); }

function renderLarpControls(){
    const c=state.larpControls, box=$("larpControls");
    const stamp=JSON.stringify([language.tag,c,larpListening]);
    if(stamp===larpStamp) return;
    // Keep the slider being dragged: no new page under the mouse.
    if(box.contains(document.activeElement)&&document.activeElement.type==="range"&&!larpListening) return;
    larpStamp=stamp; larpLists=0;
    for(const l of box.querySelectorAll(".option-list")) if(l.matches(":popover-open")) l.hidePopover();
    box.replaceChildren();
    const o=c.options, menu=c.menu;
    const hint=document.createElement("p"); hint.className="why"; hint.textContent=lp("ctl_hint"); box.append(hint);

    const online=document.createElement("p"); online.className="why"; online.textContent=lp("ctl_online"); box.append(online);

    larpGroup(box,"k_profile");
    const profiles=c.profile==="custom" ? ["modern","classic","custom"] : ["modern","classic"];
    box.append(larpSegments(lp("k_profile"),"",profiles,c.profile,v=>lp("p_"+v),v=>larpSend("profile",v)));

    larpGroup(box,"cg_input");
    const menuName=(k,v)=>v==="auto" ? lp("v_auto") : k==="controls" ? lp(v==="mnk"?"mv_mnk":"mv_pad")
        : k==="prompts" ? (v==="keys"?lp("mv_keys"):v==="xbox"?"Xbox":"PlayStation") : word(v==="1"?"on":"off");
    for(const k of ["controls","prompts","ds_triggers"]){
        box.append(larpList(lp("m_"+k),menu[k].values,menu[k].current,v=>menuName(k,v),v=>larpSend("menu",k,v)));
    }

    larpGroup(box,"cg_mouse");
    box.append(larpSwitch(lp("k_enabled"),o.enabled==="1",on=>larpSend("set","enabled",on?1:0)));
    box.append(larpSlider(lp("k_sensitivity"),o.sensitivity,0.1,5,0.05,v=>larpSend("set","sensitivity",v)));
    box.append(larpSlider(lp("k_ads_sensitivity"),o.ads_sensitivity,0.1,2,0.05,v=>larpSend("set","ads_sensitivity",v)));
    for(const k of ["invert_y","wheel_invert","lmb_melee"]) box.append(larpSwitch(lp("k_"+k),o[k]==="1",on=>larpSend("set",k,on?1:0)));

    larpGroup(box,"cg_driving");
    box.append(larpSwitch(lp("k_keyboard_driving"),o.keyboard_driving==="1",on=>larpSend("set","keyboard_driving",on?1:0)));
    box.append(larpList(lp("k_vehicle_auto_center"),["1","auto","0"],o.vehicle_auto_center,
        v=>v==="auto"?lp("v_auto"):word(v==="1"?"on":"off"),v=>larpSend("set","vehicle_auto_center",v)));

    for(const g of larpGroups){
        const binds=c.binds.filter(b=>b.group===g);
        larpGroup(box,"cg_"+g);
        // A key on two actions of one group is a conflict (on foot and in a vehicle the same key does two things).
        const count={}; for(const b of binds) for(const k of larpKeys(b.keys)) count[k]=(count[k]||0)+1;
        const grid=document.createElement("div"); grid.className="lbinds";
        for(const b of binds){
            const row=document.createElement("div"); row.className="lbind";
            const name=document.createElement("span"); name.className="lbind-name"; name.textContent=lp("c_"+b.key);
            const cap=document.createElement("button"); cap.type="button"; cap.className="keycap lkey";
            const keys=larpKeys(b.keys), listening=larpListening===b.key;
            const label=document.createElement("b");
            label.textContent=listening ? lp("b_press") : keys.length ? keys.map(larpKeyName).join(" · ") : lp("b_unbound");
            cap.append(label);
            if(listening) cap.classList.add("listening");
            if(!keys.length&&!listening) cap.classList.add("empty");
            if(keys.some(k=>count[k]>1)){ cap.classList.add("conflict"); cap.title=lp("ctl_conflict"); }
            // The saved layout also applies to story mode. Online, the client takes priority over it.
            const reserved=keys.some(k=>k==="V" || k==="T" || (k==="G" && g!=="vehicle" && g!=="flight"));
            if(reserved){
                cap.title=(cap.title ? cap.title+" · " : "")+lp("ctl_online");
                if(c.profile==="custom" && !listening) cap.classList.add("conflict");
            }
            cap.setAttribute("aria-label",name.textContent+": "+label.textContent+(reserved ? ". "+cap.title : ""));
            cap.addEventListener("mousedown",e=>{
                e.preventDefault(); e.stopPropagation();
                if(larpListening===b.key){ const vk=larpMouseVk[e.button]; larpListening=null; larpStamp=""; if(vk) larpBind(b.key,vk); else renderLarpControls(); return; }
                if(e.button!==0) return;
                larpListening=b.key; larpStamp=""; renderLarpControls();
            });
            cap.addEventListener("contextmenu",e=>e.preventDefault());
            const tools=document.createElement("span"); tools.className="lbind-tools";
            if(b.keys!==b.standard){
                const back=document.createElement("button"); back.type="button"; back.className="mini"; back.textContent="↺";
                back.title=lp("b_default")+(b.standard?": "+larpKeys(b.standard).map(larpKeyName).join(" · "):"");
                back.setAttribute("aria-label",back.title); back.onclick=()=>larpSend("standard",b.key); tools.append(back);
            }
            if(keys.length){
                const clear=document.createElement("button"); clear.type="button"; clear.className="mini"; clear.textContent="×";
                clear.title=lp("b_clear"); clear.setAttribute("aria-label",clear.title); clear.onclick=()=>larpSend("clear",b.key); tools.append(clear);
            }
            row.append(name,cap,tools); grid.append(row);
        }
        box.append(grid);
    }
    const foot=document.createElement("div"); foot.className="setting";
    const reset=document.createElement("button"); reset.className="pill"; reset.type="button"; reset.textContent=lp("b_reset");
    reset.onclick=()=>{ if(confirm(lp("b_reset")+"?")) larpSend("reset","all"); };
    foot.append(document.createElement("span"),reset); box.append(foot);
}
addEventListener("mousedown",e=>{ if(larpListening&&!e.target.closest(".lkey")) larpStop(); },true);

// Without the launcher (the page opened on its own): the same changes on a sample, to see the page.
const larpVkNames={1:"Mouse1",2:"Mouse2",4:"Mouse3",5:"Mouse4",6:"Mouse5",8:"Backspace",9:"Tab",13:"Enter",16:"Shift",17:"Ctrl",18:"Alt",20:"CapsLock",27:"Esc",32:"Space",37:"Left",38:"Up",39:"Right",40:"Down"};
function larpPreview(action){
    const [, , verb, arg, value]=action.split(":"), c=state.larpControls; if(!c) return;
    const b=c.binds.find(x=>x.key===arg);
    if(verb==="bind"&&b){ const vk=+value; b.keys=larpVkNames[vk]||(vk>=65&&vk<=90||vk>=48&&vk<=57?String.fromCharCode(vk):"0x"+vk.toString(16)); c.profile="custom"; }
    else if(verb==="clear"&&b){ b.keys=""; c.profile="custom"; }
    else if(verb==="standard"&&b){ b.keys=b.standard; c.profile="custom"; }
    else if(verb==="profile") c.profile=arg;
    else if(verb==="set") c.options[arg]=value;
    else if(verb==="menu") c.menu[arg].current=value;
    else if(verb==="reset"){ c.profile="modern"; for(const x of c.binds) x.keys=x.standard; }
}
