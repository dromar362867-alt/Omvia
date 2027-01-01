// Exercise the extension handler and launch the published Windows native host.
const {spawnSync}=require("node:child_process");
const fs=require("node:fs"), path=require("node:path"), assert=require("node:assert/strict");
const root=path.resolve(__dirname,"work/app");
const host=JSON.parse(fs.readFileSync(path.join(root,"browser-host.json")));
let click, calls=0, notices=[];
global.chrome={
  runtime:{onInstalled:{addListener(){}},sendNativeMessage:async(name,text)=>{
    assert.equal(name,host.name); calls++;
    const body=Buffer.from(JSON.stringify(text)), head=Buffer.alloc(4);
    head.writeUInt32LE(body.length);
    const p=spawnSync(path.join(root,host.path),[host.allowed_origins[0],"--parent-window=0"],
      {input:Buffer.concat([head,body]),windowsHide:true,timeout:30000});
    assert.equal(p.status,0);
    assert.equal(p.stdout.readUInt32LE(),p.stdout.length-4);
    return JSON.parse(p.stdout.subarray(4));
  }},
  contextMenus:{onClicked:{addListener(cb){click=cb}}},
  notifications:{create(n){notices.push(n.message)}}
};
require(path.join(root,"Browser/handoff.js"));
(async()=>{
  const menuItemId="review-in-omvia";
  await click({menuItemId:"other",selectionText:"{}"});
  await click({menuItemId,selectionText:"ordinary text"});
  assert.equal(calls,0);
  await click({menuItemId,selectionText:JSON.stringify({app:"NoSuchOmviaFixture",title_contains:"Fixture",control:"Draft",action:"fill",text:"مرحبا"})});
  assert.equal(calls,1);
  assert.match(notices.at(-1),/^No confirmed result/);
  console.log("Menu isolation and Unicode transport to Windows host passed.");
})().catch(e=>{console.error(e);process.exitCode=1})
