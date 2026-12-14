// node tools/harness/PanelBridgeChecks.js — run both actual scripts from PanelDocument.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const source = fs.readFileSync(path.join(__dirname, '../../launcher/Pages.cs'), 'utf8');
const script = name => source.match(new RegExp('const string '+name+' = @"<script>([\\s\\S]*?)</script>";'))[1];
const listeners = {}, parentHandlers = {}, sent = [];
let fromNative;
const frame = {postMessage: data => listeners.message({source:parent, data})};
const parent = {postMessage: data => parentHandlers.message({source:frame, data})};
vm.runInNewContext(script('host'), {
    frames:[frame], performance, addEventListener:(type,fn)=>parentHandlers[type]=fn,
    chrome:{webview:{postMessage:value=>sent.push(value),addEventListener:(type,fn)=>fromNative=fn}}
});
const window = {};
vm.runInNewContext(script('api'), {
    parent, window, TextEncoder, addEventListener:(type,fn)=>listeners[type]=fn,
    get Brokestar() { return window.Brokestar; }
});
const ui = window.Brokestar;
assert(ui.send('list.refresh',''));
assert.deepEqual(sent,[]);
listeners.DOMContentLoaded();
assert.deepEqual(sent,['R','Mlist.refresh\n']);
const rendered = [];
const unsubscribe = ui.on('score',x=>rendered.push('header:'+x));
ui.on('score',()=>{throw new Error('one component failed')});
ui.on('score',x=>rendered.push('list:'+x));
fromNative({data:'Mscore\n3\n4'});
unsubscribe();
fromNative({data:'Mscore\n5'});
listeners.message({source:{},data:'Mscore\nforged'});
parentHandlers.message({source:{},data:'Cforged'});
assert.deepEqual(rendered,['header:3\n4','list:3\n4','list:5']);
assert.equal(ui.send('bad\nkey','test'),false);
assert.equal(ui.send('score','\0'),false);
assert.equal(ui.send('score','я'.repeat(2049)),false);
assert(ui.send('team.pick','синий'));
ui.close('saved');
ui.close('twice');
fromNative({data:'Mscore\n6'});
assert.equal(ui.send('score','too late'),false);
assert.deepEqual(sent,['R','Mlist.refresh\n','Mteam.pick\nсиний','Csaved']);
assert.equal(rendered.length,3);
console.log('Panel bridge: readiness, live messages, isolated components, bounds, close compatibility OK');
