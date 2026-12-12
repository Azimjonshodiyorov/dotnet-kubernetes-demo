"use strict";
const $ = id => document.getElementById(id);
const selected = new Set();
let catalog;
const statusNames = {"sample":"Yangi namuna • sinov kerak","existing-sample":"Mavjud namuna • sinov kerak","planned":"Rejalashtirilgan"};
const fmt = new Intl.NumberFormat("en-US",{maximumFractionDigits:0});
function update() {
  $("selected").textContent=selected.size;
  const name=$("name").value;
  $("command").textContent="python platform/cli.py new --plan enterprise-plan.json --out ../"+(name||"Atlas")+"\n# Tanlov JSON rejasida saqlanadi; integratsiyalar avtomatik o'rnatilmaydi.";
}
function render() {
  const q=$("search").value.toLowerCase(), group=$("group").value, state=$("state").value;
  const filtered=catalog.technologies.filter(t=>(!group||t.group===group)&&(!state||t.status===state)&&(t.name+" "+t.purpose).toLowerCase().includes(q));
  const list=$("catalog-list"); list.replaceChildren();
  for(const t of filtered) {
    const card=document.createElement("article"); card.className="tech";
    const chip=document.createElement("span");chip.className="chip";chip.textContent=statusNames[t.status];
    const h=document.createElement("h3"), label=document.createElement("label"), input=document.createElement("input");
    input.type="checkbox"; input.checked=selected.has(t.name);
    input.addEventListener("change",()=>{input.checked?selected.add(t.name):selected.delete(t.name);update();});
    label.append(input,document.createTextNode(t.name));h.append(label);
    const p=document.createElement("p");p.textContent=t.purpose;
    const link=document.createElement("a");link.href=t.url;link.target="_blank";link.rel="noopener noreferrer";link.textContent="Rasmiy manba ↗";
    card.append(chip,h,p,link);list.append(card);
  }
  $("empty").textContent=filtered.length?"": "Natija topilmadi.";
  update();
}
function calculate() {
  const v=["users","dau","requests","peak","podRps","utilization"].map(id=>Number($(id).value));
  if(v.some(x=>!Number.isFinite(x)||x<=0)||v[1]>100||v[5]>100) {
    for(const id of ["daily","avg","high","pods"]) $(id).textContent="—";
    $("capacity-error").textContent="Musbat qiymat va 100 dan oshmaydigan foiz kiriting.";return;
  }
  $("capacity-error").textContent="";
  const daily=v[0]*v[1]/100*v[2],avg=daily/86400,high=avg*v[3],pods=Math.ceil(high/(v[4]*v[5]/100));
  ["daily","avg","high","pods"].forEach((id,i)=>$(id).textContent=fmt.format([daily,avg,high,pods][i]));
}
async function start() {
  const res=await fetch("catalog.json");if(!res.ok)throw Error("Katalog yuklanmadi");
  catalog=await res.json();$("total").textContent=catalog.technologies.length;$("groups").textContent=catalog.groups.length;
  for(const g of catalog.groups){const o=document.createElement("option");o.value=g.id;o.textContent=g.title;$("group").append(o);}
  for(const id of ["search","group","state"])$(id).addEventListener("input",render);
  $("priority").onclick=()=>{for(const t of catalog.technologies)if(t.priority)selected.add(t.name);render();};
  $("clear").onclick=()=>{selected.clear();render();};
  $("name").oninput=update;
  $("export").onclick=()=>{
    const name=$("name").value;if(!/^[A-Z][A-Za-z0-9]{0,49}$/.test(name)){$("builder-error").textContent="PascalCase nom kiriting.";return;}
    $("builder-error").textContent="";
    const plan={schema:1,name,core:[".NET","Angular","PostgreSQL"],features:catalog.technologies.filter(t=>selected.has(t.name)),notice:"Feature selection is a plan, not installed integrations."};
    const url=URL.createObjectURL(new Blob([JSON.stringify(plan,null,2)],{type:"application/json"}));
    const a=document.createElement("a");a.href=url;a.download="enterprise-plan.json";a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);
  };render();
}
for(const id of ["users","dau","requests","peak","podRps","utilization"])$(id).oninput=calculate;
calculate();start().catch(e=>$("empty").textContent=e.message);
